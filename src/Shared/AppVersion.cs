namespace HelpdeskBot;

public static class AppVersion
{
    public static readonly string Current = typeof(AppVersion).Assembly.GetName().Version!.ToString();

    public static readonly bool IsDev = Current == "0.0.0.0";
}
