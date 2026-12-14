namespace HelpdeskBot;

public class Bot
{
    private readonly UserProfile profile;
    private readonly TicketSender sender;
    private readonly MyTickets myTickets;

    private Category category = Catalog.Other;
    private Option problem = Catalog.Other.Options[0];
    private string description = "";
    private string details = "";
    private string? attachment;
    private bool cancelled;

    public Bot(UserProfile profile, TicketSender sender, MyTickets myTickets)
    {
        this.profile = profile;
        this.sender = sender;
        this.myTickets = myTickets;
    }

    public async Task Run()
    {
        Say("Здравствуйте! Это техподдержка. Напишите, что случилось.");
        Say("Можно прикрепить любой файл: перетащите его в это окно и нажмите Enter.");
        Say("Команды: «мои заявки», «мои данные» (сменить кабинет или объект), «отмена», «выход».");

        await sender.ResendUnsent();

        while (true)
        {
            cancelled = false;
            var first = Ask();
            if (first == "") continue;
            if (first != null && Phrases.IsThanks(first))
            {
                Say("Пожалуйста! Если что-то случится — пишите.");
                continue;
            }

            var ticket = first == null ? null : BuildTicket(first);
            if (ticket == null)
            {
                if (!cancelled) break;
                attachment = null;
                Say("Хорошо, ничего не отправляю. Если что-то случится — пишите.");
                continue;
            }

            var result = await sender.Send(ticket, attachment);
            attachment = null;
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
            BotVersion: AppVersion.Current);
    }

    private bool AskCategory(string first)
    {
        if (ChooseFromMenu(first)) return true;

        var guess = Catalog.Guess(first);
        if (guess != null)
        {
            var answer = Ask($"Похоже, это «{guess.Title}». Верно?\n  1 - да\n  2 - нет");
            if (answer == null) return false;
            if (Phrases.IsYes(answer))
            {
                category = guess;
                description = first;
                return true;
            }
        }

        if (!Phrases.IsEmpty(first)) AddDetails(first);

        while (true)
        {
            var reply = Ask(Catalog.Menu() + "\nМожно сразу с описанием, например: 2 не печатает");
            if (reply == null) return false;
            if (ChooseFromMenu(reply)) return true;

            if (reply != "" && char.IsDigit(reply[0]))
            {
                Say("Такого пункта нет. Выберите цифру из списка.");
                continue;
            }

            category = Catalog.Guess(reply) ?? Catalog.Other;
            AddDetails(reply);
            return true;
        }
    }

    private bool AskProblem()
    {
        problem = category.Options[category.Options.Length - 1];
        if (category.Options.Length == 1) return true;

        while (true)
        {
            var answer = Ask(OptionsText());
            if (answer == null) return false;

            if (!ReadNumber(answer, out int number, out string text))
            {
                AddDetails(answer);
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

    private bool AskProfile()
    {
        if (profile.IsFilled) return true;

        var name = Ask("Ещё пара вопросов, они только в первый раз. Как вас зовут?");
        if (name == null) return false;

        var site = AskSite();
        if (site == null) return false;

        var place = AskPlace();
        if (place == null) return false;

        profile.Fill(name, site, place);
        return true;
    }

    private string? AskPlace()
    {
        return Ask("Кабинет или место на объекте (например: каб. 34, склад). Не нужно — нажмите Enter:");
    }

    private bool EditProfile()
    {
        if (!profile.IsFilled)
        {
            Say("Имя и объект я спрошу при первой заявке.");
            return true;
        }

        string? name = profile.Name;
        string? site = profile.Site;
        string? place = profile.Location;

        var answer = Ask($"Сейчас: {profile.Name}, {profile.Where}. Что изменить?\n  1 - кабинет\n  2 - объект и кабинет\n  3 - имя\n  0 - ничего");
        if (answer == "1") place = AskPlace();
        if (answer == "2") site = AskSite();
        if (answer == "2" && site != null) place = AskPlace();
        if (answer == "3") name = Ask("Как вас зовут?");

        if (answer == null || name == null || site == null || place == null)
        {
            if (!cancelled) return false;
            cancelled = false;
            Say("Данные не изменены.");
            return true;
        }

        if (answer != "1" && answer != "2" && answer != "3")
        {
            Say("Данные не изменены.");
            return true;
        }

        profile.Fill(name == "" ? profile.Name : name, site, place);
        Say($"Сохранил: {profile.Name}, {profile.Where}.");
        return true;
    }

    private string? AskSite()
    {
        var answer = Ask("На каком объекте вы работаете? Напишите название или его часть, например: Самарское");
        var shown = new List<string>();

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

    private string MakeSubject()
    {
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

    private bool ChooseFromMenu(string answer)
    {
        if (!ReadNumber(answer, out int number, out string text)) return false;
        var chosen = Catalog.FindByNumber(number);
        if (chosen == null) return false;

        category = chosen;
        AddDetails(text);
        return true;
    }

    private static bool ReadNumber(string answer, out int number, out string text)
    {
        var parts = answer.Trim().Split(' ', 2);
        text = parts.Length > 1 ? parts[1].Trim() : "";
        return int.TryParse(parts[0].TrimEnd('.', ')'), out number);
    }

    private void AddDetails(string text)
    {
        details = AddText(details, text);
        description = AddText(description, text);
    }

    private static string AddText(string text, string more)
    {
        if (more == "") return text;
        if (text == "") return more;
        return text + ". " + more;
    }

    private static void Say(string text) => Console.WriteLine("Бот: " + text.Replace("\n", "\n     "));

    private string? Ask(string? question = null)
    {
        if (question != null) Say(question);
        while (true)
        {
            Console.Write("> ");
            var answer = Console.ReadLine();
            if (answer == null) return null;
            answer = answer.Trim();
            var command = answer.ToLower();
            if (command == "выход" || command == "exit") return null;
            if (command == "отмена" || command == "назад")
            {
                cancelled = true;
                return null;
            }

            var path = Attachment.FindPath(answer);
            if (command == "мои заявки") myTickets.Show();
            else if (command == "мои данные")
            {
                if (!EditProfile()) return null;
            }
            else if (path != null) Attach(path);
            else return answer;

            if (question != null) Say("Продолжим. " + question);
            else if (attachment != null) Say("Теперь напишите, что случилось.");
        }
    }

    private void Attach(string path)
    {
        var error = Attachment.Problem(path);
        if (error != "")
        {
            Say(error);
            return;
        }
        if (attachment != null) Say("К заявке идёт один файл, прежний заменён. Несколько файлов сожмите в архив.");
        attachment = path;
        Say($"Файл прикреплён: {Path.GetFileName(path)}");
    }
}
