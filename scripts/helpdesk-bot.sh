#!/usr/bin/env bash
# Запуск бота техподдержки на Linux. Лежит рядом с файлом HelpdeskBot.
# Адрес сервера берётся из api-url.txt в этой же папке.
cd "$(dirname "$0")"
exec ./HelpdeskBot "$@"
