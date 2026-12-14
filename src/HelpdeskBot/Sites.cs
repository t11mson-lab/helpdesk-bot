namespace HelpdeskBot;

public static class Sites
{
    public static readonly string[] All =
    [
        "AMG Астана", "Адыр", "Аксуат", "Андасай", "Атбасар", "Базовая 20", "Бауман", "Бахыт",
        "Глубокое", "Денисовка", "Енбекши", "Жалтырь", "Жас-Дан", "Жибек Жолы 14",
        "Защита (Зелёная гречка)", "Защита (Элеватор)", "Кокшетау", "Костанай", "Маралиха", "Мирный",
        "Орджоникидзе", "Павлодар", "Петропавловск", "Предгорное", "Прогресс",
        "Самарское шоссе 15", "Самарское шоссе 17", "Самарское шоссе 22", "Смирново", "ТУЗ", "Тупик",
        "Фаворит (Зыряновск)", "ХанТау", "ХромТау", "Челябинск", "Шарык", "Элеватор (Зыряновск)"
    ];

    public static List<string> Find(string text)
    {
        var query = Normalize(text);
        var found = new List<string>();
        if (query == "") return found;

        foreach (var site in All)
        {
            if (Normalize(site) == query) return new List<string> { site };
            if (Normalize(site).Contains(query)) found.Add(site);
        }
        return found;
    }

    private static string Normalize(string text)
    {
        return text.Trim().ToLower().Replace('ё', 'е');
    }
}
