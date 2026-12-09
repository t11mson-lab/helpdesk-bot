// ── ШПАРГАЛКА ─────────────────────────────────────────
// Бот при каждом запуске запускает фонового агента (HelpdeskAgent рядом с exe бота).
// Агент уже работает → новая копия сразу выходит (замок agent.lock), так что запускать можно смело.
// BackgroundProcess.Start — запустить, не отдавая агенту окно бота.
// try/catch — не запустился (например, запрещён политикой) — бот работает и без агента,
// просто досылает заявки сам при запуске.
// Вопрос: «Зачем отдельная программа?» — бот консольный (окно), агент — без окна и живёт, когда бот закрыт.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

public static class AgentStarter
{
    public static void Start()
    {
        var name = OperatingSystem.IsWindows() ? "HelpdeskAgent.exe" : "HelpdeskAgent";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        if (!File.Exists(path)) return; // запуск из исходников (dotnet run) — агента рядом нет

        try
        {
            BackgroundProcess.Start(path);
        }
        catch (Exception)
        {
            // Не запустился — ничего страшного, бот дошлёт заявки сам при следующем запуске.
        }
    }
}
