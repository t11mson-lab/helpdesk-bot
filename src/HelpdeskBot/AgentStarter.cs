// ── ШПАРГАЛКА ─────────────────────────────────────────
// Бот при каждом запуске запускает фонового агента (HelpdeskAgent рядом с exe бота).
// Агент уже работает → новая копия сразу выходит (замок agent.lock), так что запускать можно смело.
// Агент не должен держать окно бота (иначе окно ждёт, пока агент завершится):
//   Windows: UseShellExecute = true — запуск через оболочку, ничего не наследуется;
//   Linux: UseShellExecute = false + Redirect… — у агента свои потоки ввода-вывода вместо терминала.
// try/catch — не запустился (например, запрещён политикой) — бот работает и без агента,
// просто досылает заявки сам при запуске.
// Вопрос: «Зачем отдельная программа?» — бот консольный (окно), агент — без окна и живёт, когда бот закрыт.
// ────────────────────────────────────────────────────

using System.Diagnostics;

namespace HelpdeskBot;

public static class AgentStarter
{
    public static void Start()
    {
        var name = OperatingSystem.IsWindows() ? "HelpdeskAgent.exe" : "HelpdeskAgent";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        if (!File.Exists(path)) return; // запуск из исходников (dotnet run) — агента рядом нет

        var info = new ProcessStartInfo(path) { WorkingDirectory = AppContext.BaseDirectory };
        if (OperatingSystem.IsWindows())
        {
            info.UseShellExecute = true;
        }
        else
        {
            info.UseShellExecute = false;
            info.RedirectStandardInput = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
        }

        try
        {
            Process.Start(info);
        }
        catch (Exception)
        {
            // Не запустился — ничего страшного, бот дошлёт заявки сам при следующем запуске.
        }
    }
}
