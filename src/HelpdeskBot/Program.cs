using System.Text;
using HelpdeskBot;

Console.OutputEncoding = Encoding.UTF8; // русские буквы в консоли Windows

var apiUrl = ApiAddress.Read();
AgentStarter.Start();

var profile = new UserProfile();
profile.Load();

var bot = new Bot(profile, new TicketSender(new TicketApi(apiUrl)), new MyTickets(apiUrl, profile.Login));
await bot.Run();
