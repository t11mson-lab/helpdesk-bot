// ────────────────────────────────────────────────────
// Отправка заявки глазами пользователя: показать, что уходит, отправить через TicketApi,
// не получилось — сохранить в UnsentStore (дошлёт фоновый агент или сам бот).
// Сама работа с HTTP — в src/Shared/TicketApi.cs (общая с агентом).
// ShowToUser — понятная карточка «Передаём в техподдержку» (пункт ТЗ: показать, какие данные уходят).
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

public class TicketSender
{
    private readonly TicketApi api;
    private readonly UnsentStore unsent = new();

    public TicketSender(TicketApi api)
    {
        this.api = api;
    }

    // Отправить новую заявку и, если есть, фото. Не ушла — сохраняем, она уйдёт позже сама.
    public async Task<SendResult> Send(TicketData ticket, string? photo)
    {
        ShowToUser(ticket, photo);

        var result = await api.Create(ticket, photo);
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
}
