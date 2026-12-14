using System.Runtime.InteropServices;
using HelpdeskAgent;
using HelpdeskBot;

// У агента нет окна: если он упадёт, причина должна остаться в журнале.
AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Агент упал: " + e.ExceptionObject);

using var instance = AppFolder.TryLock("agent.lock");
if (instance == null) return;

// Linux: агент запущен из терминала бота — не умирать вместе с терминалом.
using var hangup = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGHUP, signal => signal.Cancel = true);
using var interrupt = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGINT, signal => signal.Cancel = true);

Log.Write($"Агент запущен, версия {AppVersion.Current}, папка {AppContext.BaseDirectory}");

var api = new TicketApi(ApiAddress.Read());
var unsent = new UnsentStore();

while (true)
{
    foreach (var line in await unsent.SendAll(api))
        Log.Write("Дослана заявка " + line);

    if (unsent.All().Count == 0) break;
    await Task.Delay(TimeSpan.FromMinutes(1));
}

Log.Write("Неотправленных заявок нет, агент завершён");
