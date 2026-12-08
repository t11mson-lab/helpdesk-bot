// ── ШПАРГАЛКА ─────────────────────────────────────────
// Узнаёт путь к картинке, если файл перетащили в окно терминала.
// Убирает кавычки и экранирование пробелов, проверяет расширение и что файл существует.
// string? — вернёт null, если это не путь к картинке.
// Размер (до 100 МБ) проверяет API.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Фото (скриншот или снимок с телефона). Если перетащить файл в окно терминала, туда вставляется его путь,
// иногда в кавычках: "C:\Users\Бахыт\Desktop\ошибка.png" или '/home/user/ошибка.png'.
// Этот класс узнаёт такой путь в ответе пользователя.
public static class Screenshot
{
    private static readonly string[] Extensions = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".heic", ".tif", ".tiff"];

    // Если весь ответ — путь к картинке, вернуть этот путь, иначе null.
    public static string? FindPath(string answer)
    {
        var path = answer.Trim().Trim('"', '\'');  // убираем кавычки вокруг пути
        path = path.Replace("\\ ", " ");           // в Linux пробелы в пути экранируются: ошибка\ 1.png

        var extension = Path.GetExtension(path).ToLower();
        if (!Extensions.Contains(extension)) return null; // не картинка
        if (!File.Exists(path)) return null;              // такого файла нет
        return Path.GetFullPath(path);
    }
}
