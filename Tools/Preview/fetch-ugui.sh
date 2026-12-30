#!/usr/bin/env bash
# Скачивает официальный исходник uGUI из открытого репозитория Unity. Нужен только стенду предпросмотра.
set -euo pipefail
cd "$(dirname "$0")/UGUI"
[ -d source/UI ] && { echo "uGUI уже скачан"; exit 0; }
tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
git clone --quiet --depth 1 --branch 6000.3 --filter=blob:none --sparse https://github.com/Unity-Technologies/uGUI "$tmp/r"
cd "$tmp/r" && git sparse-checkout set com.unity.ugui/Runtime/UGUI Runtime/UGUI >/dev/null; cd - >/dev/null
src=$(find "$tmp/r" -type d -path '*Runtime/UGUI' | head -1); mkdir -p source; cp -r "$src"/. source/; find source -name '*.meta' -delete; echo "uGUI скачан"
