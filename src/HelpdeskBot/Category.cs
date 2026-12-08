namespace HelpdeskBot;

// Категория обращения: пункт главного меню.
// Объект хранит свои данные и умеет сам проверить, подходит ли к нему текст пользователя.
public class Category
{
    public int Number { get; }          // цифра в меню
    public string Title { get; }        // как видит пользователь: «Принтер / сканер»
    public string ShortTitle { get; }   // для темы заявки: «Принтер»
    public string[] Options { get; }    // уточняющие варианты (второй вопрос)
    private readonly string[] keywords; // слова, по которым категорию можно угадать

    public Category(int number, string title, string shortTitle, string[] options, string[] keywords)
    {
        Number = number;
        Title = title;
        ShortTitle = shortTitle;
        Options = options;
        this.keywords = keywords;
    }

    // Сколько ключевых слов категории встречается в тексте. 0 — текст не про неё.
    public int CountMatches(string text)
    {
        var lower = " " + text.ToLower(); // пробел в начале, чтобы « ключ» нашлось и в начале фразы
        return keywords.Count(word => lower.Contains(word));
    }
}
