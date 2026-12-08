using System.Net.Http.Json;

namespace HelpdeskBot;

// Ответы техподдержки на заявки этого пользователя.
// Бот спрашивает у API заявки своей учётной записи и показывает, что изменилось.
public class TicketUpdates
{
    private readonly string apiUrl;
    private readonly string login;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(5) };

    // Здесь запоминаем, какие ответы и статусы пользователь уже видел, чтобы не показывать их снова.
    private static readonly string SeenFile = Path.Combine(AppFolder.Path, "seen.txt");

    public TicketUpdates(string apiUrl, string login)
    {
        this.apiUrl = apiUrl.TrimEnd('/');
        this.login = login;
    }

    // Показать новости: новый ответ или новый статус. Нет связи — молча пропускаем.
    public async Task ShowNew()
    {
        var tickets = await Load();
        if (tickets == null) return;

        var seen = ReadSeen();
        bool first = true;
        foreach (var ticket in tickets)
        {
            if (ticket.Status == "Новая" && ticket.Answer == "") continue; // заявку ещё не трогали
            if (seen.Contains(Key(ticket))) continue;                      // уже показывали

            if (first) Console.WriteLine("Бот: Есть новости по вашим заявкам:");
            first = false;
            Print(ticket);
            seen.Add(Key(ticket));
        }
        SaveSeen(seen);
    }

    // Команда «мои заявки»: последние 10 заявок пользователя.
    public async Task ShowAll()
    {
        var tickets = await Load();
        if (tickets == null)
        {
            Console.WriteLine("Бот: Сейчас нет связи с сервером, список заявок недоступен.");
            return;
        }
        if (tickets.Count == 0)
        {
            Console.WriteLine("Бот: У вас пока нет заявок.");
            return;
        }

        Console.WriteLine("Бот: Ваши заявки:");
        foreach (var ticket in tickets.Take(10))
            Print(ticket);

        var seen = ReadSeen();
        foreach (var ticket in tickets) seen.Add(Key(ticket));
        SaveSeen(seen);
    }

    private static void Print(TicketInfo ticket)
    {
        Console.WriteLine($"  №{ticket.Id} · {ticket.Status} · {ticket.Subject}");
        if (ticket.Answer != "")
            Console.WriteLine("     Ответ поддержки: " + ticket.Answer.Replace("\n", "\n     "));
    }

    // Заявки этого пользователя из API (новые сверху). null — нет связи.
    private async Task<List<TicketInfo>?> Load()
    {
        try
        {
            return await http.GetFromJsonAsync<List<TicketInfo>>($"{apiUrl}/tickets?login={Uri.EscapeDataString(login)}");
        }
        catch (Exception)
        {
            return null;
        }
    }

    // «Отпечаток» состояния заявки: изменится статус или ответ — изменится и он.
    private static string Key(TicketInfo ticket) =>
        $"{ticket.Id}|{ticket.Status}|{ticket.Answer}".Replace("\n", " ");

    private static HashSet<string> ReadSeen() =>
        File.Exists(SeenFile) ? new HashSet<string>(File.ReadAllLines(SeenFile)) : new HashSet<string>();

    private static void SaveSeen(HashSet<string> seen)
    {
        try
        {
            Directory.CreateDirectory(AppFolder.Path);
            File.WriteAllLines(SeenFile, seen);
        }
        catch (Exception)
        {
            // Не сохранилось — в следующий раз просто покажем новости ещё раз.
        }
    }

    // Из заявки боту нужны только эти поля.
    private record TicketInfo(int Id, string Subject, string Status, string Answer);
}
