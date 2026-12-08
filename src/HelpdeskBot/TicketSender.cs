using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace HelpdeskBot;

// Отправка заявки в API. Перед отправкой показывает в терминале, какие данные уходят.
// Если API недоступен, сохраняет заявку в файл, чтобы она не потерялась.
public class TicketSender
{
    private readonly string apiUrl;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(5) };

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

    // Возвращает номер заявки или null, если отправить не удалось.
    public async Task<int?> Send(TicketData ticket)
    {
        Console.WriteLine();
        Console.WriteLine($"[Отправка] POST {apiUrl}/tickets");
        Console.WriteLine(JsonSerializer.Serialize(ticket, Json));

        try
        {
            var response = await http.PostAsJsonAsync(apiUrl + "/tickets", ticket);
            response.EnsureSuccessStatusCode();
            var created = await response.Content.ReadFromJsonAsync<CreatedTicket>();
            return created?.Id;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            var file = SaveUnsent(ticket);
            Console.WriteLine($"[Отправка] API недоступен ({error.Message}). Заявка сохранена: {file}");
            return null;
        }
    }

    private static string SaveUnsent(TicketData ticket)
    {
        var folder = Path.Combine(AppFolder.Path, "unsent");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, $"ticket-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        File.WriteAllText(file, JsonSerializer.Serialize(ticket, Json));
        return file;
    }

    // Из ответа API нам нужен только номер созданной заявки.
    private record CreatedTicket(int Id);
}
