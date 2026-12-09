// ── ШПАРГАЛКА ─────────────────────────────────────────
// Отправка заявки глазами пользователя: показать, что уходит, отправить через TicketApi,
// не получилось — сохранить в UnsentStore (дошлёт фоновый агент или сам бот).
// Сама работа с HTTP — в src/Shared/TicketApi.cs (общая с агентом).
// ShowToUser — понятная карточка для человека; Debug — JSON только с --debug (пункт ТЗ про показ данных).
// ────────────────────────────────────────────────────

using System.Text.Encodings.Web;
using System.Text.Json;

namespace HelpdeskBot;

// Перед отправкой показывает пользователю простыми словами, что уходит в поддержку.
// В режиме разработчика (--debug) дополнительно печатает адрес и JSON запроса.
public class TicketSender
{
    private readonly TicketApi api;
    private readonly bool debug;
    private readonly UnsentStore unsent = new();

    // Русские буквы в JSON показываем как есть, а не кодами вида А.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public TicketSender(TicketApi api, bool debug)
    {
        this.api = api;
        this.debug = debug;
    }

    // Отправить новую заявку и, если есть, фото. Не ушла — сохраняем, она уйдёт позже сама.
    public async Task<SendResult> Send(TicketData ticket, string? photo)
    {
        ShowToUser(ticket, photo);
        Debug($"POST {api.Url}/tickets\n{JsonSerializer.Serialize(ticket, Json)}");

        var result = await api.Create(ticket, photo);
        if (result.Error != "") Debug(result.Error);
        if (result.Status == SendStatus.Sent && result.Error != "")
            Console.WriteLine("  Фото не удалось отправить, заявка создана без него.");
        if (result.Status != SendStatus.Sent) unsent.Add(ticket, photo);
        return result;
    }

    // Дослать заявки, сохранённые без связи (обычно это делает фоновый агент, бот — на всякий случай).
    public async Task ResendUnsent()
    {
        foreach (var line in await unsent.SendAll(api))
            Console.WriteLine($"Бот: Заявка, сохранённая без связи, отправлена: {line}.");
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

    // Технические подробности — только в режиме разработчика.
    private void Debug(string text)
    {
        if (debug) Console.WriteLine("[debug] " + text.Replace("\n", "\n        "));
    }
}
