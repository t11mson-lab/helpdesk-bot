namespace HelpdeskBot;

public class TicketSender
{
    private readonly TicketApi api;
    private readonly UnsentStore unsent = new();

    public TicketSender(TicketApi api)
    {
        this.api = api;
    }

    public async Task<SendResult> Send(TicketData ticket, string? file)
    {
        ShowToUser(ticket, file);
        Console.WriteLine("Бот: Отправляю…");

        var result = await api.Create(ticket, file);
        if (result.Status == SendStatus.Sent && result.Error != "")
            Console.WriteLine("  Файл не удалось отправить, заявка создана без него.");
        if (result.Status != SendStatus.Sent)
        {
            unsent.Add(ticket, file);
            AgentStarter.Start();
        }
        return result;
    }

    public async Task ResendUnsent()
    {
        if (unsent.All().Count == 0) return;
        Console.WriteLine("Бот: Есть неотправленные заявки, пробую отправить…");
        foreach (var line in await unsent.SendAll(api))
            Console.WriteLine($"Бот: Заявка, сохранённая без связи, отправлена: {line}.");
        if (unsent.All().Count > 0) AgentStarter.Start();
    }

    private static void ShowToUser(TicketData ticket, string? file)
    {
        var what = ticket.Problem == "Другое" ? ticket.Category : ticket.Category + " — " + ticket.Problem.ToLower();

        Console.WriteLine();
        Console.WriteLine("  Передаём в техподдержку:");
        Console.WriteLine($"    Что случилось:  {what}");
        if (ticket.Description != "")
            Console.WriteLine($"    Ваши слова:     {ticket.Description}");
        Console.WriteLine($"    Кто и где:      {ticket.AuthorName}, {ticket.Site}{(ticket.Location == "" ? "" : ", " + ticket.Location)}");
        Console.WriteLine($"    Компьютер:      {ticket.Computer}");
        if (file != null)
            Console.WriteLine($"    Файл:           {Path.GetFileName(file)}");
        Console.WriteLine();
    }
}
