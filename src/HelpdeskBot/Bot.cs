// ── ШПАРГАЛКА ─────────────────────────────────────────
// Диалог: задаёт вопросы по очереди и собирает TicketData.
// Поля category/problem/description/details — ответы по текущей заявке, каждый Ask… заполняет своё.
// Методы Ask… возвращают bool: false = пользователь написал «выход».
// while (true) + return — повторяем вопрос, пока не будет правильного ответа (несуществующий пункт).
// out — метод возвращает несколько значений (ReadNumber: успех, число, остаток текста), как int.TryParse.
// out _ — значение не нужно, важно только «есть ли цифра в начале».
// ChooseFromMenu — один разбор «цифра + текст» и для первого сообщения, и для ответа на меню.
// private — внутренние шаги диалога, снаружи вызывается только Run().
// ?: — короткий if: условие ? если да : если нет.
// Вопрос: «Как бот понимает цифру?» — ReadNumber делит строку по первому пробелу и пробует int.TryParse.
// Вопрос: «Почему не больше 3 вопросов?» — категория, уточнение, описание (если его ещё нет); имя и место — один раз.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Диалог с пользователем в терминале.
// Задача — за 2–3 простых вопроса (ответы цифрами) собрать заявку,
// которую специалисту не придётся переспрашивать.
public class Bot
{
    private readonly UserProfile profile;
    private readonly TicketSender sender;
    private readonly MyTickets myTickets;

    // Ответы по текущей заявке. Каждый вопрос заполняет своё поле.
    private Category category = Catalog.Other;
    private Option problem = Catalog.Other.Options[0]; // выбранный вариант (по умолчанию «Другое»)
    private string description = "";  // всё, что человек написал о проблеме
    private string details = "";      // то, что он написал уже после выбора категории
    private string? screenshot; // путь к фото, если прислали

    public Bot(UserProfile profile, TicketSender sender, MyTickets myTickets)
    {
        this.profile = profile;
        this.sender = sender;
        this.myTickets = myTickets;
    }

    // Главный цикл: читаем сообщение, собираем заявку, отправляем, ждём следующую.
    public async Task Run()
    {
        Say("Здравствуйте! Это техподдержка. Напишите, что случилось.");
        Say("Если есть фото или скриншот — перетащите файл в это окно и нажмите Enter.");
        Say("Посмотреть свои заявки и ответы: «мои заявки». Закрыть бота: «выход».");

        while (true)
        {
            await sender.ResendUnsent(); // заявки, сохранённые без связи, уходят сами

            var first = Ask();
            if (first == null) break;   // пользователь вышел
            if (first == "") continue;  // пустая строка — ждём дальше
            if (first.ToLower() == "мои заявки")
            {
                await myTickets.Show();
                continue;
            }

            var ticket = BuildTicket(first);
            if (ticket == null) break;

            var result = await sender.Send(ticket, screenshot);
            screenshot = null; // фото ушло с этой заявкой, следующая начнётся без него
            if (result.Status == SendStatus.Sent)
                Say($"Заявка №{result.Id} принята. Специалист свяжется с вами. Ответ можно посмотреть командой «мои заявки».");
            else if (result.Status == SendStatus.NoConnection)
                Say("Сейчас нет связи с сервером. Заявка сохранена и отправится сама, как только связь появится, даже если закрыть бота.");
            else
                Say("Сервер не принял заявку. Она сохранена, отправка повторится сама. Если срочно — позвоните в техподдержку.");
            Say("Если есть ещё вопрос — просто напишите.");
        }
        Say("До свидания!");
    }

