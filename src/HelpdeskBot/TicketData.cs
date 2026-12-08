namespace HelpdeskBot;

// Готовая заявка, которую бот отправляет в API.
// record — короткая запись класса только для хранения данных.
public record TicketData(
    string Subject,
    string Category,
    string Problem,
    string Description,
    string AuthorName,
    string Location,
    string Login,
    string Computer);
