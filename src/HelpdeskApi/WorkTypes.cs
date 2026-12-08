// ── ШПАРГАЛКА ─────────────────────────────────────────
// Справочник видов работ поддержки: читается один раз из Data/work-types.txt (строки «ID;Название»).
// Dictionary<int, string> — словарь «ключ → значение»: по номеру быстро находим название.
// static readonly — общий на всё приложение, загружается при первом обращении.
// Используется в админке: подсказки при вводе и проверка, что такой вид работ существует.
// ────────────────────────────────────────────────────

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
            if (line.StartsWith('#') || !line.Contains(';')) continue; // комментарии и пустые строки
            var parts = line.Split(';', 2);                            // «142;МФУ - Настройка работы»
            result[int.Parse(parts[0])] = parts[1];
        }
        return result;
    }
}
