// ── ШПАРГАЛКА ─────────────────────────────────────────
// record — класс «только для данных»: короткая запись, поля задаются в конструкторе.
// Это то, что уходит в API (JSON). У API своя похожая модель NewTicket — разные программы, свои модели.
// Вопрос: «Чем record отличается от class?» — короче пишется, сравнивается по значениям, удобен для передачи данных.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Готовая заявка, которую бот отправляет в API.
// record — короткая запись класса только для хранения данных.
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
    string Computer);
