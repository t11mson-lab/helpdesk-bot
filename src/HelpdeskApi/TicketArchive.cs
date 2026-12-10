// ── ШПАРГАЛКА ─────────────────────────────────────────
// Архив заявок в JSON: каждая заявка — отдельный файл archive/<номер>.json.
// Файл перезаписывается при каждом изменении заявки (создали, сменили статус, ответили…),
// поэтому в нём всегда последнее состояние. Основное хранилище — база SQLite, архив — её копия
// в простом текстовом виде: его можно открыть блокнотом или забрать другой системой.
// JsonSerializer.Serialize — превратить объект в текст JSON.
// WriteIndented — с отступами (читать удобно); UnsafeRelaxedJsonEscaping — русские буквы как есть, а не А.
// ────────────────────────────────────────────────────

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

    // Записать заявку в её файл (старое содержимое файла заменяется).
    public void Save(Ticket ticket)
    {
        File.WriteAllText(Path.Combine(folder, ticket.Id + ".json"), JsonSerializer.Serialize(ticket, Json));
    }
}
