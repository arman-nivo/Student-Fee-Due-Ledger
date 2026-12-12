#!/usr/bin/env bash
# Starts the whole stack locally: PostgreSQL, Redis, the API and the frontend.
#
#   bash scripts/run-local.sh          # start everything
#   bash scripts/run-local.sh stop     # stop the API and the frontend
#   bash scripts/run-local.sh status   # show what is running
#
# Logs are written to run/api.log and run/frontend.log.
set -u

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
RUN_DIR="$ROOT/run"
API_URL="${API_URL:-http://localhost:8080}"
UI_URL="${UI_URL:-http://localhost:5173}"
DB_NAME="${DB_NAME:-student_fee_ledger}"
DB_USER="${DB_USER:-postgres}"
DB_PASSWORD="${DB_PASSWORD:-postgres}"

mkdir -p "$RUN_DIR"

have() { command -v "$1" > /dev/null 2>&1; }

start_database() {
  if have pg_isready && pg_isready -q; then
    echo "postgres  : already running"
  elif have service; then
    service postgresql start > /dev/null 2>&1 || true
    sleep 3
    echo "postgres  : started"
  elif have brew; then
    brew services start postgresql > /dev/null 2>&1 || true
    sleep 3
    echo "postgres  : started"
  else
    echo "postgres  : NOT AVAILABLE - install PostgreSQL or use docker compose"
  fi

  # The API connects with a password, so make sure the local superuser has one.
  if have su; then
    su postgres -c "psql -q -c \"ALTER USER $DB_USER PASSWORD '$DB_PASSWORD';\"" > /dev/null 2>&1 || true
    su postgres -c "psql -tAc \"SELECT 1 FROM pg_database WHERE datname='$DB_NAME'\"" 2>/dev/null | grep -q 1 \
      || su postgres -c "createdb $DB_NAME" > /dev/null 2>&1 || true
  fi
}

start_redis() {
  if have redis-cli && redis-cli ping > /dev/null 2>&1; then
    echo "redis     : already running"
  elif have redis-server; then
    redis-server --daemonize yes --save '' --appendonly no > /dev/null 2>&1 || true
    sleep 1
    echo "redis     : started"
  elif have brew; then
    brew services start redis > /dev/null 2>&1 || true
    sleep 2
    echo "redis     : started"
  else
    echo "redis     : NOT AVAILABLE - install Redis or use docker compose"
  fi
}

start_api() {
  if [ -f "$RUN_DIR/api.pid" ] && kill -0 "$(cat "$RUN_DIR/api.pid")" 2> /dev/null; then
    echo "api       : already running"
    return
  fi

  export POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=$DB_NAME;Username=$DB_USER;Password=$DB_PASSWORD"
  export REDIS_CONNECTION="${REDIS_CONNECTION:-localhost:6379}"
  export ASPNETCORE_URLS="http://0.0.0.0:8080"
  export SEED_DEMO_DATA="${SEED_DEMO_DATA:-true}"

  echo "api       : building and starting on $API_URL"
  (
    cd "$ROOT/backend"
    dotnet run --project src/StudentFeeLedger.Api --no-launch-profile > "$RUN_DIR/api.log" 2>&1 &
    echo $! > "$RUN_DIR/api.pid"
  )
}

start_frontend() {
  if [ -f "$RUN_DIR/frontend.pid" ] && kill -0 "$(cat "$RUN_DIR/frontend.pid")" 2> /dev/null; then
    echo "frontend  : already running"
    return
  fi

  echo "frontend  : installing dependencies and starting on $UI_URL"
  (
    cd "$ROOT/frontend"
    [ -d node_modules ] || npm install --no-audit --no-fund > "$RUN_DIR/npm.log" 2>&1
    npm run dev > "$RUN_DIR/frontend.log" 2>&1 &
    echo $! > "$RUN_DIR/frontend.pid"
  )
}

stop_all() {
  for name in api frontend; do
    pid_file="$RUN_DIR/$name.pid"
    if [ -f "$pid_file" ]; then
      pid="$(cat "$pid_file")"
      if kill -0 "$pid" 2> /dev/null; then
        pkill -P "$pid" 2> /dev/null || true
        kill "$pid" 2> /dev/null || true
        echo "$name  : stopped"
      fi
      rm -f "$pid_file"
    fi
  done
}

status() {
  curl -s --max-time 3 "$API_URL/health" && echo || echo "api       : not running"
  curl -s -o /dev/null -w 'frontend  : HTTP %{http_code}\n' --max-time 3 "$UI_URL/" || echo "frontend  : not running"
}

case "${1:-start}" in
  start)
    start_database
    start_redis
    start_api
    start_frontend
    echo ""
    echo "API       : $API_URL   (swagger: $API_URL/swagger)"
    echo "UI        : $UI_URL"
    echo "logs      : run/api.log, run/frontend.log"
    echo ""
    echo "The API applies its migrations and inserts demo data on the first start."
    ;;
  stop)
    stop_all
    ;;
  status)
    status
    ;;
  *)
    echo "usage: bash scripts/run-local.sh [start|stop|status]"
    exit 1
    ;;
esac
