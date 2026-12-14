namespace HelpdeskBot;

public class UserProfile
{
    public string Name { get; private set; } = "";
    public string Site { get; private set; } = "";
    public string Location { get; private set; } = "";

    public string Login { get; } = Environment.UserName;
    public string Computer { get; } = Environment.MachineName;

    public bool IsFilled => Name != "" && Site != "";

    public string Where => Location == "" ? Site : Site + ", " + Location;

    private static readonly string FilePath = Path.Combine(AppFolder.Path, "profile.txt");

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
