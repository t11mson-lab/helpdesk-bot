# Софт для разработки Helpdesk Bot

Рабочее место — корпоративный компьютер, Windows 10 x64, без прав администратора.
Всё из списка ставит программист (администратор).

## 1. Обязательно: бот и API (C#)

| Программа | Зачем | Где взять | Права админа |
|---|---|---|---|
| .NET 10 SDK (x64) | сборка и запуск бота и API, команда `dotnet` | https://dotnet.microsoft.com/download/dotnet/10.0 | да |
| Git for Windows | работа с репозиторием; заодно даёт Git Bash для `.sh`-скриптов | https://git-scm.com/download/win | да (или portable-версия) |
| Visual Studio Code | редактор кода | https://code.visualstudio.com | нет (User Installer) |
| Расширение VS Code «C#» (Microsoft) | подсветка, подсказки, отладка C# | в VS Code: Extensions → C# | нет |

Лицензии: VS Code и расширение «C#» бесплатны. Расширение «C# Dev Kit» и Visual Studio
Community в крупных компаниях требуют лицензии — без них можно обойтись.

После установки .NET один раз в папке проекта:

```
dotnet tool restore        # ставит dotnet-ef (миграции базы) из dotnet-tools.json
```

## 2. Для `.sh`-скриптов и проверки Linux-версии

Linux-часть проекта: `scripts/publish.sh` (сборка), `scripts/helpdesk-bot.sh` (запуск бота на Linux).

| Программа | Зачем | Права админа |
|---|---|---|
| Git Bash (идёт с Git for Windows) | запускать и править `.sh` на Windows | нет |
| WSL 2 + Ubuntu | настоящий Linux на Windows: проверить Linux-сборку бота и `helpdesk-bot.sh` | да, включение компонента Windows и перезагрузка |
| `zip` внутри WSL (`sudo apt install zip`) | `publish.sh` упаковывает Windows-сборку в zip | внутри WSL — да |
| ShellCheck (по желанию) | проверка `.sh` на ошибки: https://www.shellcheck.net или расширение VS Code «ShellCheck» | нет |

Без WSL: Linux-сборку можно собрать и на Windows (`dotnet publish -r linux-x64`), но
запустить и проверить её получится только на Linux-машине.

В Git Bash нет команды `zip`, поэтому `publish.sh` целиком там не пройдёт. Варианты:
запускать `publish.sh` в WSL, либо на Windows собрать вручную:

```
dotnet publish src\HelpdeskBot -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist\windows
dotnet publish src\HelpdeskAgent -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist\windows
```

Важно для `.sh`: в Git для Windows поставить `core.autocrlf=input` (или `false`), иначе
скрипты получат окончания строк Windows и на Linux не запустятся:

```
git config --global core.autocrlf input
```

## 3. Docker — запуск API через `docker compose` (по ТЗ)

| Программа | Зачем | Права админа |
|---|---|---|
| Docker Desktop + WSL 2 | проверить `docker compose up` так же, как на сервере | да; нужна виртуализация в BIOS и перезагрузка |

Лицензия Docker Desktop: бесплатно только для компаний меньше 250 сотрудников **и** с выручкой
меньше 10 млн $ в год, иначе нужна платная подписка. Альтернатива без Docker Desktop:
Docker Engine внутри WSL 2 (бесплатно) или проверять compose сразу на Linux-сервере.

Для разработки Docker не обязателен — API запускается и без него:

```
dotnet run --project src\HelpdeskApi
```

## 4. По желанию

| Программа | Зачем |
|---|---|
| DB Browser for SQLite — https://sqlitebrowser.org | открыть `helpdesk.db` и посмотреть заявки таблицей |
| Браузер Chrome или Edge | Swagger `/swagger` — смотреть и менять заявки (Edge уже есть в Windows 10) |

## 5. Доступ в сеть (попросить открыть)

| Адрес | Для чего |
|---|---|
| `api.nuget.org` | пакеты .NET (Swagger, EF Core, SQLite) и `dotnet-ef` — без него проект не соберётся |
| `github.com` | репозиторий |
| `mcr.microsoft.com` | образы .NET для Docker (только если Docker) |
| `marketplace.visualstudio.com` | расширения VS Code |
| `archive.ubuntu.com` | пакеты внутри WSL (только если WSL) |

Если интернет на машине закрыт полностью — программисту нужно заранее скачать установщики,
а NuGet-пакеты можно перенести папкой `%USERPROFILE%\.nuget\packages` с машины, где проект уже собирался.

## 6. Где хранится код

Сейчас — личный приватный репозиторий на GitHub, на время разработки. Если по правилам компании код
должен лежать внутри, репозиторий переносится на корпоративный Git-сервер целиком, с историей:

```
git remote set-url origin <адрес корпоративного репозитория>
git push --all && git push --tags
```

## Минимальный набор одной строкой

**.NET 10 SDK + Git for Windows + VS Code с расширением C#** — этого хватит, чтобы писать и
запускать бота и API. WSL 2 — для проверки Linux и `.sh`, Docker — для проверки `docker compose`.
