using System.Net.Http.Json;

namespace HelpdeskBot;

public enum SendStatus { Sent, NoConnection, Rejected }

public record SendResult(SendStatus Status, int Id, string Error);

public class TicketApi
{
    private readonly string apiUrl;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(120) }; // большой таймаут — для фото

    public TicketApi(string apiUrl)
    {
        this.apiUrl = apiUrl;
    }

    public async Task<SendResult> Create(TicketData ticket, string? photo)
    {
        HttpResponseMessage response;
        try
        {
            using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            response = await http.PostAsJsonAsync(apiUrl + "/tickets", ticket, wait.Token);
        }
        catch (Exception error)
        {
            return new SendResult(SendStatus.NoConnection, 0, error.Message);
        }

        if (!response.IsSuccessStatusCode)
            return new SendResult(SendStatus.Rejected, 0, $"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");

        var created = await response.Content.ReadFromJsonAsync<CreatedTicket>();
        var id = created!.Id;

        if (photo != null && File.Exists(photo))
        {
            var photoError = await SendScreenshot(id, photo);
            if (photoError != "") return new SendResult(SendStatus.Sent, id, "Фото не отправлено: " + photoError);
        }
        return new SendResult(SendStatus.Sent, id, "");
    }

    private async Task<string> SendScreenshot(int id, string path)
    {
        try
        {
            using var form = new MultipartFormDataContent();
            using var file = new StreamContent(File.OpenRead(path));
            form.Add(file, "file", Path.GetFileName(path));
            var response = await http.PostAsync($"{apiUrl}/tickets/{id}/screenshot", form);
            response.EnsureSuccessStatusCode();
            return "";
        }
        catch (Exception error)
        {
            return error.Message;
        }
    }

    private record CreatedTicket(int Id);
}
