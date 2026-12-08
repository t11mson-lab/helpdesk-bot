using Microsoft.EntityFrameworkCore;

namespace HelpdeskApi;

// Связь с базой данных через Entity Framework Core.
// DbSet<Ticket> — это таблица Tickets: в неё можно добавлять строки и делать запросы.
public class TicketDb : DbContext
{
    public TicketDb(DbContextOptions<TicketDb> options) : base(options) { }

    public DbSet<Ticket> Tickets => Set<Ticket>();
}
