namespace HelpdeskBot;

public class Category
{
    public int Number { get; }
    public string Title { get; }
    public string ShortTitle { get; }
    public Option[] Options { get; }
    private readonly string[] keywords;

    public Category(int number, string title, string shortTitle, Option[] options, string[] keywords)
    {
        Number = number;
        Title = title;
        ShortTitle = shortTitle;
        Options = options;
        this.keywords = keywords;
    }

    public int CountMatches(string text)
    {
        var lower = " " + text.ToLower(); // пробел в начале, чтобы « ключ» нашлось и в начале фразы
        int count = 0;
        foreach (var word in keywords)
        {
            if (lower.Contains(word)) count++;
        }
        return count;
    }
}
