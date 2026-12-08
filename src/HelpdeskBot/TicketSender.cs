// ── ШПАРГАЛКА ─────────────────────────────────────────
// Отправка заявки в API по HTTP.
// HttpClient — клиент HTTP. PostAsJsonAsync — превратить объект в JSON и отправить POST.
// async/await — ждём ответ сервера, не блокируя программу; Task<int?> — «когда-нибудь вернёт номер или null».
// try/catch — нет сети → заявка сохраняется в локальную базу (UnsentStore) и досылается потом сама.
// Фото — второй запрос, multipart/form-data (как загрузка файла в браузере).
// ShowToUser — понятная карточка для человека; Debug — JSON только с --debug (пункт ТЗ про показ данных).
// ────────────────────────────────────────────────────

using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace HelpdeskBot;

// Отправка заявки в API.
// Перед отправкой показывает пользователю простыми словами, что уходит в поддержку.
// В режиме разработчика (--debug) дополнительно печатает адрес и JSON запроса.
// Если API недоступен, сохраняет заявку (и фото) в локальную базу и досылает её позже.
public class TicketSender
{
    private readonly string apiUrl;
    private readonly bool debug;
    private readonly UnsentStore unsent = new();
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(120) };

    // Русские буквы в JSON показываем как есть, а не кодами вида \u0410.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public TicketSender(string apiUrl, bool debug)
    {
        this.apiUrl = apiUrl.TrimEnd('/');
        this.debug = debug;
    }

    // Отправить новую заявку и, если есть, фото.
    // Возвращает номер заявки или null, если связи нет (тогда заявка сохранена и уйдёт позже).
    public async Task<int?> Send(TicketData ticket, string? photo)
    {
        ShowToUser(ticket, photo);
        Debug($"POST {apiUrl}/tickets\n{JsonSerializer.Serialize(ticket, Json)}");

        var id = await Post(ticket, photo);
        if (id == null) unsent.Add(ticket, photo);
        return id;
    }

    // Дослать заявки, сохранённые без связи. Связи всё ещё нет — тихо попробуем в следующий раз.
    public async Task ResendUnsent()
    {
        foreach (var item in unsent.All())
        {
            var id = await Post(item.Ticket, item.Photo);
            if (id == null) return;
            unsent.Remove(item);
            Console.WriteLine($"Бот: Заявка, сохранённая без связи, отправлена: №{id} «{item.Ticket.Subject}».");
        }
    }

    // Отправить заявку в API, потом фото. Номер заявки или null, если API недоступен.
    private async Task<int?> Post(TicketData ticket, string? photo)
    {
        int id;
        try
        {
            // Сама заявка — маленький JSON: ждём не больше 10 секунд (большой таймаут http — для фото).
            using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await http.PostAsJsonAsync(apiUrl + "/tickets", ticket, wait.Token);
            response.EnsureSuccessStatusCode();
            var created = await response.Content.ReadFromJsonAsync<CreatedTicket>();
            id = created!.Id;
        }
        catch (Exception error) // нет сети, сервер выключен или вернул ошибку
        {
            Debug("API недоступен: " + error.Message);
            return null;
        }

        if (photo != null && File.Exists(photo))
            await SendScreenshot(id, photo);
        return id;
    }

    // Что увидит обычный пользователь — без технических слов.
    private static void ShowToUser(TicketData ticket, string? screenshot)
    {
        var what = ticket.Problem == "Другое" ? ticket.Category : ticket.Category + " — " + ticket.Problem.ToLower();

        Console.WriteLine();
        Console.WriteLine("  Передаём в техподдержку:");
        Console.WriteLine($"    Что случилось:  {what}");
        if (ticket.Description != "")
            Console.WriteLine($"    Ваши слова:     {ticket.Description}");
        Console.WriteLine($"    Кто и где:      {ticket.AuthorName}, {ticket.Site}{(ticket.Location == "" ? "" : ", " + ticket.Location)}");
        Console.WriteLine($"    Компьютер:      {ticket.Computer}");
        if (screenshot != null)
            Console.WriteLine($"    Фото:           {Path.GetFileName(screenshot)}");
        Console.WriteLine();
    }

    // Фото уходит вторым запросом, как файл (multipart/form-data).
    // Если не получилось — заявка всё равно создана, просто без фото.
    private async Task SendScreenshot(int id, string path)
    {
        Debug($"POST {apiUrl}/tickets/{id}/screenshot  файл {Path.GetFileName(path)} ({new FileInfo(path).Length / 1024} КБ)");
        try
        {
            using var form = new MultipartFormDataContent();
            using var file = new StreamContent(File.OpenRead(path));
            form.Add(file, "file", Path.GetFileName(path));
            var response = await http.PostAsync($"{apiUrl}/tickets/{id}/screenshot", form);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception error)
        {
            Console.WriteLine("  Фото не удалось отправить, заявка создана без него.");
            Debug(error.Message);
        }
    }

    // Технические подробности — только в режиме разработчика.
    private void Debug(string text)
    {
        if (debug) Console.WriteLine("[debug] " + text.Replace("\n", "\n        "));
    }

    // Из ответа API нам нужен только номер созданной заявки.
    private record CreatedTicket(int Id);
}
