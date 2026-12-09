// ── ШПАРГАЛКА ─────────────────────────────────────────
// Заявка в базе: одно свойство = один столбец таблицы Tickets (EF Core делает это сам).
// Id — первичный ключ, номер выдаёт база.
// Добавили свойство → dotnet ef migrations add … → при запуске API столбец добавится, данные останутся.
// ────────────────────────────────────────────────────

namespace HelpdeskApi;

// Заявка в техподдержку. Так она хранится в базе данных
// (одно свойство = один столбец таблицы Tickets).
public class Ticket
{
    public int Id { get; set; }                       // номер заявки, база выдаёт сама
    public DateTimeOffset CreatedAt { get; set; }     // когда создана (время UTC)
    public string Subject { get; set; } = "";         // тема: «Принтер: не печатает, каб. 34, Бахыт»
    public string Category { get; set; } = "";        // вид работ: «Принтер / сканер»
    public string Problem { get; set; } = "";         // уточнение: «Не печатает / не сканирует»
    public int WorkTypeId { get; set; }               // вид работ из справочника поддержки: 142
    public string WorkType { get; set; } = "";        // его название: «МФУ - Настройка работы»
    public string Description { get; set; } = "";     // текст пользователя своими словами
    public string AuthorName { get; set; } = "";      // как представился сотрудник
    public string Site { get; set; } = "";            // объект (участок) из справочника: «Бахыт»
    public string Location { get; set; } = "";        // где находится: «каб. 34», «склад»
    public string Login { get; set; } = "";           // учётная запись Windows/Linux
    public string Computer { get; set; } = "";        // имя компьютера
    public string Status { get; set; } = "Новая";     // Новая / В работе / Решена
    public string Screenshot { get; set; } = "";      // имя файла фото, "" — фото нет
    public string Answer { get; set; } = "";          // ответ специалиста, "" — ещё не ответили
    public string BotVersion { get; set; } = "";      // версия бота: «2026.12.9.1530», "" — бот до появления версий
}
