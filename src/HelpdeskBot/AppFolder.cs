// ── ШПАРГАЛКА ─────────────────────────────────────────
// Путь к папке бота: Windows %APPDATA%\HelpdeskBot, Linux ~/.config/HelpdeskBot.
// static readonly — вычисляется один раз и не меняется.
// Туда пишут profile.txt и unsent.db (заявки без связи) — без прав администратора.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Папка бота в профиле пользователя:
// Windows — %APPDATA%\HelpdeskBot, Linux — ~/.config/HelpdeskBot.
// Писать туда можно без прав администратора.
public static class AppFolder
{
    public static readonly string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create),
        "HelpdeskBot");
}
