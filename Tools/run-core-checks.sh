#!/usr/bin/env bash
# Тесты ядра и симуляция экономики параллельно. Использование: Tools/run-core-checks.sh [минут игры] [число партий]
cd "$(dirname "$0")" || exit 1
( cd CoreTests && dotnet test --nologo --logger "console;verbosity=minimal" 2>&1 | grep -E "Failed |Passed!|Failed!|error|Expected|But was|warning CS" | sort -u | head -40 ) &
(
  cd EconomySim || exit 1
  if log=$(dotnet build -c Release --nologo -v q 2>&1); then
    dotnet bin/Release/net8.0/EconomySim.dll "${1:-60}" "${2:-6}"
  else
    echo "Симулятор не собрался:"; echo "$log" | grep -E "error" | sort -u | head -20
  fi
)
wait
