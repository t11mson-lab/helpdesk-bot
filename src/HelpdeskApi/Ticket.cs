namespace HelpdeskApi;

public class Ticket
{
    public int Id { get; set; }
    public DateTimeOffset CreatedAt { get; set; }     // когда создана (время UTC)
    public string Subject { get; set; } = "";
    public string Category { get; set; } = "";
    public string Problem { get; set; } = "";
    public int WorkTypeId { get; set; }
    public string WorkType { get; set; } = "";
    public string Description { get; set; } = "";
    public string AuthorName { get; set; } = "";
    public string Site { get; set; } = "";
    public string Location { get; set; } = "";
    public string Login { get; set; } = "";
    public string Computer { get; set; } = "";
    public string Status { get; set; } = "Новая";     // Новая / В работе / Решена
    public string Screenshot { get; set; } = "";
    public string Answer { get; set; } = "";
    public string BotVersion { get; set; } = "";
}
