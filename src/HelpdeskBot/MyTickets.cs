using System.Net.Http.Json;

namespace HelpdeskBot;

public class MyTickets
{
    private readonly string apiUrl;
    private readonly string login;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(5) };

    public MyTickets(string apiUrl, string login)
    {
        this.apiUrl = apiUrl;
        this.login = login;
    }

    public async Task Show()
    {
        List<TicketInfo>? tickets;
        try
        {
            tickets = await http.GetFromJsonAsync<List<TicketInfo>>($"{apiUrl}/my-tickets?login={Uri.EscapeDataString(login)}");
        }
        catch (Exception)
        {
            Console.WriteLine("Бот: Сейчас нет связи с сервером, список заявок недоступен.");
            return;
        }

        if (tickets == null || tickets.Count == 0)
        {
            Console.WriteLine("Бот: У вас пока нет заявок.");
            return;
        }

        Console.WriteLine("Бот: Ваши заявки:");
        foreach (var ticket in tickets)
        {
            Console.WriteLine($"  №{ticket.Id} · {ticket.Status} · {ticket.Subject}");
            if (ticket.Answer != "")
                Console.WriteLine("     Ответ поддержки: " + ticket.Answer.Replace("\n", "\n     "));
        }
    }

    private record TicketInfo(int Id, string Subject, string Status, string Answer);
}
