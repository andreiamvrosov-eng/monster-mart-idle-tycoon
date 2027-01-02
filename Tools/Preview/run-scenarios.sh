#!/usr/bin/env bash
# Все сценарии стенда, по три сразу. Использование: Tools/Preview/run-scenarios.sh [папка для снимков] [имена сценариев…]
# Печатает по строке на сценарий; код выхода 1, если хоть в одном нашлись ошибки.
here="$(cd "$(dirname "$0")" && pwd)"
out="${1:-$(mktemp -d)}"; shift
mkdir -p "$out"; out="$(cd "$out" && pwd)"
cd "$here/Desktop" || exit 1
log=$(dotnet build --nologo -v q 2>&1) || { echo "Стенд не собрался:"; echo "$log" | grep error | sort -u | head -20; exit 1; }

run() { # имя снимков, сценарий, ключи стенда
  local name=$1 script=$2; shift 2
  timeout 280 dotnet run --no-build -- --out "$out/$name" --script "../Scenarios/$script.txt" --size 1080x2340 --shrink 3 "$@" > "$out/$name.log" 2>&1
  local code=$? errors
  errors=$(grep -cE "ОШИБКА СЦЕНАРИЯ|^error|Exception" "$out/$name.log")
  grep -q "ошибок в журнале: 0" "$out/$name.log" || errors=$((errors + 1))
  printf '%-16s %s\n' "$name" "$([ $code = 0 ] && [ "$errors" = 0 ] && echo 'без ошибок' || echo "ОШИБКИ ($errors), смотрите $out/$name.log")"
}
# Сохранение проверяют друг за другом на одной папке: запись, повторный запуск, испорченный файл, сброс.
saves() {
  rm -rf "$out/data"; run save save --data "$out/data"; run save2 save2 --data "$out/data"
  file=$(find "$out/data" -name save.json | head -1); [ -n "$file" ] && head -c 200 "$file" > "$file.tmp" && mv "$file.tmp" "$file"
  run broken broken --data "$out/data"; run reset reset --data "$out/data"
}
job() {
  case $1 in
    saves) saves ;;
    lowfps) run lowfps lowfps --fps 4 ;;
    layout) run layout layout; run layout_small layout --size 720x1280 --lang cs; run layout_tablet layout --size 1600x2176 --lang en ;;
    photo) run photo photo; run photo_giant photo_giant --lang ru ;;
    *) run "$1" "$1" ;;
  esac
}
export -f run saves job; export out
names=("$@"); [ ${#names[@]} = 0 ] && names=(session growth saves panels street photo layout tutorial quality cloud lowfps privacy skip)
printf '%s\n' "${names[@]}" | xargs -P 3 -I{} bash -c 'job {}' | tee "$out/total.txt"
! grep -q ОШИБКИ "$out/total.txt"