    // Собрать заявку: по очереди задаём вопросы. null — пользователь вышел посреди диалога.
    private TicketData? BuildTicket(string first)
    {
        category = Catalog.Other;
        problem = Catalog.Other.Options[0];
        description = "";
        details = "";

        if (!AskCategory(first)) return null;
        if (!AskProblem()) return null;
        if (!AskDescription()) return null;
        if (!AskProfile()) return null;

        return new TicketData(
            Subject: MakeSubject(),
            Category: category.Title,
            Problem: problem.Title,
            WorkTypeId: problem.WorkTypeId,
            WorkType: problem.WorkType,
            Description: description,
            AuthorName: profile.Name,
            Site: profile.Site,
            Location: profile.Location,
            Login: profile.Login,
            Computer: profile.Computer,
            BotVersion: AppVersion.Current.ToString());
    }

    // Вопрос 1: что случилось (категория). Возвращает false, если пользователь вышел.
    private bool AskCategory(string first)
    {
        // Сразу написал цифру из меню, например «2 не печатает».
        if (ChooseFromMenu(first)) return true;

        // Написал словами, например «не печатает принтер» — угадываем и просим подтвердить.
        var guess = Catalog.Guess(first);
        if (guess != null)
        {
            description = first; // текст пригодится, но это ещё не подробности: категорию угадали по нему
            var answer = Ask($"Похоже, это «{guess.Title}». Верно?\n  1 - да\n  2 - нет");
            if (answer == null) return false;
            if (answer.StartsWith("1") || answer.ToLower().StartsWith("да"))
            {
                category = guess;
                return true;
            }
        }

        // Просто поздоровался или угадали неверно — показываем меню.
        while (true)
        {
            var reply = Ask(Catalog.Menu() + "\nМожно сразу с описанием, например: 2 не печатает");
            if (reply == null) return false;
            if (ChooseFromMenu(reply)) return true;

            if (ReadNumber(reply, out _, out _))
            {
                Say("Такого пункта нет. Выберите цифру из списка.");
                continue;
            }

            // Цифру не написал. Не мучаем повторным вопросом: пробуем угадать, иначе «Другое».
            category = Catalog.Guess(reply) ?? Catalog.Other;
            AddDetails(reply);
            return true;
        }
    }

    // Вопрос 2: что именно (если у категории есть варианты).
    private bool AskProblem()
    {
        problem = category.Options[category.Options.Length - 1]; // пока не выбрал — «Другое»
        if (category.Options.Length == 1) return true;           // кроме «Другое» вариантов нет

        while (true)
        {
            var answer = Ask(OptionsText());
            if (answer == null) return false;

            if (!ReadNumber(answer, out int number, out string text))
            {
                AddDetails(answer); // ответил словами — сохраним как описание
                return true;
            }

            if (number >= 1 && number <= category.Options.Length)
            {
                problem = category.Options[number - 1];
                AddDetails(text);
                return true;
            }
            Say($"Такого пункта нет. Выберите цифру от 1 до {category.Options.Length}.");
        }
    }

    // Вопрос 3: пара слов своими словами.
    // Если выбрано «Другое», без подробностей специалисту непонятно, что случилось, — спрашиваем обязательно.
    // Если проблема понятна из меню, спрашиваем, только когда человек вообще ничего не написал.
    private bool AskDescription()
    {
        if (problem.Title == "Другое" && details != "") return true;
        if (problem.Title != "Другое" && description != "") return true;

        var question = problem.Title == "Другое"
            ? "Опишите проблему в двух словах:"
            : "Если хотите, добавьте пару слов (или просто нажмите Enter):";
        var answer = Ask(question);
        if (answer == null) return false;

        AddDetails(answer);
        return true;
    }

    // Имя и место — только при самом первом обращении с этого компьютера.
    private bool AskProfile()
    {
        if (profile.IsFilled) return true;

        var name = Ask("Ещё пара вопросов, они только в первый раз. Как вас зовут?");
        if (name == null) return false;

        var site = AskSite();
        if (site == null) return false;

        var place = Ask("Кабинет или место на объекте (например: каб. 34, склад). Не нужно — нажмите Enter:");
        if (place == null) return false;

        profile.Fill(name, site, place);
        return true;
    }

