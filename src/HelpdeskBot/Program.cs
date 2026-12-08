using System.Text;
using HelpdeskBot;

// Точка входа. Здесь только собираем объекты и запускаем бота.
Console.OutputEncoding = Encoding.UTF8; // русские буквы в консоли Windows

// Адрес API: из переменной окружения или по умолчанию (docker compose публикует порт 5180).
var apiUrl = Environment.GetEnvironmentVariable("HELPDESK_API_URL") ?? "http://localhost:5180";

var profile = new UserProfile();
profile.Load();

var bot = new Bot(profile, new TicketSender(apiUrl));
await bot.Run();
