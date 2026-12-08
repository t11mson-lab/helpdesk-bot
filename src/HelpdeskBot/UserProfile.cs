namespace HelpdeskBot;

// Кто пишет в поддержку. Имя и кабинет спрашиваем один раз и запоминаем в файле
// в папке бота (см. AppFolder): туда можно писать без прав администратора.
public class UserProfile
{
    public string Name { get; private set; } = "";
    public string Cabinet { get; private set; } = "";

    // Учётную запись и имя компьютера берём у системы, пользователя не спрашиваем.
    public string Login { get; } = Environment.UserName;
    public string Computer { get; } = Environment.MachineName;

    public bool IsFilled => Name != "" && Cabinet != "";

    private static readonly string FilePath = Path.Combine(AppFolder.Path, "profile.txt");

    // Прочитать сохранённый профиль. Файла нет — профиль останется пустым.
    public void Load()
    {
        if (!File.Exists(FilePath)) return;
        var lines = File.ReadAllLines(FilePath);
        if (lines.Length >= 2)
        {
            Name = lines[0];
            Cabinet = lines[1];
        }
    }

    // Разобрать ответ вида «Бахыт, 34» и сохранить.
    public void Fill(string answer)
    {
        var parts = answer.Split(',', 2);
        if (parts.Length == 2)
        {
            Name = parts[0].Trim();
            Cabinet = parts[1].Trim();
        }
        else
        {
            // Написали без запятой, например «Бахыт 34»: последнее слово — кабинет.
            var words = answer.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Name = words.Length > 1 ? string.Join(' ', words[..^1]) : answer.Trim();
            Cabinet = words.Length > 1 ? words[^1] : "не указан";
        }
        if (Name == "") Name = Login;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllLines(FilePath, [Name, Cabinet]);
        }
        catch (IOException)
        {
            // Не получилось сохранить: ничего страшного, просто спросим в следующий раз.
        }
        catch (UnauthorizedAccessException) { }
    }
}
