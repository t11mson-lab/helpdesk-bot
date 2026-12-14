namespace HelpdeskApi;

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

public record StatusChange(string Status);

public record AnswerChange(string Answer);

public record WorkTypeChange(int WorkTypeId);
