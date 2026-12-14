using Microsoft.EntityFrameworkCore;

namespace HelpdeskApi;

public class TicketDb : DbContext
{
    public TicketDb(DbContextOptions<TicketDb> options) : base(options) { }

    public DbSet<Ticket> Tickets => Set<Ticket>();
}
