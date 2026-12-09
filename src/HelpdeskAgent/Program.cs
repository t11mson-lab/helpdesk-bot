// ── ШПАРГАЛКА ─────────────────────────────────────────
// Фоновый агент: программа без окна, работает, даже когда бот закрыт. Пользователь о ней не знает.
// Раз в минуту досылает заявки, сохранённые без связи. Больше ничего не делает.
// Обновлений сам не качает: антивирус считает самообновление вирусным поведением —
// новые версии раздаёт администратор (Kaspersky Security Center или вручную).
// Запускается: ботом при каждом запуске и сам при входе в систему (Autostart).
// agent.lock — замок: второй агент видит, что первый уже работает, и сразу выходит.
// PosixSignalRegistration — на Linux не завершаться от закрытия терминала (SIGHUP) и Ctrl+C (SIGINT).
// while (true) + Task.Delay — бесконечный цикл с паузой: «проверил — подождал минуту — снова».
// ────────────────────────────────────────────────────

using System.Runtime.InteropServices;
using HelpdeskAgent;
using HelpdeskBot;

// У агента нет окна: если он упадёт, причина должна остаться в журнале.
AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Агент упал: " + e.ExceptionObject);

using var instance = AppFolder.TryLock("agent.lock");
if (instance == null) return; // агент уже работает

// Linux: агент запущен из терминала бота — не умирать вместе с терминалом.
using var hangup = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGHUP, signal => signal.Cancel = true);
using var interrupt = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGINT, signal => signal.Cancel = true);

Log.Write($"Агент запущен, версия {AppVersion.Current}, папка {AppContext.BaseDirectory}");
if (!AppVersion.IsDev) Autostart.Register();

var api = new TicketApi(ApiAddress.Read());
var unsent = new UnsentStore();

while (true)
{
    foreach (var line in await unsent.SendAll(api))
        Log.Write("Дослана заявка " + line);

    await Task.Delay(TimeSpan.FromMinutes(1));
}
