// ────────────────────────────────────────────────────
// Точка входа бота: создаёт объекты и запускает диалог. Логики здесь нет.
// Адрес API — ApiAddress.Read(): файл api-url.txt рядом с ботом, иначе localhost.
// AgentStarter.Start() — запустить фонового агента (досылает заявки, когда бот закрыт).
// new — создание объекта.
// Объекты передаются в Bot через конструктор → видно, от чего зависит бот, части можно заменить.
// await — дождаться окончания асинхронной работы (бот ходит в сеть).
// Вопрос: «Где начинается программа?» — здесь, top-level statements вместо Main().
// ────────────────────────────────────────────────────

using System.Text;
using HelpdeskBot;

Console.OutputEncoding = Encoding.UTF8; // русские буквы в консоли Windows

var apiUrl = ApiAddress.Read();
AgentStarter.Start();

var profile = new UserProfile();
profile.Load();

var bot = new Bot(profile, new TicketSender(new TicketApi(apiUrl)), new MyTickets(apiUrl, profile.Login));
await bot.Run();
