namespace HelpdeskBot;

// Диалог с пользователем в терминале.
// Задача — за 2–3 простых вопроса (ответы цифрами) собрать заявку,
// которую специалисту не придётся переспрашивать.
public class Bot
{
    private readonly UserProfile profile;
    private readonly TicketSender sender;
    private string? screenshot; // путь к фото экрана для текущей заявки (может не быть)

    public Bot(UserProfile profile, TicketSender sender)
    {
        this.profile = profile;
        this.sender = sender;
    }

    // Главный цикл: читаем сообщение, собираем заявку, отправляем, ждём следующую.
    public async Task Run()
    {
        Say("Здравствуйте! Это техподдержка. Напишите, что случилось.");
        Say("Если есть фото экрана — перетащите файл в это окно и нажмите Enter.");
        Say("(чтобы закрыть бота, напишите «выход»)");

        while (true)
        {
            var first = Ask();
            if (first is null) break;   // пользователь вышел
            if (first == "") continue;  // пустая строка — ждём дальше

            var ticket = BuildTicket(first);
            if (ticket is null) break;

            var id = await sender.Send(ticket, screenshot);
            screenshot = null; // следующая заявка начинается без фото
            Say(id is null
                ? "Сейчас нет связи с сервером. Заявка сохранена на компьютере, сообщите о ней специалисту."
                : $"Заявка №{id} принята: «{ticket.Subject}». Специалист свяжется с вами.");
            Say("Если есть ещё вопрос — просто напишите.");
        }
        Say("До свидания!");
    }

    // Собрать заявку. Возвращает null, если пользователь вышел посреди диалога.
    private TicketData? BuildTicket(string first)
    {
        Category? category = null;
        string description = "";

        // Вариант 1: человек сразу написал цифру из меню, например «2 не печатает».
        var (number, rest) = SplitNumber(first);
        if (number is not null)
        {
            category = Catalog.FindByNumber(number.Value);
            description = rest;
        }

        // Вариант 2: написал словами, например «не печатает принтер» — угадываем и просим подтвердить.
        if (category is null)
        {
            var guess = Catalog.Guess(first);
            if (guess is not null)
            {
                var answer = Ask($"Похоже, это «{guess.Title}». Верно?\n  1 - да\n  2 - нет");
                if (answer is null) return null;
                description = first; // текст пригодится в любом случае
                if (answer.StartsWith('1') || answer.ToLower().StartsWith("да"))
                    category = guess;
            }
        }

        // Вариант 3: просто поздоровался или угадать не вышло — показываем меню.
        if (category is null)
        {
            var answer = Ask(Catalog.Menu() + "\nМожно сразу с описанием, например: 2 не печатает");
            if (answer is null) return null;

            (number, rest) = SplitNumber(answer);
            category = number is null ? null : Catalog.FindByNumber(number.Value);
            if (category is null)
            {
                // Цифру не написал. Не мучаем повторным вопросом: пробуем угадать, иначе «Другое».
                category = Catalog.Guess(answer) ?? Catalog.Other;
                description = Join(description, answer);
            }
            else
            {
                description = Join(description, rest);
            }
        }

        // Второй вопрос: что именно (если у категории есть варианты).
        string problem = "Другое";
        if (category.Options.Length > 0)
        {
            var answer = Ask(OptionsText(category));
            if (answer is null) return null;

            var (option, optionText) = SplitNumber(answer);
            if (option is >= 1 && option <= category.Options.Length)
            {
                problem = category.Options[option.Value - 1];
                description = Join(description, optionText);
            }
            else
            {
                description = Join(description, answer);
            }
        }

        // Третий вопрос: описание своими словами, если его ещё нет.
        if (description == "")
        {
            var text = problem == "Другое"
                ? "Опишите проблему в двух словах:"
                : "Если хотите, добавьте пару слов (или просто нажмите Enter):";
            var answer = Ask(text);
            if (answer is null) return null;
            description = answer;
        }

        // Имя и кабинет — только при самом первом обращении с этого компьютера.
        if (!profile.IsFilled)
        {
            var answer = Ask("Последний вопрос, больше не спрошу: как вас зовут и номер кабинета?\nНапример: Бахыт, 34");
            if (answer is null) return null;
            profile.Fill(answer);
        }

        return new TicketData(
            Subject: MakeSubject(category, problem, description),
            Category: category.Title,
            Problem: problem,
            Description: description,
            AuthorName: profile.Name,
            Cabinet: profile.Cabinet,
            Login: profile.Login,
            Computer: profile.Computer);
    }

    // Тема для специалиста: «Принтер: не печатает / не сканирует, каб. 34, Бахыт».
    private string MakeSubject(Category category, string problem, string description)
    {
        var what = problem != "Другое" ? problem : description;
        if (what == "") what = "без описания";
        if (what.Length > 50) what = what[..50] + "…";
        what = char.ToLower(what[0]) + what[1..];
        return $"{category.ShortTitle}: {what}, каб. {profile.Cabinet}, {profile.Name}";
    }

    private static string OptionsText(Category category)
    {
        var lines = category.Options.Select((option, index) => $"  {index + 1} - {option}");
        return $"{category.Title}. Что именно?\n" + string.Join("\n", lines);
    }

    // «2 не печатает» → (2, "не печатает»); «привет» → (null, "привет").
    private static (int? Number, string Text) SplitNumber(string text)
    {
        text = text.Trim();
        int digits = 0;
        while (digits < text.Length && char.IsDigit(text[digits])) digits++;
        if (digits == 0 || digits > 2) return (null, text);
        return (int.Parse(text[..digits]), text[digits..].Trim(' ', '.', ',', '-', ')'));
    }

    private static string Join(string first, string second) =>
        string.Join(". ", new[] { first, second }.Where(part => part != ""));

    private static void Say(string text) => Console.WriteLine("Бот: " + text.Replace("\n", "\n     "));

    // Показать вопрос (если есть) и прочитать ответ. null — пользователь вышел.
    // Фото экрана можно прислать в любой момент: оно запоминается, а вопрос ждёт ответа дальше.
    private string? Ask(string? question = null)
    {
        if (question is not null) Say(question);
        while (true)
        {
            Console.Write("> ");
            var answer = Console.ReadLine();
            if (answer is null) return null; // ввод закрыт (Ctrl+Z / Ctrl+D)
            answer = answer.Trim();
            if (answer.ToLower() is "выход" or "exit") return null;

            var path = Screenshot.FindPath(answer);
            if (path is null) return answer;

            if (new FileInfo(path).Length > Screenshot.MaxBytes)
            {
                Say("Файл больше 10 МБ, такой не отправить. Можно продолжать без него.");
            }
            else
            {
                screenshot = path;
                Say($"Фото прикреплено: {Path.GetFileName(path)}");
            }
            Say(question is null ? "Теперь напишите, что случилось." : "Продолжим: " + question.Split('\n')[0]);
        }
    }
}
