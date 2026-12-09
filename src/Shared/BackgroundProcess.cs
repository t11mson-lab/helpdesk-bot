// ── ШПАРГАЛКА ─────────────────────────────────────────
// Запуск программы «в фоне»: новая программа не должна держать окно или терминал того, кто её запустил,
// иначе окно бота (или терминал на Linux) ждёт, пока агент завершится.
// Windows: UseShellExecute = true — запуск через оболочку, ничего не наследуется.
// Linux: UseShellExecute = false + Redirect… — у программы свои потоки ввода-вывода вместо терминала.
// Нужен боту (запуск агента) и агенту (запуск новой версии после обновления).
// ────────────────────────────────────────────────────

using System.Diagnostics;

namespace HelpdeskBot;

public static class BackgroundProcess
{
    public static void Start(string path, string arguments = "")
    {
        var info = new ProcessStartInfo(path, arguments) { WorkingDirectory = Path.GetDirectoryName(path)! };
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
        Process.Start(info);
    }
}
