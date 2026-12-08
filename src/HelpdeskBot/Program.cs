// ── ШПАРГАЛКА ─────────────────────────────────────────
// Точка входа бота: создаёт объекты и запускает диалог. Логики здесь нет.
// ?? — «если слева null, взять правое»: адрес API по умолчанию.
// args — параметры запуска (--debug). new — создание объекта.
// Объекты передаются в Bot через конструктор → видно, от чего зависит бот, части можно заменить.
// await — дождаться окончания асинхронной работы (бот ходит в сеть).
// Вопрос: «Где начинается программа?» — здесь, top-level statements вместо Main().
// ────────────────────────────────────────────────────

﻿using System.Text;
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

var bot = new Bot(profile, new TicketSender(apiUrl, debug), new MyTickets(apiUrl, profile.Login));
await bot.Run();
