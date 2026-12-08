// ── ШПАРГАЛКА ─────────────────────────────────────────
// Кто пишет: имя и место спрашиваем один раз и храним в файле profile.txt.
// Логин и имя компьютера — Environment.UserName / MachineName, пользователя не спрашиваем.
// { get; private set; } — читать могут все, менять только сам класс (через Fill/Load).
// Where => … — вычисляемое свойство: «объект, место» для темы заявки.
// IsFilled => … — вычисляемое свойство, считается при каждом обращении.
// try/catch — если файл не записался (нет прав), программа не падает.
// Вопрос: «Почему без прав администратора?» — папка в профиле пользователя (AppFolder).
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Кто пишет в поддержку. Имя, объект и место спрашиваем один раз и запоминаем в файле
// в папке бота (см. AppFolder): туда можно писать без прав администратора.
public class UserProfile
{
    public string Name { get; private set; } = "";
    public string Site { get; private set; } = "";      // объект из справочника: «Бахыт»
    public string Location { get; private set; } = "";  // кабинет или место на объекте, может быть пустым

    // Учётную запись и имя компьютера берём у системы, пользователя не спрашиваем.
    public string Login { get; } = Environment.UserName;
    public string Computer { get; } = Environment.MachineName;

    public bool IsFilled => Name != "" && Site != "";

    // Для темы заявки и карточки: «Бахыт, каб. 34» или просто «Бахыт».
    public string Where => Location == "" ? Site : Site + ", " + Location;

    private static readonly string FilePath = Path.Combine(AppFolder.Path, "profile.txt");

    // Прочитать сохранённый профиль (три строки: имя, объект, место). Нет файла — профиль пустой.
    public void Load()
    {
        if (!File.Exists(FilePath)) return;
        var lines = File.ReadAllLines(FilePath);
        if (lines.Length >= 3)
        {
            Name = lines[0];
            Site = lines[1];
            Location = lines[2];
        }
    }

    // Запомнить ответы и сохранить в файл.
    public void Fill(string name, string site, string location)
    {
        Name = name.Trim() != "" ? name.Trim() : Login;
        Site = site;
        Location = location.Trim();

        try
        {
            Directory.CreateDirectory(AppFolder.Path);
            File.WriteAllLines(FilePath, [Name, Site, Location]);
        }
        catch (Exception)
        {
            // Не получилось сохранить: ничего страшного, просто спросим в следующий раз.
        }
    }
}
