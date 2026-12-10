// ────────────────────────────────────────────────────
// Адрес API: файл api-url.txt рядом с программой, а если его нет — localhost (запуск на своём компьютере).
// AppContext.BaseDirectory — папка, где лежит exe (там же api-url.txt).
// ? : — короткий if: условие ? если да : если нет.
// Общий для бота и агента: оба ходят на один и тот же сервер.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

public static class ApiAddress
{
    // Файл удобен для раздачи exe сотрудникам: администратор один раз пишет туда адрес сервера.
    public static string Read()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "api-url.txt");
        var url = File.Exists(file) ? File.ReadAllText(file).Trim() : "http://localhost:5180";
        return url.TrimEnd('/');
    }
}
