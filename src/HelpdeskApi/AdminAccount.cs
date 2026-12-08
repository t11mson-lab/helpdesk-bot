// ── ШПАРГАЛКА ─────────────────────────────────────────
// Учётка поддержки из .env. Правила: логин name.lastname, пароль от 8 символов с цифрой.
// Конструктор проверяет правила и бросает исключение → API не запустится с плохой учёткой.
// Regex — шаблон строки: ^[a-zA-Z]+\.[a-zA-Z]+$ = буквы, точка, буквы.
// login и password — private: наружу только метод Check (инкапсуляция).
// ────────────────────────────────────────────────────

using System.Text.RegularExpressions;

namespace HelpdeskApi;

// Учётная запись сотрудника поддержки для входа в админку.
// Логин и пароль задаются в файле .env (ADMIN_LOGIN, ADMIN_PASSWORD).
public class AdminAccount
{
    private readonly string login;
    private readonly string password;

    public AdminAccount(string login, string password)
    {
        // name.lastname: латинские буквы, одна точка посередине.
        if (!Regex.IsMatch(login, "^[a-zA-Z]+\\.[a-zA-Z]+$"))
            throw new ArgumentException("ADMIN_LOGIN должен быть в формате name.lastname (латиница), например ivan.petrov");
        if (password.Length < 8 || !password.Any(char.IsDigit))
            throw new ArgumentException("ADMIN_PASSWORD: не меньше 8 символов и хотя бы одна цифра");

        this.login = login;
        this.password = password;
    }

    public bool Check(string login, string password) => login == this.login && password == this.password;
}
