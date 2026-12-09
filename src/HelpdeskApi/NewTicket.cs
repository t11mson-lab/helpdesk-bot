// ── ШПАРГАЛКА ─────────────────────────────────────────
// Модели запросов (DTO): что присылает клиент.
// NewTicket — без Id/даты/статуса: их назначает сервер, клиент подделать не может.
// record — короткая запись класса для данных.
// string? — поле может не прийти: старая версия бота не знает о новых полях (например, Site, BotVersion).
// Сервер такую заявку всё равно принимает, недостающее = "" → обновление не ломает приём заявок.
// ────────────────────────────────────────────────────

namespace HelpdeskApi;

// То, что присылает бот при создании заявки.
// Номер, дату и статус клиент не задаёт: их назначает сервер.
// Обязательны только тема и категория, остальное старый бот может не прислать.
public record NewTicket(
    string? Subject,
    string? Category,
    string? Problem,
    int WorkTypeId,
    string? WorkType,
    string? Description,
    string? AuthorName,
    string? Site,
    string? Location,
    string? Login,
    string? Computer,
    string? BotVersion);

// Тело запроса на смену статуса.
public record StatusChange(string Status);

// Тело запроса с ответом специалиста.
public record AnswerChange(string Answer);

// Тело запроса на смену вида работ.
public record WorkTypeChange(int WorkTypeId);

// Вход сотрудника поддержки.
public record LoginRequest(string Login, string Password);
