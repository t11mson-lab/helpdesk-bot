namespace HelpdeskApi;

public static class WorkTypes
{
    public static readonly Dictionary<int, string> All = Load();

    private static Dictionary<int, string> Load()
    {
        var result = new Dictionary<int, string>();
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "work-types.txt");
        foreach (var line in File.ReadAllLines(path))
        {
            if (line.StartsWith('#') || !line.Contains(';')) continue;
            var parts = line.Split(';', 2);
            result[int.Parse(parts[0])] = parts[1];
        }
        return result;
    }
}
