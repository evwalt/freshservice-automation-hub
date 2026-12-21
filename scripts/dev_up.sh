#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
root="$PWD"
dotnet_bin="${DOTNET:-$(command -v dotnet || echo "$HOME/.dotnet/dotnet")}"
mkdir -p .local
if [[ -f .local/fake.pid || -f .local/hub.pid ]]; then
    echo "Use scripts/dev_down.sh before restarting." >&2
    exit 1
fi
trap 'scripts/dev_down.sh' ERR
if [[ "${SKIP_BUILD:-0}" != 1 ]]; then "$dotnet_bin" build -c Release; fi
export DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false
export DOTNET_USE_POLLING_FILE_WATCHER=1
nohup "$dotnet_bin" "$root/src/Fake/bin/Release/net10.0/Fake.dll" --urls http://127.0.0.1:5081 > .local/fake.log 2>&1 &
echo $! > .local/fake.pid
for i in {1..30}; do if curl -fsS http://127.0.0.1:5081/health >/dev/null 2>&1; then break; fi; sleep 1; done
curl -fsS http://127.0.0.1:5081/health >/dev/null
cd src/Hub
Freshservice__ApiKey=demo Webhook__Secret=local-demo Operator__Username=demo Operator__Password=local-demo ConnectionStrings__Sqlite="Data Source=$root/.local/hub.db" nohup "$dotnet_bin" "$root/src/Hub/bin/Release/net10.0/Hub.dll" --urls http://127.0.0.1:5080 > "$root/.local/hub.log" 2>&1 &
echo $! > "$root/.local/hub.pid"
cd "$root"
for i in {1..30}; do if curl -fsS http://127.0.0.1:5080/health >/dev/null 2>&1; then break; fi; sleep 1; done
curl -fsS http://127.0.0.1:5080/health >/dev/null
echo "Hub: http://127.0.0.1:5080"
