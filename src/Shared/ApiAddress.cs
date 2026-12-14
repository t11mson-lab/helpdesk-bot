namespace HelpdeskBot;

public static class ApiAddress
{
    public static string Read()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "api-url.txt");
        var url = File.Exists(file) ? File.ReadAllText(file).Trim() : "http://localhost:5180";
        return url.TrimEnd('/');
    }
}
