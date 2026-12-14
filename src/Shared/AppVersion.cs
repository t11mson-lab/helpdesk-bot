namespace HelpdeskBot;

public static class AppVersion
{
    public static readonly string Current = typeof(AppVersion).Assembly.GetName().Version!.ToString();
}
