using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace HelpdeskBot;

public record UnsentTicket(long Id, TicketData Ticket, string Photo);

public class UnsentStore
{
    private readonly string connectionString = "Data Source=" + Path.Combine(AppFolder.Path, "unsent.db");
    private readonly string photoFolder = Path.Combine(AppFolder.Path, "unsent-photos");

    public UnsentStore()
    {
        Directory.CreateDirectory(AppFolder.Path);
        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE IF NOT EXISTS Unsent (Id INTEGER PRIMARY KEY AUTOINCREMENT, Ticket TEXT NOT NULL, Photo TEXT)";
        command.ExecuteNonQuery();
    }

    public void Add(TicketData ticket, string? photo)
    {
        string copy = "";
        if (photo != null)
        {
            Directory.CreateDirectory(photoFolder);
            copy = Path.Combine(photoFolder, Guid.NewGuid() + Path.GetExtension(photo));
            File.Copy(photo, copy);
        }

        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Unsent (Ticket, Photo) VALUES ($ticket, $photo)";
        command.Parameters.AddWithValue("$ticket", JsonSerializer.Serialize(ticket));
        command.Parameters.AddWithValue("$photo", copy);
        command.ExecuteNonQuery();
    }

    public List<UnsentTicket> All()
    {
        var result = new List<UnsentTicket>();
        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Ticket, Photo FROM Unsent ORDER BY Id";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var ticket = JsonSerializer.Deserialize<TicketData>(reader.GetString(1))!;
            var photo = reader.IsDBNull(2) ? "" : reader.GetString(2); // в старых записях вместо "" — пусто (NULL)
            result.Add(new UnsentTicket(reader.GetInt64(0), ticket, photo));
        }
        return result;
    }

    public async Task<List<string>> SendAll(TicketApi api)
    {
        var sent = new List<string>();
        using var busy = AppFolder.TryLock("send.lock");
        if (busy == null) return sent;

        foreach (var item in All())
        {
            var result = await api.Create(item.Ticket, item.Photo);
            if (result.Status == SendStatus.NoConnection) break;
            if (result.Status == SendStatus.Rejected) continue;
            Remove(item);
            sent.Add($"№{result.Id} «{item.Ticket.Subject}»");
        }
        return sent;
    }

    private void Remove(UnsentTicket item)
    {
        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Unsent WHERE Id = $id";
        command.Parameters.AddWithValue("$id", item.Id);
        command.ExecuteNonQuery();

        if (File.Exists(item.Photo)) File.Delete(item.Photo);
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }
}
