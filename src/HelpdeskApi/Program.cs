using HelpdeskApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Где лежит файл базы. В Docker это папка /data (её сохраняет volume).
var dbPath = builder.Configuration["DB_PATH"] ?? "helpdesk.db";
builder.Services.AddDbContext<TicketDb>(options => options.UseSqlite($"Data Source={dbPath}"));

// Swagger: описание API и страница /swagger, где можно вызвать любой метод из браузера.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Создаём файл базы и таблицу при первом запуске.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<TicketDb>().Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();

string[] statuses = ["Новая", "В работе", "Решена"];

// Главная страница сразу ведёт в Swagger.
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

// Создать заявку (это вызывает бот).
app.MapPost("/tickets", async (NewTicket input, TicketDb db) =>
{
    if (string.IsNullOrWhiteSpace(input.Subject) || string.IsNullOrWhiteSpace(input.Category))
        return Results.BadRequest("Нужны тема и категория заявки.");

    var ticket = new Ticket
    {
        CreatedAt = DateTimeOffset.UtcNow,
        Subject = input.Subject,
        Category = input.Category,
        Problem = input.Problem,
        Description = input.Description,
        AuthorName = input.AuthorName,
        Cabinet = input.Cabinet,
        Login = input.Login,
        Computer = input.Computer
    };
    db.Tickets.Add(ticket);
    await db.SaveChangesAsync();
    return Results.Created($"/tickets/{ticket.Id}", ticket);
})
.WithSummary("Создать заявку");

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

    ticket.Status = change.Status;
    await db.SaveChangesAsync();
    return Results.Ok(ticket);
})
.WithSummary("Сменить статус");

app.Run();
