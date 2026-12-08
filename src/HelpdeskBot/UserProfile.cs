// ── ШПАРГАЛКА ─────────────────────────────────────────
// Кто пишет: имя и место спрашиваем один раз и храним в файле profile.txt.
// Логин и имя компьютера — Environment.UserName / MachineName, пользователя не спрашиваем.
// { get; private set; } — читать могут все, менять только сам класс (через Fill/Load).
// IsFilled => … — вычисляемое свойство, считается при каждом обращении.
// try/catch — если файл не записался (нет прав), программа не падает.
// Вопрос: «Почему без прав администратора?» — папка в профиле пользователя (AppFolder).
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Кто пишет в поддержку. Имя и место (кабинет или участок) спрашиваем один раз и запоминаем в файле
// в папке бота (см. AppFolder): туда можно писать без прав администратора.
public class UserProfile
{
    public string Name { get; private set; } = "";
    public string Location { get; private set; } = "";

    // Учётную запись и имя компьютера берём у системы, пользователя не спрашиваем.
    public string Login { get; } = Environment.UserName;
    public string Computer { get; } = Environment.MachineName;

    public bool IsFilled => Name != "" && Location != "";

    private static readonly string FilePath = Path.Combine(AppFolder.Path, "profile.txt");

    // Прочитать сохранённый профиль. Файла нет — профиль останется пустым.
    public void Load()
    {
        if (!File.Exists(FilePath)) return;
        var lines = File.ReadAllLines(FilePath);
        if (lines.Length >= 2)
        {
            Name = lines[0];
            Location = lines[1];
        }
    }

    // Разобрать ответ вида «Бахыт, каб. 34» и сохранить.
    public void Fill(string answer)
    {
        answer = answer.Trim();

        // Делим по запятой, а если её нет («Бахыт склад 2») — по первому пробелу:
        // первое слово — имя, остальное — место.
        int split = answer.IndexOf(',');
        if (split < 0) split = answer.IndexOf(' ');

        if (split > 0)
        {
            Name = answer.Substring(0, split).Trim();
            Location = answer.Substring(split + 1).Trim();
        }
        else
        {
            Name = answer;
            Location = "не указано";
        }
        if (Name == "") Name = Login;

        try
        {
            Directory.CreateDirectory(AppFolder.Path);
            File.WriteAllLines(FilePath, [Name, Location]);
        }
        catch (Exception)
        {
            // Не получилось сохранить: ничего страшного, просто спросим в следующий раз.
        }
    }
}