    // Объект: пишут часть названия. Одно совпадение — берём его, несколько — уточняем цифрой,
    // ничего не нашли — показываем весь список. Возвращает null, если пользователь вышел.
    private string? AskSite()
    {
        var answer = Ask("На каком объекте вы работаете? Напишите название или его часть, например: Самарское");
        var shown = new List<string>(); // список, который показали последним (для ответа цифрой)

        while (answer != null)
        {
            if (int.TryParse(answer, out int number) && number >= 1 && number <= shown.Count)
                return shown[number - 1];

            var found = Sites.Find(answer);
            if (found.Count == 1)
            {
                Say("Объект: " + found[0]);
                return found[0];
            }

            shown = found.Count > 1 ? found : Sites.All.ToList();
            var text = found.Count > 1 ? "Уточните, какой объект:" : "Не нашёл такой объект. Выберите цифру из списка:";
            for (int i = 0; i < shown.Count; i++)
                text += $"\n  {i + 1} - {shown[i]}";
            answer = Ask(text);
        }
        return null;
    }

    // Тема для специалиста: «Принтер: не печатает / не сканирует, каб. 34, Бахыт».
    private string MakeSubject()
    {
        // Что писать в теме: вариант из меню, а если «Другое» — слова самого человека.
        var what = problem.Title;
        if (problem.Title == "Другое") what = details;
        if (what == "") what = description;
        if (what == "") what = "без описания";
        if (what.Length > 50) what = what.Substring(0, 50) + "…";
        what = char.ToLower(what[0]) + what.Substring(1);
        return $"{category.ShortTitle}: {what}, {profile.Where}, {profile.Name}";
    }

    private string OptionsText()
    {
        var text = $"{category.Title}. Что именно?";
        for (int i = 0; i < category.Options.Length; i++)
            text += $"\n  {i + 1} - {category.Options[i].Title}";
        return text;
    }

    // Ответ начинается с цифры из меню («2 не печатает») — выбрать категорию, остаток текста — в описание.
    private bool ChooseFromMenu(string answer)
    {
        if (!ReadNumber(answer, out int number, out string text)) return false;
        var chosen = Catalog.FindByNumber(number);
        if (chosen == null) return false;

        category = chosen;
        AddDetails(text);
        return true;
    }

    // «2 не печатает» → number = 2, text = «не печатает». Нет цифры в начале → false.
    private static bool ReadNumber(string answer, out int number, out string text)
    {
        var parts = answer.Trim().Split(' ', 2); // делим по первому пробелу
        text = parts.Length > 1 ? parts[1].Trim() : "";
        return int.TryParse(parts[0].TrimEnd('.', ')'), out number);
    }

    // Добавить подробности, которые человек написал о проблеме.
    private void AddDetails(string text)
    {
        details = AddText(details, text);
        description = AddText(description, text);
    }

    // Склеить два куска описания через точку, пропуская пустые.
    private static string AddText(string text, string more)
    {
        if (more == "") return text;
        if (text == "") return more;
        return text + ". " + more;
    }

    private static void Say(string text) => Console.WriteLine("Бот: " + text.Replace("\n", "\n     "));

    // Показать вопрос (если есть) и прочитать ответ. null — пользователь вышел.
    // Фото можно прислать в любой момент: оно запоминается, а вопрос ждёт ответа дальше.
    private string? Ask(string? question = null)
    {
        if (question != null) Say(question);
        while (true)
        {
            Console.Write("> ");
            var answer = Console.ReadLine();
            if (answer == null) return null; // ввод закрыт (Ctrl+Z / Ctrl+D)
            answer = answer.Trim();
            if (answer.ToLower() == "выход" || answer.ToLower() == "exit") return null;

            var path = Screenshot.FindPath(answer);
            if (path == null) return answer; // обычный ответ

            screenshot = path;
            Say($"Фото прикреплено: {Path.GetFileName(path)}");

            if (question == null) Say("Теперь напишите, что случилось.");
            else Say("Продолжим: " + question.Split('\n')[0]);
        }
    }
}
