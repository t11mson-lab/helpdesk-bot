// ── ШПАРГАЛКА ─────────────────────────────────────────
// Весь API: настройка (builder) и методы (app.Map…). Это и есть Minimal API — без контроллеров.
// AddDbContext — регистрируем базу; потом она сама передаётся в методы (внедрение зависимостей, DI).
// Migrate() — при запуске база доводится до последней версии из папки Migrations, данные сохраняются.
// MapGet/MapPost/… — адрес + лямбда-обработчик. Results.Ok/NotFound/BadRequest/Conflict — коды 200/404/400/409.
// «Решена» → 409: решённую заявку менять нельзя.
// archive.Save — после каждого изменения заявка записывается в archive/<номер>.json (TicketArchive).
// WEBHOOK_URL — копия новой заявки уходит POST-запросом с JSON (интеграция с другой системой).
// POST /tickets принимает и старый формат: недостающие поля → "" (обновление бота не ломает приём заявок).
// Входа нет: API работает только во внутренней сети; страницу для поддержки компания сделает сама.
// Вопрос: «Где Swagger?» — AddSwaggerGen + UseSwagger/UseSwaggerUI, страница /swagger.
// ────────────────────────────────────────────────────

using System.Text;
using System.Text.Json;
using HelpdeskApi;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Где лежит файл базы. В Docker это папка /data (её сохраняет volume).
var dbPath = builder.Configuration["DB_PATH"] ?? "helpdesk.db";
builder.Services.AddDbContext<TicketDb>(options => options.UseSqlite($"Data Source={dbPath}"));

// Рядом с базой: папка screenshots (фото) и папка archive (заявки в JSON).
var dataFolder = Path.GetDirectoryName(Path.GetFullPath(dbPath))!;
var screenshotFolder = Path.Combine(dataFolder, "screenshots");
Directory.CreateDirectory(screenshotFolder);
var archive = new TicketArchive(Path.Combine(dataFolder, "archive"));

// Лимит размера запроса — 110 МБ, чтобы прошло фото до 100 МБ (по умолчанию Kestrel пускает 30 МБ).
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 110 * 1024 * 1024);

// Вебхук (необязательно): если задан WEBHOOK_URL, каждая новая заявка уходит туда POST-запросом с JSON.
var webhookUrl = builder.Configuration["WEBHOOK_URL"] ?? "";
var webhook = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };

// Swagger: описание API и страница /swagger, где можно вызвать любой метод из браузера.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Приводим базу к последней версии структуры (папка Migrations).
// Первый запуск — создаётся таблица; после изменения модели — добавляются новые столбцы,
// а старые заявки остаются на месте. Заодно записываем все заявки в архив JSON.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TicketDb>();
    db.Database.Migrate();
    foreach (var ticket in db.Tickets)
        archive.Save(ticket);
}

app.UseSwagger();
app.UseSwaggerUI();

string[] statuses = ["Новая", "В работе", "Решена"];

// Создать заявку (это вызывает бот).
app.MapPost("/tickets", async (NewTicket input, TicketDb db) =>
{
    if (string.IsNullOrWhiteSpace(input.Subject) || string.IsNullOrWhiteSpace(input.Category))
        return Results.BadRequest("Нужны тема и категория заявки.");

    // ?? "" — старая версия бота могла не прислать поле, тогда оно пустое.
    var ticket = new Ticket
    {
        CreatedAt = DateTimeOffset.UtcNow,
        Subject = input.Subject,
        Category = input.Category,
        Problem = input.Problem ?? "",
        WorkTypeId = input.WorkTypeId,
        WorkType = input.WorkType ?? "",
        Description = input.Description ?? "",
        AuthorName = input.AuthorName ?? "",
        Site = input.Site ?? "",
        Location = input.Location ?? "",
        Login = input.Login ?? "",
        Computer = input.Computer ?? "",
        BotVersion = input.BotVersion ?? ""
    };
    db.Tickets.Add(ticket);
    await db.SaveChangesAsync();
    archive.Save(ticket);

    // Копия заявки на вебхук. Не дошла — не страшно: заявка уже сохранена в базе.
    if (webhookUrl != "")
    {
        try
        {
            // Готовая строка JSON (как в ответах API), чтобы запрос шёл с обычным Content-Length.
            var json = JsonSerializer.Serialize(ticket, JsonSerializerOptions.Web);
            await webhook.PostAsync(webhookUrl, new StringContent(json, Encoding.UTF8, "application/json"));
        }
        catch (Exception error)
        {
            app.Logger.LogWarning("Вебхук не доставлен: {Error}", error.Message);
        }
    }
    return Results.Created($"/tickets/{ticket.Id}", ticket);
})
.WithSummary("Создать заявку");

// Команда бота «мои заявки»: последние 10 заявок одной учётной записи,
// только номер, тема, статус и ответ — без чужих данных.
app.MapGet("/my-tickets", async (string login, TicketDb db) =>
    await db.Tickets
        .Where(t => t.Login == login)
        .OrderByDescending(t => t.Id)
        .Take(10)
        .Select(t => new { t.Id, t.Subject, t.Status, t.Answer })
        .ToListAsync())
