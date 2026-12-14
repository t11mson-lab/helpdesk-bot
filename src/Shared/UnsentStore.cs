using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace HelpdeskBot;

public record UnsentTicket(long Id, TicketData Ticket, string FilePath);

public class UnsentStore
{
    private readonly string connectionString = "Data Source=" + Path.Combine(AppFolder.Path, "unsent.db");
    private readonly string fileFolder = Path.Combine(AppFolder.Path, "unsent-files");

    public UnsentStore()
    {
        Directory.CreateDirectory(AppFolder.Path);
        using var connection = Open();
        var command = connection.CreateCommand();
        // Столбец называется Photo с тех пор, когда прикреплять можно было только фото.
        command.CommandText = "CREATE TABLE IF NOT EXISTS Unsent (Id INTEGER PRIMARY KEY AUTOINCREMENT, Ticket TEXT NOT NULL, Photo TEXT)";
        command.ExecuteNonQuery();
    }

    public void Add(TicketData ticket, string? file)
    {
        string copy = "";
        if (file != null && File.Exists(file))
        {
            Directory.CreateDirectory(fileFolder);
            copy = Path.Combine(fileFolder, Guid.NewGuid() + Path.GetExtension(file));
            File.Copy(file, copy);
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
            var file = reader.IsDBNull(2) ? "" : reader.GetString(2); // в старых записях вместо "" — пусто (NULL)
            result.Add(new UnsentTicket(reader.GetInt64(0), ticket, file));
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
            var result = await api.Create(item.Ticket, item.FilePath);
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

        if (File.Exists(item.FilePath)) File.Delete(item.FilePath);
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }
}
