using System.Diagnostics;

namespace HelpdeskBot;

public static class AgentStarter
{
    public static void Start()
    {
        var name = OperatingSystem.IsWindows() ? "HelpdeskAgent.exe" : "HelpdeskAgent";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        if (!File.Exists(path)) return;

        var free = AppFolder.TryLock("agent.lock");
        if (free == null) return;
        free.Dispose();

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
