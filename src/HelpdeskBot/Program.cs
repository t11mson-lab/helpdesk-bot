// ── ШПАРГАЛКА ─────────────────────────────────────────
// Точка входа бота: создаёт объекты и запускает диалог. Логики здесь нет.
// Адрес API — ApiAddress.Read(): переменная → файл api-url.txt → localhost.
// AgentStarter.Start() — запустить фонового агента (досылает заявки, когда бот закрыт).
// args — параметры запуска (--debug). new — создание объекта.
// Объекты передаются в Bot через конструктор → видно, от чего зависит бот, части можно заменить.
// await — дождаться окончания асинхронной работы (бот ходит в сеть).
// Вопрос: «Где начинается программа?» — здесь, top-level statements вместо Main().
// ────────────────────────────────────────────────────

using System.Text;
using HelpdeskBot;

// Точка входа. Здесь только собираем объекты и запускаем бота.
Console.OutputEncoding = Encoding.UTF8; // русские буквы в консоли Windows

var apiUrl = ApiAddress.Read();

// Режим разработчика: «dotnet run --project src/HelpdeskBot -- --debug»
// показывает адрес API, версию и JSON, который уходит на сервер.
var debug = args.Contains("--debug");
if (debug) Console.WriteLine($"[debug] API: {apiUrl}, версия бота: {AppVersion.Current}");

AgentStarter.Start();

var profile = new UserProfile();
profile.Load();

var bot = new Bot(profile, new TicketSender(new TicketApi(apiUrl), debug), new MyTickets(apiUrl, profile.Login));
await bot.Run();
