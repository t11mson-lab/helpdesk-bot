// ────────────────────────────────────────────────────
// Версия бота = дата и время сборки, например 2026.12.9.1530 (9 декабря 2026, 15:30).
// Её вписывает scripts/publish.sh (dotnet publish -p:Version=...), в программе она читается из сборки.
// typeof(AppVersion).Assembly — «сама программа»; GetName().Version — версия, записанная в неё.
// ! после Version — «здесь точно не пусто»: версия у программы есть всегда.
// 0.0.0.0 — запуск из исходников (dotnet run): такой агент не ставит себе автозапуск.
// Версия уходит в каждой заявке → видно, у кого старый бот.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

public static class AppVersion
{
    public static readonly string Current = typeof(AppVersion).Assembly.GetName().Version!.ToString();

    // Сборка разработчика, а не из publish.sh.
    public static readonly bool IsDev = Current == "0.0.0.0";
}
