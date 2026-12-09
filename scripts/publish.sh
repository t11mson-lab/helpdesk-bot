#!/usr/bin/env bash
# Сборка бота для раздачи сотрудникам (без установки .NET на их компьютерах):
#   dist/windows/HelpdeskBot.exe + HelpdeskAgent.exe          — запуск двойным щелчком
#   dist/linux/HelpdeskBot + HelpdeskAgent + helpdesk-bot.sh  — запуск из терминала
#   updates/ — те же программы для автообновления: API раздаёт эту папку фоновым агентам.
# В обе папки dist кладётся api-url.txt: впишите туда адрес сервера API.
# Версия = дата и время сборки (2026.12.9.1530). Список файлов обновления подписывается
# закрытым ключом ~/.helpdesk/update-key.pem (не в git!); агент проверяет подпись открытым ключом.
# Использование: ./scripts/publish.sh http://192.168.1.10:5180
set -e
cd "$(dirname "$0")/.."
DOTNET="${DOTNET:-dotnet}"
API_URL="${1:-http://localhost:5180}"
KEY="${UPDATE_KEY:-$HOME/.helpdesk/update-key.pem}"
VERSION="$(date +%Y.%-m.%-d.%-H%M)"

if [ ! -f "$KEY" ]; then
  echo "Нет ключа подписи обновлений: $KEY" >&2
  echo "Создать один раз: mkdir -p ~/.helpdesk && openssl ecparam -name prime256v1 -genkey -noout -out $KEY" >&2
  echo "и вписать открытый ключ (openssl ec -in $KEY -pubout) в src/HelpdeskAgent/UpdateKey.cs" >&2
  exit 1
fi

# Собрать бота и агента под одну систему. Параметры: платформа .NET, папка в dist.
publish() {
  for project in HelpdeskBot HelpdeskAgent; do
    "$DOTNET" publish "src/$project" -c Release -r "$1" --self-contained -p:Version="$VERSION" \
      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o "dist/$2"
  done
}

rm -rf dist
publish win-x64 windows
publish linux-x64 linux
cp scripts/helpdesk-bot.sh dist/linux/
chmod +x dist/linux/HelpdeskBot dist/linux/HelpdeskAgent dist/linux/helpdesk-bot.sh

# Обновление: программы + manifest.txt (версия и SHA-256 каждого файла) + подпись manifest.txt.sig.
# Собираем во временной папке и подменяем целиком, version.txt — последним:
# агенты не увидят новую версию, пока все файлы не на месте.
mkdir -p updates
for os in windows linux; do
  rm -rf "updates/$os.tmp"
  cp -r "dist/$os" "updates/$os.tmp"
  hashes="$(cd "updates/$os.tmp" && sha256sum -- *)"
  printf '%s\n%s\n' "$VERSION" "$hashes" > "updates/$os.tmp/manifest.txt"
  openssl dgst -sha256 -sign "$KEY" -out "updates/$os.tmp/manifest.txt.sig" "updates/$os.tmp/manifest.txt"
  rm -rf "updates/$os"
  mv "updates/$os.tmp" "updates/$os"
done
echo "$VERSION" > updates/version.txt

# Адрес сервера — только в раздаваемые архивы (при обновлении он у сотрудника не меняется).
for os in windows linux; do echo "$API_URL" > "dist/$os/api-url.txt"; done
(cd dist && zip -qr HelpdeskBot-windows.zip windows && tar -czf HelpdeskBot-linux.tar.gz linux)

echo "Версия $VERSION"
ls -lh dist updates/windows updates/linux
