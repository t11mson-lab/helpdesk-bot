#!/usr/bin/env bash
# Сборка бота для раздачи сотрудникам (без установки .NET на их компьютерах):
#   dist/windows/HelpdeskBot.exe + HelpdeskAgent.exe          — запуск двойным щелчком
#   dist/linux/HelpdeskBot + HelpdeskAgent + helpdesk-bot.sh  — запуск из терминала
# HelpdeskAgent — фоновый агент: досылает заявки, сохранённые без связи, даже когда бот закрыт.
# В обе папки кладётся api-url.txt: впишите туда адрес сервера API.
# Версия = дата и время сборки (2026.12.9.1530). Раздали новую версию — впишите её в .env сервера
# (BOT_VERSION), тогда заявки от старых ботов админка пометит «старый бот».
# Использование: ./scripts/publish.sh http://192.168.1.10:5180
set -e
cd "$(dirname "$0")/.."
DOTNET="${DOTNET:-dotnet}"
API_URL="${1:-http://localhost:5180}"
VERSION="$(date +%Y.%-m.%-d.%-H%M)"

# Собрать бота и агента под одну систему. Параметры: платформа .NET, папка в dist.
publish() {
  for project in HelpdeskBot HelpdeskAgent; do
    "$DOTNET" publish "src/$project" -c Release -r "$1" --self-contained -p:Version="$VERSION" \
      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o "dist/$2"
  done
  echo "$API_URL" > "dist/$2/api-url.txt"
}

rm -rf dist
publish win-x64 windows
publish linux-x64 linux
cp scripts/helpdesk-bot.sh dist/linux/
chmod +x dist/linux/HelpdeskBot dist/linux/HelpdeskAgent dist/linux/helpdesk-bot.sh

(cd dist && zip -qr HelpdeskBot-windows.zip windows && tar -czf HelpdeskBot-linux.tar.gz linux)
ls -lh dist
echo "Версия $VERSION — после раздачи впишите в .env сервера: BOT_VERSION=$VERSION"
