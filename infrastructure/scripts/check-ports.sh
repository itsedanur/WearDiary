#!/usr/bin/env bash
set -euo pipefail

PORTS=(5439 10000 10001 10002 5080 8081)
CONFLICT=0

for port in "${PORTS[@]}"; do
  if lsof -nP -iTCP:"$port" -sTCP:LISTEN >/dev/null 2>&1; then
    echo "[WARN] Port $port is already in use:"
    lsof -nP -iTCP:"$port" -sTCP:LISTEN
    CONFLICT=1
  else
    echo "[OK] Port $port is available."
  fi
done

exit $CONFLICT
