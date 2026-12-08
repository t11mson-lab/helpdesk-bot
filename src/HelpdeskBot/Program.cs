using System.Text;
using HelpdeskBot;

// Точка входа. Здесь только собираем объекты и запускаем бота.
Console.OutputEncoding = Encoding.UTF8; // русские буквы в консоли Windows

// Адрес API: из переменной окружения или по умолчанию (docker compose публикует порт 5180).
var apiUrl = Environment.GetEnvironmentVariable("HELPDESK_API_URL") ?? "http://localhost:5180";

// Режим разработчика: «dotnet run --project src/HelpdeskBot -- --debug»
// показывает адрес API и JSON, который уходит на сервер.
var debug = args.Contains("--debug");

var profile = new UserProfile();
profile.Load();

var bot = new Bot(profile, new TicketSender(apiUrl, debug), new TicketUpdates(apiUrl, profile.Login));
await bot.Run();
