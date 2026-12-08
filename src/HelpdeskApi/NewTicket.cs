namespace HelpdeskApi;

// То, что присылает бот при создании заявки.
// Номер, дату и статус клиент не задаёт: их назначает сервер.
public record NewTicket(
    string Subject,
    string Category,
    string Problem,
    string Description,
    string AuthorName,
    string Location,
    string Login,
    string Computer);

// Тело запроса на смену статуса.
public record StatusChange(string Status);

// Тело запроса с ответом специалиста.
public record AnswerChange(string Answer);

// Вход сотрудника поддержки.
public record LoginRequest(string Login, string Password);
