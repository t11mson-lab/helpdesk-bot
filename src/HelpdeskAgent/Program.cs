// ── ШПАРГАЛКА ─────────────────────────────────────────
// Фоновый агент: программа без окна, работает, даже когда бот закрыт. Пользователь о ней не знает.
// Раз в минуту: досылает заявки, сохранённые без связи; ставит скачанное обновление бота, если бот закрыт.
// Раз в час: проверяет, нет ли на сервере новой версии.
// Запускается: ботом при каждом запуске и сам при входе в систему (Autostart).
// agent.lock — замок: второй агент видит, что первый уже работает, и сразу выходит.
// --replace — так запускается новая версия агента после скачивания (см. Updater.ReplaceAgent).
// PosixSignalRegistration — на Linux не завершаться от закрытия терминала (SIGHUP) и Ctrl+C (SIGINT).
// while (true) + Task.Delay — бесконечный цикл с паузой: «проверил — подождал минуту — снова».
// ────────────────────────────────────────────────────

using System.Runtime.InteropServices;
using HelpdeskAgent;
using HelpdeskBot;

// У агента нет окна: если он упадёт, причина должна остаться в журнале.
AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Агент упал: " + e.ExceptionObject);

if (args.Contains("--replace"))
{
    Updater.ReplaceAgent();
    return;
}

var instance = AppFolder.TryLock("agent.lock");
if (instance == null) return; // агент уже работает

// Linux: агент запущен из терминала бота — не умирать вместе с терминалом.
using var hangup = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGHUP, signal => signal.Cancel = true);
using var interrupt = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGINT, signal => signal.Cancel = true);

Log.Write($"Агент запущен, версия {AppVersion.Current}, папка {AppContext.BaseDirectory}");
Updater.CleanUp();
if (!AppVersion.IsDev) Autostart.Register();

var apiUrl = ApiAddress.Read();
var api = new TicketApi(apiUrl);
var unsent = new UnsentStore();
var updater = new Updater(apiUrl);
var nextUpdateCheck = DateTime.Now; // первая проверка — сразу при запуске

while (true)
{
    foreach (var line in await unsent.SendAll(api))
        Log.Write("Дослана заявка " + line);

    Updater.InstallBot();

    if (DateTime.Now >= nextUpdateCheck)
    {
        nextUpdateCheck = DateTime.Now.AddHours(1);
        if (await updater.Download() && Updater.StartNewAgent())
        {
            instance.Dispose(); // новая версия ждёт этот замок
            Log.Write("Агент передал работу новой версии");
            return;
        }
    }

    await Task.Delay(TimeSpan.FromMinutes(1));
}
