// ── ШПАРГАЛКА ─────────────────────────────────────────
// Путь к папке бота: Windows %APPDATA%\HelpdeskBot, Linux ~/.config/HelpdeskBot.
// static readonly — вычисляется один раз и не меняется.
// Туда пишут profile.txt, unsent.db (заявки без связи), agent.log — без прав администратора.
// TryLock — «замок» из файла: пока одна программа держит файл открытым (FileShare.None),
// вторая открыть его не может. Так бот и агент не досылают одну заявку дважды,
// а второй агент сразу понимает, что первый уже работает.
// ────────────────────────────────────────────────────

namespace HelpdeskBot;

// Папка бота в профиле пользователя:
// Windows — %APPDATA%\HelpdeskBot, Linux — ~/.config/HelpdeskBot.
// Писать туда можно без прав администратора. Её используют и бот, и фоновый агент.
public static class AppFolder
{
    public static readonly string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create),
        "HelpdeskBot");

    // Занять «замок» с этим именем. null — его уже держит другая программа.
    // Замок свободен, когда файл закрыли (Dispose) или программа завершилась.
    public static FileStream? TryLock(string name)
    {
        Directory.CreateDirectory(Path);
        try
        {
            return new FileStream(System.IO.Path.Combine(Path, name), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return null;
        }
    }
}
