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
            // Журнал не должен ронять агента: не записалось — работаем дальше.
        }
    }
}
