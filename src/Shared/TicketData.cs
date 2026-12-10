// ────────────────────────────────────────────────────
// record — класс «только для данных»: короткая запись, поля задаются в конструкторе.
// Это то, что уходит в API (JSON). У API своя похожая модель NewTicket — разные программы, свои модели.
// BotVersion — какой версией бота создана заявка (сервер принимает и старые версии; по полю видно, у кого старый бот).
// Вопрос: «Чем record отличается от class?» — короче пишется, сравнивается по значениям, удобен для передачи данных.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Готовая заявка, которую бот отправляет в API.
// record — короткая запись класса только для хранения данных.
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
