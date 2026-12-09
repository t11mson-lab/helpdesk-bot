// ── ШПАРГАЛКА ─────────────────────────────────────────
// Автозапуск агента при входе в систему — без прав администратора, только для своей учётки.
// Windows: реестр HKCU\...\CurrentVersion\Run — программы оттуда Windows запускает при входе.
// Linux: служба systemd пользователя (~/.config/systemd/user), systemctl --user enable.
//   Restart=on-failure — упал с ошибкой → systemd поднимет снова (обычный выход, «уже работает» — нет).
//   KillMode=process — после обновления агент запускает новую копию и выходит; systemd её не трогает.
// Записываем при каждом запуске агента: папку с ботом могли перенести — путь обновится.
// ────────────────────────────────────────────────────

using System.Diagnostics;
using Microsoft.Win32;
using HelpdeskBot;

namespace HelpdeskAgent;

public static class Autostart
{
    public static void Register()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
                key.SetValue("HelpdeskAgent", $"\"{Environment.ProcessPath}\"");
            }
            else
            {
                RegisterSystemd();
            }
        }
        catch (Exception error)
        {
            Log.Write("Автозапуск не настроен: " + error.Message);
        }
    }

    private static void RegisterSystemd()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "systemd", "user");
        var file = Path.Combine(folder, "helpdesk-agent.service");
        var text = $"""
            [Unit]
            Description=Helpdesk bot agent: sends saved tickets, updates the bot

            [Service]
            ExecStart="{Environment.ProcessPath}"
            Restart=on-failure
            RestartSec=30
            KillMode=process

            [Install]
            WantedBy=default.target

            """;
        if (File.Exists(file) && File.ReadAllText(file) == text) return; // уже настроено

        Directory.CreateDirectory(folder);
        File.WriteAllText(file, text);
        Run("systemctl", "--user daemon-reload");
        Run("systemctl", "--user enable helpdesk-agent.service");
        Log.Write("Автозапуск настроен: " + file);
    }

    // Выполнить команду; её вывод — в журнал агента, а не на экран пользователя.
    private static void Run(string program, string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo(program, arguments)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        })!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (output.Trim() != "") Log.Write($"{program} {arguments}: {output.Trim()}");
    }
}
