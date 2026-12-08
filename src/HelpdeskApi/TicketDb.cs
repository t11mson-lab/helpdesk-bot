// ── ШПАРГАЛКА ─────────────────────────────────────────
// DbContext — связь с базой через Entity Framework Core.
// DbSet<Ticket> Tickets — таблица: Add, Find, Where, ToList → EF сам пишет SQL.
// : DbContext — наследование: берём готовую работу с базой и добавляем свою таблицу.
// Вопрос: «Где наследование?» — здесь (TicketDb : DbContext) и в миграциях (: Migration).
// ────────────────────────────────────────────────────

using Microsoft.EntityFrameworkCore;

namespace HelpdeskApi;

// Связь с базой данных через Entity Framework Core.
// DbSet<Ticket> — это таблица Tickets: в неё можно добавлять строки и делать запросы.
public class TicketDb : DbContext
{
    public TicketDb(DbContextOptions<TicketDb> options) : base(options) { }

    public DbSet<Ticket> Tickets => Set<Ticket>();
}
