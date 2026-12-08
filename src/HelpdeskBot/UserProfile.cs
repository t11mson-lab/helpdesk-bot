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
        answer = answer.Trim();

        // Делим по запятой, а если её нет («Бахыт 34») — по последнему пробелу.
        int split = answer.IndexOf(',');
        if (split < 0) split = answer.LastIndexOf(' ');

        if (split > 0)
        {
            Name = answer.Substring(0, split).Trim();
            Cabinet = answer.Substring(split + 1).Trim();
        }
        else
        {
            Name = answer;
            Cabinet = "не указан";
        }
        if (Name == "") Name = Login;

        try
        {
            Directory.CreateDirectory(AppFolder.Path);
            File.WriteAllLines(FilePath, [Name, Cabinet]);
        }
        catch (Exception)
        {
            // Не получилось сохранить: ничего страшного, просто спросим в следующий раз.
        }
    }
}
