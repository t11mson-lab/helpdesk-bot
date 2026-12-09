// ── ШПАРГАЛКА ─────────────────────────────────────────
// Журнал агента: у агента нет окна, поэтому всё, что он делает, пишется в agent.log в папке бота.
// Файл больше 1 МБ — начинаем заново, чтобы не разрастался.
// try/catch — журнал не должен ронять агента.
// ────────────────────────────────────────────────────

using HelpdeskBot;

namespace HelpdeskAgent;

public static class Log
{
    private static readonly string FilePath = Path.Combine(AppFolder.Path, "agent.log");

    public static void Write(string text)
    {
        try
        {
            if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 1024 * 1024) File.Delete(FilePath);
            File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}{Environment.NewLine}");
        }
        catch (Exception)
        {
        }
    }
}
