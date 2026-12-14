using System.Text.Encodings.Web;
using System.Text.Json;

namespace HelpdeskApi;

public class TicketArchive
{
    private readonly string folder;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerOptions.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public TicketArchive(string folder)
    {
        this.folder = folder;
        Directory.CreateDirectory(folder);
    }

    public void Save(Ticket ticket)
    {
        File.WriteAllText(Path.Combine(folder, ticket.Id + ".json"), JsonSerializer.Serialize(ticket, Json));
    }
}
