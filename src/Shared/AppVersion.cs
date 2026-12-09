// ── ШПАРГАЛКА ─────────────────────────────────────────
// Версия бота = дата и время сборки, например 2026.12.9.1530 (9 декабря 2026, 15:30).
// Её вписывает scripts/publish.sh (dotnet publish -p:Version=...), в программе она читается из сборки.
// 0.0.0.0 — запуск из исходников (dotnet run): такой бот не обновляется и не ставит автозапуск.
// Версия уходит в каждой заявке → в админке видно, кто сидит на старом боте.
// ────────────────────────────────────────────────────

using System.Reflection;

namespace HelpdeskBot;

public static class AppVersion
{
    public static readonly Version Current = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0, 0);

    // Сборка разработчика, а не из publish.sh.
    public static bool IsDev => Current == new Version(0, 0, 0, 0);
}
