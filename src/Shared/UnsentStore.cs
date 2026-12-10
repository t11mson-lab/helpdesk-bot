// ────────────────────────────────────────────────────
// Заявки, которые не ушли, хранятся в локальной базе SQLite бота (unsent.db в AppFolder).
// Досылает их SendAll: фоновый агент — раз в минуту (даже когда бот закрыт), бот — при запуске и перед заявкой.
// Замок send.lock (AppFolder.TryLock): досылает кто-то один, иначе одна заявка ушла бы дважды.
// Нет связи → стоп, остальные тоже не уйдут. Сервер отказал одной → она ждёт, следующие идут дальше.
// Работа с базой всегда одинаковая: открыть соединение (Open) → создать команду → текст SQL → выполнить.
// CREATE TABLE IF NOT EXISTS — таблица создаётся один раз.
// Параметры $ticket, $photo — значения передаются отдельно от SQL (защита от SQL-инъекций).
// Фото копируется в папку бота: оригинал пользователь мог удалить, пока не было связи. "" — фото нет.
// ────────────────────────────────────────────────────

using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace HelpdeskBot;

// Одна неотправленная заявка: номер строки в локальной базе, заявка и путь к копии фото ("" — без фото).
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

    // Сохранить заявку (в виде JSON) и копию фото.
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

    // Все неотправленные заявки, старые первыми.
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

    // Дослать все сохранённые заявки. Возвращает, что ушло: «№12 «Принтер: …»».
    public async Task<List<string>> SendAll(TicketApi api)
    {
        var sent = new List<string>();
        using var busy = AppFolder.TryLock("send.lock");
        if (busy == null) return sent; // сейчас досылает другая программа (бот или агент)

        foreach (var item in All())
        {
            var result = await api.Create(item.Ticket, item.Photo);
            if (result.Status == SendStatus.NoConnection) break;   // связи нет — остальные тоже не уйдут
            if (result.Status == SendStatus.Rejected) continue;    // сервер не принял — оставим, следующие не ждут
            Remove(item);
            sent.Add($"№{result.Id} «{item.Ticket.Subject}»");
        }
        return sent;
    }

    // Заявка дошла: убрать её из базы и удалить копию фото.
    private void Remove(UnsentTicket item)
    {
        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Unsent WHERE Id = $id";
        command.Parameters.AddWithValue("$id", item.Id);
        command.ExecuteNonQuery();

        if (File.Exists(item.Photo)) File.Delete(item.Photo); // "" — фото не было, такого файла нет
    }

    // Открыть соединение с файлом базы. using там, где его вызвали, закроет соединение после работы.
    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }
}