.WithSummary("Мои заявки (для бота)");

// Список заявок, новые сверху. Можно отфильтровать по статусу.
app.MapGet("/tickets", async (string? status, TicketDb db) =>
{
    var query = db.Tickets.AsQueryable();
    if (!string.IsNullOrWhiteSpace(status))
        query = query.Where(t => t.Status == status);
    return await query.OrderByDescending(t => t.Id).ToListAsync();
})
.WithSummary("Список заявок");

// Одна заявка по номеру.
app.MapGet("/tickets/{id:int}", async (int id, TicketDb db) =>
    await db.Tickets.FindAsync(id) is Ticket ticket ? Results.Ok(ticket) : Results.NotFound())
.WithSummary("Заявка по номеру");

// Сотрудник поддержки меняет статус заявки.
app.MapPatch("/tickets/{id:int}/status", async (int id, StatusChange change, TicketDb db) =>
{
    if (!statuses.Contains(change.Status))
        return Results.BadRequest("Допустимые статусы: " + string.Join(", ", statuses));

    var ticket = await db.Tickets.FindAsync(id);
    if (ticket is null) return Results.NotFound();
    if (ticket.Status == "Решена") return Results.Conflict("Заявка решена, изменить её нельзя.");

    ticket.Status = change.Status;
    await db.SaveChangesAsync();
    archive.Save(ticket);
    return Results.Ok(ticket);
})
.WithSummary("Сменить статус");

// Сотрудник поддержки пишет ответ. Пользователь увидит его в боте.
app.MapPut("/tickets/{id:int}/answer", async (int id, AnswerChange change, TicketDb db) =>
{
    var ticket = await db.Tickets.FindAsync(id);
    if (ticket is null) return Results.NotFound();
    if (ticket.Status == "Решена") return Results.Conflict("Заявка решена, изменить её нельзя.");

    ticket.Answer = change.Answer.Trim();
    await db.SaveChangesAsync();
    archive.Save(ticket);
    return Results.Ok(ticket);
})
.WithSummary("Ответить на заявку");

// Справочник видов работ (из Data/work-types.txt).
app.MapGet("/work-types", () => WorkTypes.All.Select(item => new { id = item.Key, name = item.Value }))
.WithSummary("Справочник видов работ");

// Поддержка исправляет вид работ, если бот выбрал не тот.
app.MapPatch("/tickets/{id:int}/work-type", async (int id, WorkTypeChange change, TicketDb db) =>
{
    if (!WorkTypes.All.ContainsKey(change.WorkTypeId))
        return Results.BadRequest("Такого вида работ нет в справочнике.");

    var ticket = await db.Tickets.FindAsync(id);
    if (ticket is null) return Results.NotFound();
    if (ticket.Status == "Решена") return Results.Conflict("Заявка решена, изменить её нельзя.");

    ticket.WorkTypeId = change.WorkTypeId;
    ticket.WorkType = WorkTypes.All[change.WorkTypeId];
    await db.SaveChangesAsync();
    archive.Save(ticket);
    return Results.Ok(ticket);
})
.WithSummary("Сменить вид работ");

// Прикрепить фото к заявке (бот вызывает после создания заявки).
string[] imageTypes = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".heic", ".tif", ".tiff"];
app.MapPost("/tickets/{id:int}/screenshot", async (int id, IFormFile file, TicketDb db) =>
{
    var ticket = await db.Tickets.FindAsync(id);
    if (ticket is null) return Results.NotFound();

    var extension = Path.GetExtension(file.FileName).ToLower();
    if (!imageTypes.Contains(extension))
        return Results.BadRequest("Нужна картинка: " + string.Join(", ", imageTypes));
    if (file.Length == 0 || file.Length > 100 * 1024 * 1024)
        return Results.BadRequest("Размер файла — от 1 байта до 100 МБ.");

    // Имя файла задаём сами (номер заявки), а не берём от клиента: так безопаснее.
    var name = id + extension;
    using (var stream = File.Create(Path.Combine(screenshotFolder, name)))
        await file.CopyToAsync(stream);

    ticket.Screenshot = name;
    await db.SaveChangesAsync();
    archive.Save(ticket);
    return Results.Ok(ticket);
})
.DisableAntiforgery() // запрос приходит от консольного бота, а не из HTML-формы
.WithSummary("Прикрепить фото");

// Скачать фото заявки.
app.MapGet("/tickets/{id:int}/screenshot", async (int id, TicketDb db) =>
{
    var ticket = await db.Tickets.FindAsync(id);
    if (ticket is null || ticket.Screenshot == "") return Results.NotFound();

    new FileExtensionContentTypeProvider().TryGetContentType(ticket.Screenshot, out var contentType);
    return Results.File(Path.Combine(screenshotFolder, ticket.Screenshot), contentType ?? "application/octet-stream");
})
.WithSummary("Фото заявки");

app.Run();
