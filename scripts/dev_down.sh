#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
for name in hub fake; do
    file=".local/$name.pid"
    if [[ -f "$file" ]]; then
        pid=$(cat "$file")
        kill "$pid" 2>/dev/null || true
        unlink "$file"
    fi
done
