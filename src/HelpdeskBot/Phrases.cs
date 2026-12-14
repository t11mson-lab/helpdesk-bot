namespace HelpdeskBot;

public static class Phrases
{
    private static readonly string[] Yes = ["1", "да", "ага", "угу", "верно", "точно", "правильно", "конечно", "ок"];

    private static readonly string[] Thanks =
        ["спасибо", "спс", "благодарю", "большое", "огромное", "вам", "пожалуйста", "ок", "хорошо", "понял", "поняла",
         "понятно", "ясно", "отлично", "супер", "нет", "всё", "все", "заработало", "пока"];

    private static readonly string[] Empty =
        ["привет", "здравствуйте", "здравствуй", "добрый", "доброе", "день", "утро", "вечер", "доброго", "времени", "суток",
         "салам", "алло", "помогите", "помощь", "нужна", "нужен", "есть", "у", "меня", "проблема", "вопрос",
         "не", "работает", "сломалось", "сломался", "сломалась", "ничего", "всё", "все", "пожалуйста"];

    public static bool IsYes(string text)
    {
        var words = Words(text);
        return words.Length > 0 && Yes.Contains(words[0]);
    }

    public static bool IsThanks(string text) => Words(text).Length > 0 && OnlyFrom(Thanks, text);

    public static bool IsEmpty(string text) => OnlyFrom(Empty, text);

    private static bool OnlyFrom(string[] list, string text)
    {
        foreach (var word in Words(text))
        {
            if (!list.Contains(word)) return false;
        }
        return true;
    }

    private static string[] Words(string text)
    {
        return text.ToLower().Split([' ', ',', '.', '!', '?', ')', '-'], StringSplitOptions.RemoveEmptyEntries);
    }
}
