// ── ШПАРГАЛКА ─────────────────────────────────────────
// Отправка заявки в API по HTTP.
// HttpClient — клиент HTTP. PostAsJsonAsync — превратить объект в JSON и отправить POST.
// async/await — ждём ответ сервера, не блокируя программу; Task<int?> — «когда-нибудь вернёт номер или null».
// try/catch — нет сети → заявка сохраняется в файл (unsent), бот не падает.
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
// Если API недоступен, сохраняет заявку (и фото) в файл, чтобы она не потерялась.
public class TicketSender
{
    private readonly string apiUrl;
    private readonly bool debug;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };

    // Русские буквы в JSON показываем как есть, а не кодами А.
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

    // Отправить заявку и, если есть, фото экрана.
    // Возвращает номер заявки или null, если отправить не удалось.
    public async Task<int?> Send(TicketData ticket, string? screenshot)
    {
        ShowToUser(ticket, screenshot);
        Debug($"POST {apiUrl}/tickets\n{JsonSerializer.Serialize(ticket, Json)}");

        int id;
        try
        {
            var response = await http.PostAsJsonAsync(apiUrl + "/tickets", ticket);
            response.EnsureSuccessStatusCode();
            var created = await response.Content.ReadFromJsonAsync<CreatedTicket>();
            id = created!.Id;
        }
        catch (Exception error) // нет сети, сервер выключен или вернул ошибку
        {
            var file = SaveUnsent(ticket, screenshot);
            Debug($"API недоступен: {error.Message}\nЗаявка сохранена: {file}");
            return null;
        }

        if (screenshot != null)
            await SendScreenshot(id, screenshot);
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
        Console.WriteLine($"    Кто и где:      {ticket.AuthorName}, {ticket.Location}");
        Console.WriteLine($"    Компьютер:      {ticket.Computer}");
        if (screenshot != null)
            Console.WriteLine($"    Фото экрана:    {Path.GetFileName(screenshot)}");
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

    private static string SaveUnsent(TicketData ticket, string? screenshot)
    {
        var folder = Path.Combine(AppFolder.Path, "unsent");
        Directory.CreateDirectory(folder);
        var name = $"ticket-{DateTime.Now:yyyyMMdd-HHmmss-fff}";
        var file = Path.Combine(folder, name + ".json");
        File.WriteAllText(file, JsonSerializer.Serialize(ticket, Json));
        if (screenshot != null)
            File.Copy(screenshot, Path.Combine(folder, name + Path.GetExtension(screenshot)));
        return file;
    }

    // Технические подробности — только в режиме разработчика.
    private void Debug(string text)
    {
        if (debug) Console.WriteLine("[debug] " + text.Replace("\n", "\n        "));
    }

    // Из ответа API нам нужен только номер созданной заявки.
    private record CreatedTicket(int Id);
}
