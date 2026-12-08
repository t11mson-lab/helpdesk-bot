// ── ШПАРГАЛКА ─────────────────────────────────────────
// Команда «мои заявки»: GET /my-tickets?login=… → номер, тема, статус, ответ поддержки.
// GetFromJsonAsync — запрос и превращение JSON обратно в объекты (десериализация).
// private record TicketInfo — боту нужны только 4 поля, остальное из ответа игнорируется.
// Uri.EscapeDataString — безопасно подставить логин в адрес.
// ────────────────────────────────────────────────────

using System.Net.Http.Json;

namespace HelpdeskBot;

// Команда «мои заявки»: последние заявки пользователя со статусом и ответом поддержки.
public class MyTickets
{
    private readonly string apiUrl;
    private readonly string login;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(5) };

    public MyTickets(string apiUrl, string login)
    {
        this.apiUrl = apiUrl.TrimEnd('/');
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
        foreach (var ticket in tickets) // API отдаёт 10 последних, новые сверху
        {
            Console.WriteLine($"  №{ticket.Id} · {ticket.Status} · {ticket.Subject}");
            if (ticket.Answer != "")
                Console.WriteLine("     Ответ поддержки: " + ticket.Answer.Replace("\n", "\n     "));
        }
    }

    // Из заявки боту нужны только эти поля.
    private record TicketInfo(int Id, string Subject, string Status, string Answer);
}
