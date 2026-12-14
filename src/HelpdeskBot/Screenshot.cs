namespace HelpdeskBot;

public static class Screenshot
{
    private static readonly string[] Extensions = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".heic", ".tif", ".tiff"];

    public static string? FindPath(string answer)
    {
        var path = answer.Trim().Trim('"', '\'');
        path = path.Replace("\\ ", " ");           // в Linux пробелы в пути экранируются: ошибка\ 1.png

        var extension = Path.GetExtension(path).ToLower();
        if (!Extensions.Contains(extension)) return null;
        if (!File.Exists(path)) return null;
        return Path.GetFullPath(path);
    }
}
