// ────────────────────────────────────────────────────
// Класс = шаблон пункта меню; «1С», «Принтер» — объекты этого класса.
// Свойства { get; } — читать можно, менять после создания нельзя.
// private readonly keywords — инкапсуляция: снаружи видно только результат CountMatches.
// Конструктор — заполняет объект при new. this.keywords — поле объекта (параметр называется так же).
// Вопрос: «Где тут ООП?» — данные + поведение в одном объекте, лишнее скрыто (private).
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Категория обращения: пункт главного меню.
// Объект хранит свои данные и умеет сам проверить, подходит ли к нему текст пользователя.
public class Category
{
    public int Number { get; }          // цифра в меню
    public string Title { get; }        // как видит пользователь: «Принтер / сканер»
    public string ShortTitle { get; }   // для темы заявки: «Принтер»
    public Option[] Options { get; }    // уточняющие варианты (второй вопрос), последний — «Другое»
    private readonly string[] keywords; // слова, по которым категорию можно угадать

    public Category(int number, string title, string shortTitle, Option[] options, string[] keywords)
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
        int count = 0;
        foreach (var word in keywords)
        {
            if (lower.Contains(word)) count++;
        }
        return count;
    }
}
