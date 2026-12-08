// ── ШПАРГАЛКА ─────────────────────────────────────────
// Учётка поддержки из .env. Правила: логин name.lastname, пароль от 8 символов с цифрой.
// Конструктор проверяет правила и бросает исключение → API не запустится с плохой учёткой.
// Regex — шаблон строки: ^[a-zA-Z]+\.[a-zA-Z]+$ = буквы, точка, буквы.
// password — private: наружу только метод Check (инкапсуляция).
// ────────────────────────────────────────────────────

using System.Text.RegularExpressions;

namespace HelpdeskApi;

// Учётная запись сотрудника поддержки для входа в админку.
// Логин и пароль задаются в файле .env (ADMIN_LOGIN, ADMIN_PASSWORD).
public class AdminAccount
{
    public string Login { get; }
    private readonly string password;

    public AdminAccount(string login, string password)
    {
        if (!IsValidLogin(login))
            throw new ArgumentException("ADMIN_LOGIN должен быть в формате name.lastname (латиница), например ivan.petrov");
        if (!IsValidPassword(password))
            throw new ArgumentException("ADMIN_PASSWORD: не меньше 8 символов и хотя бы одна цифра");

        Login = login;
        this.password = password;
    }

    // name.lastname: латинские буквы, одна точка посередине.
    public static bool IsValidLogin(string login) => Regex.IsMatch(login, "^[a-zA-Z]+\\.[a-zA-Z]+$");

    // Не меньше 8 символов и хотя бы одна цифра.
    public static bool IsValidPassword(string password) => password.Length >= 8 && password.Any(char.IsDigit);

    public bool Check(string login, string password) => login == Login && password == this.password;
}
