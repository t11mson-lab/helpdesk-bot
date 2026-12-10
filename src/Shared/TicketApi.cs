// ────────────────────────────────────────────────────
// Отправка заявки в API по HTTP. Общий код бота и фонового агента, на экран ничего не пишет.
// HttpClient — клиент HTTP. PostAsJsonAsync — превратить объект в JSON и отправить POST.
// async/await — ждём ответ сервера, не блокируя программу.
// enum SendStatus — три исхода, и они разные:
//   NoConnection — сервер не ответил (нет сети, выключен) → повторить позже;
//   Rejected     — сервер ответил ошибкой → заявку оставить, но следующие не ждут её;
//   Sent         — принята, Id — её номер.
// Фото — второй запрос, multipart/form-data (как загрузка файла в браузере).
// ────────────────────────────────────────────────────

using System.Net.Http.Json;

namespace HelpdeskBot;

public enum SendStatus { Sent, NoConnection, Rejected }

// Чем закончилась отправка: исход, номер заявки (0 — не создана), текст ошибки ("" — ошибки нет).
public record SendResult(SendStatus Status, int Id, string Error);

public class TicketApi
{
    private readonly string apiUrl;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(120) }; // большой таймаут — для фото

    public TicketApi(string apiUrl)
    {
        this.apiUrl = apiUrl;
    }

    public string Url => apiUrl;

    // Создать заявку, потом отправить фото (если есть).
    public async Task<SendResult> Create(TicketData ticket, string? photo)
    {
        HttpResponseMessage response;
        try
        {
            // Сама заявка — маленький JSON: ждём не больше 10 секунд.
            using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            response = await http.PostAsJsonAsync(apiUrl + "/tickets", ticket, wait.Token);
        }
        catch (Exception error) // сервер не ответил
        {
            return new SendResult(SendStatus.NoConnection, 0, error.Message);
        }

        if (!response.IsSuccessStatusCode) // ответил, но не принял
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

    // Фото уходит вторым запросом, как файл. Возвращает "" или текст ошибки.
    // Если не получилось — заявка всё равно создана, просто без фото.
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

    // Из ответа API нам нужен только номер созданной заявки.
    private record CreatedTicket(int Id);
}
