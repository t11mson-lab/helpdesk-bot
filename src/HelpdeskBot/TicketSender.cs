using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace HelpdeskBot;

// Отправка заявки в API. Перед отправкой показывает в терминале, какие данные уходят.
// Если API недоступен, сохраняет заявку (и фото) в файл, чтобы она не потерялась.
public class TicketSender
{
    private readonly string apiUrl;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };

    // Русские буквы в JSON показываем как есть, а не кодами А.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public TicketSender(string apiUrl)
    {
        this.apiUrl = apiUrl.TrimEnd('/');
    }

    // Отправить заявку и, если есть, фото экрана.
    // Возвращает номер заявки или null, если отправить не удалось.
    public async Task<int?> Send(TicketData ticket, string? screenshot)
    {
        Console.WriteLine();
        Console.WriteLine($"[Отправка] POST {apiUrl}/tickets");
        Console.WriteLine(JsonSerializer.Serialize(ticket, Json));

        int id;
        try
        {
            var response = await http.PostAsJsonAsync(apiUrl + "/tickets", ticket);
            response.EnsureSuccessStatusCode();
            var created = await response.Content.ReadFromJsonAsync<CreatedTicket>();
            id = created!.Id;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            var file = SaveUnsent(ticket, screenshot);
            Console.WriteLine($"[Отправка] API недоступен ({error.Message}). Заявка сохранена: {file}");
            return null;
        }

        if (screenshot is not null)
            await SendScreenshot(id, screenshot);
        return id;
    }

    // Фото уходит вторым запросом, как файл (multipart/form-data).
    // Если не получилось — заявка всё равно создана, просто без фото.
    private async Task SendScreenshot(int id, string path)
    {
        var size = new FileInfo(path).Length / 1024;
        Console.WriteLine($"[Отправка] POST {apiUrl}/tickets/{id}/screenshot  файл: {Path.GetFileName(path)} ({size} КБ)");
        try
        {
            using var form = new MultipartFormDataContent();
            using var file = new StreamContent(File.OpenRead(path));
            form.Add(file, "file", Path.GetFileName(path));
            var response = await http.PostAsync($"{apiUrl}/tickets/{id}/screenshot", form);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or IOException)
        {
            Console.WriteLine($"[Отправка] Фото не отправлено ({error.Message}). Заявка №{id} создана без него.");
        }
    }

    private static string SaveUnsent(TicketData ticket, string? screenshot)
    {
        var folder = Path.Combine(AppFolder.Path, "unsent");
        Directory.CreateDirectory(folder);
        var name = $"ticket-{DateTime.Now:yyyyMMdd-HHmmss-fff}";
        var file = Path.Combine(folder, name + ".json");
        File.WriteAllText(file, JsonSerializer.Serialize(ticket, Json));
        if (screenshot is not null)
            File.Copy(screenshot, Path.Combine(folder, name + Path.GetExtension(screenshot)));
        return file;
    }

    // Из ответа API нам нужен только номер созданной заявки.
    private record CreatedTicket(int Id);
}
