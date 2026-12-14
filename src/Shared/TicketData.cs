namespace HelpdeskBot;

// Новые поля добавляем только в конец: заявки, сохранённые старой версией, читаются без них.
public record TicketData(
    string Subject,
    string Category,
    string Problem,
    int WorkTypeId,
    string WorkType,
    string Description,
    string AuthorName,
    string Site,
    string Location,
    string Login,
    string Computer,
    string? BotVersion);
