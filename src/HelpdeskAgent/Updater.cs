// ── ШПАРГАЛКА ─────────────────────────────────────────
// Тихое обновление бота: пользователя ни о чём не спрашиваем.
// Главное правило: файл РАБОТАЮЩЕЙ программы не трогаем. exe в один файл (single-file) по ходу работы
// подгружает из себя части .NET; подменить файл под ним — программа упадёт.
// 1. Download: скачать manifest.txt (версия + SHA-256 каждого файла) и подпись, проверить подпись.
//    Версия на сервере не новее нашей → ничего не делаем (так нельзя подсунуть старую версию).
//    Скачать все файлы, сверить хеши, сохранить рядом как «new.имя» (new.HelpdeskBot.exe —
//    расширение .exe остаётся последним, иначе Windows не поймёт, что это программа).
// 2. InstallBot (каждую минуту): файлы бота ставим, только когда ни одно окно бота не открыто (bot.lock).
// 3. Агент: StartNewAgent запускает «new.HelpdeskAgent --replace» и старый агент выходит.
//    ReplaceAgent (новая версия, работает из new.…): ждёт выхода старой, копирует себя на место, запускает.
// Любая ошибка → запись в журнал, попытка позже; бот продолжает работать на старой версии.
// ────────────────────────────────────────────────────

using System.Security.Cryptography;
using System.Text;
using HelpdeskBot;

namespace HelpdeskAgent;

public class Updater
{
    private static readonly string Folder = AppContext.BaseDirectory;      // где лежат exe бота и агента
    private static readonly string Os = OperatingSystem.IsWindows() ? "windows" : "linux";
    private static readonly string AgentFile = Path.Combine(Folder, OperatingSystem.IsWindows() ? "HelpdeskAgent.exe" : "HelpdeskAgent");
    private static readonly string NewAgentFile = Path.Combine(Folder, "new." + Path.GetFileName(AgentFile));

    private readonly string filesUrl;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromMinutes(10) };

    public Updater(string apiUrl)
    {
        filesUrl = $"{apiUrl}/bot/files/{Os}/";
    }

    // Скачать новую версию, если она есть. true — файлы «new.…» лежат рядом, агенту пора смениться.
    public async Task<bool> Download()
    {
        if (AppVersion.IsDev) return false;
        try
        {
            var manifest = await http.GetByteArrayAsync(filesUrl + "manifest.txt");
            var signature = await http.GetByteArrayAsync(filesUrl + "manifest.txt.sig");
            if (!UpdateKey.Verify(manifest, signature))
            {
                Log.Write("Обновление отклонено: подпись не совпала");
                return false;
            }

            // Первая строка — версия, дальше «хеш  имя файла» (так пишет sha256sum).
            var lines = Encoding.UTF8.GetString(manifest).Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var version = Version.Parse(lines[0].Trim());
            if (version <= AppVersion.Current) return false;

            // Сначала скачать и проверить все файлы, и только потом записать: не будет половины обновления.
            var files = new Dictionary<string, byte[]>();
            foreach (var line in lines.Skip(1))
            {
                var parts = line.Trim().Split("  ", 2);
                var name = Path.GetFileName(parts[1]);
                var bytes = await http.GetByteArrayAsync(filesUrl + name);
                if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != parts[0])
                {
                    Log.Write($"Обновление отклонено: файл {name} не совпал с подписанным списком");
                    return false;
                }
                files[name] = bytes;
            }

            foreach (var (name, bytes) in files)
            {
                var file = Path.Combine(Folder, "new." + name);
                await File.WriteAllBytesAsync(file, bytes);
                MakeExecutable(file);
            }
            Log.Write($"Скачана версия {version}");
            return true;
        }
        catch (Exception error) // нет связи, нет файла на сервере, нет прав на запись…
        {
            Log.Write("Обновление не удалось: " + error.Message);
            return false;
        }
    }

    // Поставить скачанные файлы бота (всё «new.…», кроме агента), если сейчас не открыто ни одно окно бота.
    public static void InstallBot()
    {
        var files = Directory.GetFiles(Folder, "new.*").Where(file => Path.GetFileName(file) != Path.GetFileName(NewAgentFile)).ToList();
        if (files.Count == 0) return;

        using var noBot = AppFolder.TryLock("bot.lock");
        if (noBot == null) return; // бот открыт — попробуем через минуту

        try
        {
            foreach (var file in files)
                File.Move(file, Path.Combine(Folder, Path.GetFileName(file)["new.".Length..]), overwrite: true);
            Log.Write("Бот обновлён до версии " + AppVersion.Current);
        }
        catch (Exception error)
        {
            Log.Write("Не удалось заменить файлы бота: " + error.Message);
        }
    }

    // Запустить новую версию агента из «new.…». true — запущена, старому агенту пора выйти.
    public static bool StartNewAgent()
    {
        try
        {
            BackgroundProcess.Start(NewAgentFile, "--replace");
            return true;
        }
        catch (Exception error)
        {
            Log.Write("Не удалось запустить новую версию агента: " + error.Message);
            return false;
        }
    }

    // Мы — новая версия, запущенная из «new.HelpdeskAgent --replace».
    // Ждём, пока старый агент выйдет (освободит замок), копируем себя на его место и запускаем.
    public static void ReplaceAgent()
    {
        FileStream? oldAgentGone = null;
        for (int i = 0; i < 30 && oldAgentGone == null; i++)
        {
            oldAgentGone = AppFolder.TryLock("agent.lock");
            if (oldAgentGone == null) Thread.Sleep(1000);
        }
        if (oldAgentGone == null)
        {
            Log.Write("Старый агент не завершился, обновление агента отложено");
            return;
        }

        using (oldAgentGone)
        {
            // Windows отпускает файл вышедшей программы не сразу — несколько попыток.
            for (int i = 1; ; i++)
            {
                try
                {
                    File.Copy(Environment.ProcessPath!, AgentFile, overwrite: true);
                    break;
                }
                catch (IOException) when (i < 10)
                {
                    Thread.Sleep(1000);
                }
            }
            MakeExecutable(AgentFile);
        }
        Log.Write("Агент обновлён до версии " + AppVersion.Current);
        BackgroundProcess.Start(AgentFile); // последним: запущенный агент удалит наш файл new.…
    }

    // Удалить new.HelpdeskAgent, оставшийся от прошлого обновления (файлы бота new.… ждут закрытия бота).
    public static void CleanUp()
    {
        try { File.Delete(NewAgentFile); } catch (Exception) { }
    }

    // Linux: файл должен быть исполняемым (rwxr-xr-x). На Windows не нужно.
    private static void MakeExecutable(string file)
    {
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
    }
}
