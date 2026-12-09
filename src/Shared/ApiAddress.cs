// ── ШПАРГАЛКА ─────────────────────────────────────────
// Адрес API по порядку: переменная HELPDESK_API_URL → файл api-url.txt рядом с программой → localhost.
// ?? — «если слева null, взять правое».
// AppContext.BaseDirectory — папка, где лежит exe (там же api-url.txt).
// Общий для бота и агента: оба ходят на один и тот же сервер.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

public static class ApiAddress
{
    // Файл удобен для раздачи exe сотрудникам: администратор один раз пишет туда адрес сервера.
    public static string Read()
    {
        var urlFile = Path.Combine(AppContext.BaseDirectory, "api-url.txt");
        var url = Environment.GetEnvironmentVariable("HELPDESK_API_URL")
            ?? (File.Exists(urlFile) ? File.ReadAllText(urlFile).Trim() : "http://localhost:5180");
        return url.TrimEnd('/');
    }
}
