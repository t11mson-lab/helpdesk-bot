namespace HelpdeskBot;

public static class Attachment
{
    private const long MaxSize = 100 * 1024 * 1024; // такой же лимит у API

    public static string? FindPath(string answer)
    {
        var path = answer.Trim().Trim('"', '\'');
        if (!OperatingSystem.IsWindows()) path = path.Replace("\\", "");   // Linux экранирует пробелы и скобки: отчёт\ \(1\).zip

        if (!Path.IsPathFullyQualified(path)) return null;
        if (!File.Exists(path) && !Directory.Exists(path)) return null;
        return path;
    }

    public static string Problem(string path)
    {
        if (Directory.Exists(path)) return "Это папка. Сожмите её в архив и перетащите архив.";
        try
        {
            using var file = File.OpenRead(path);
            if (file.Length > MaxSize) return "Файл больше 100 МБ, отправить его не получится.";
            return "";
        }
        catch (Exception)
        {
            return "Файл не читается. Если он открыт в другой программе, закройте его и перетащите ещё раз.";
        }
    }
}
