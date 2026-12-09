// ── ШПАРГАЛКА ─────────────────────────────────────────
// Путь к папке бота: Windows %APPDATA%\HelpdeskBot, Linux ~/.config/HelpdeskBot.
// static readonly — вычисляется один раз и не меняется.
// Туда пишут profile.txt, unsent.db (заявки без связи), agent.log — без прав администратора.
// TryLock — «замок» из файла: пока одна программа держит файл открытым (FileShare.None),
// вторая открыть его не может. Так бот и агент не досылают одну заявку дважды,
// а второй агент сразу понимает, что первый уже работает.
// Share — общая отметка: каждое окно бота держит bot.lock, агент видит «бот открыт» и не обновляет его.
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

    // Занять «замок» с этим именем целиком. null — его уже держит другая программа.
    // Замок свободен, когда файл закрыли (Dispose) или программа завершилась.
    public static FileStream? TryLock(string name) => Open(name, FileShare.None);

    // Отметиться «я работаю», не мешая другим копиям (несколько окон бота).
    // Пока отметка есть, TryLock с тем же именем не получится.
    public static FileStream? Share(string name) => Open(name, FileShare.ReadWrite);

    private static FileStream? Open(string name, FileShare share)
    {
        Directory.CreateDirectory(Path);
        try
        {
            return new FileStream(System.IO.Path.Combine(Path, name), FileMode.OpenOrCreate, FileAccess.ReadWrite, share);
        }
        catch (IOException)
        {
            return null;
        }
    }
}
