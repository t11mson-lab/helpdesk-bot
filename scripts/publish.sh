#!/usr/bin/env bash
# Сборка бота для раздачи сотрудникам (без установки .NET на их компьютерах):
#   dist/windows/HelpdeskBot.exe            — запуск двойным щелчком
#   dist/linux/HelpdeskBot + helpdesk-bot.sh — запуск из терминала
# В обе папки кладётся api-url.txt: впишите туда адрес сервера API.
# Использование: ./scripts/publish.sh http://192.168.1.10:5180
set -e
cd "$(dirname "$0")/.."
DOTNET="${DOTNET:-dotnet}"
API_URL="${1:-http://localhost:5180}"

rm -rf dist
for target in "win-x64 windows" "linux-x64 linux"; do
  set -- $target
  "$DOTNET" publish src/HelpdeskBot -c Release -r "$1" --self-contained \
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o "dist/$2"
  echo "$API_URL" > "dist/$2/api-url.txt"
done
cp scripts/helpdesk-bot.sh dist/linux/
chmod +x dist/linux/HelpdeskBot dist/linux/helpdesk-bot.sh

(cd dist && zip -qr HelpdeskBot-windows.zip windows && tar -czf HelpdeskBot-linux.tar.gz linux)
ls -lh dist
