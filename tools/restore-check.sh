#!/usr/bin/env bash
# Proves a backup is one: restores a dump made by tools/backup.sh into a NEW scratch database on the same server,
# counts every table's rows there and in the store, says where they differ, and drops the scratch database.
#
#   tools/restore-check.sh <folder>            the newest dump in the folder
#   tools/restore-check.sh <file.dump>         that dump
#
# The store is only read (a read-only session). The scratch database is named linkedart_restore_check_<stamp>; it is
# the only thing made and the only thing dropped, and it is dropped however the script ends. authority_records comes
# back empty by design (tools/backup.sh leaves its rows out), so it is not compared.
# The connection string comes from the environment only (LINKEDART_PG, as tools/backup.sh reads it); nothing is printed.
set -euo pipefail

what="${1:-${LINKEDART_BACKUP_DIR:-}}"
[ -n "$what" ] || { echo "tools/restore-check.sh: name the folder or the dump" >&2; exit 2; }
if [ -d "$what" ]; then dump=$(ls -1 "$what"/linkedart-[0-9]*-[0-9]*.dump 2>/dev/null | sort | tail -1); else dump="$what"; fi
[ -f "$dump" ] || { echo "tools/restore-check.sh: no dump found at $what" >&2; exit 2; }

var="${LINKEDART_PG_VAR:-LINKEDART_PG}"
conn="${!var:-}"
[ -n "$conn" ] || conn=$(powershell -NoProfile -Command "[Environment]::GetEnvironmentVariable('$var','User')" 2>/dev/null | tr -d '\r')
[ -n "$conn" ] || { echo "tools/restore-check.sh: $var is not set in this shell or at user level" >&2; exit 2; }
IFS=';' read -ra pairs <<< "$conn"
for pair in "${pairs[@]}"; do
  key="${pair%%=*}"; value="${pair#*=}"; key=$(echo "$key" | tr '[:upper:]' '[:lower:]' | tr -d ' ')
  case "$key" in
    host|server) export PGHOST="$value" ;;
    port) export PGPORT="$value" ;;
    database|dbname) live="$value" ;;
    username|userid|user|uid) export PGUSER="$value" ;;
    password|pwd) export PGPASSWORD="$value" ;;
  esac
done
[ -n "${live:-}" ] || { echo "tools/restore-check.sh: the connection string names no database" >&2; exit 2; }

bin="/c/Program Files/PostgreSQL/15/bin"
psql="$bin/psql.exe"; [ -x "$psql" ] || psql="psql"
pg_restore="$bin/pg_restore.exe"; [ -x "$pg_restore" ] || pg_restore="pg_restore"

scratch="linkedart_restore_check_$(date +%Y%m%d_%H%M%S)"
start=$(date +%s)
made=0
drop() { [ "$made" = 1 ] && "$psql" -q -d postgres -c "drop database if exists \"$scratch\"" >/dev/null 2>&1 || true; }
trap drop EXIT

"$psql" -q -d postgres -v ON_ERROR_STOP=1 -c "create database \"$scratch\"" >/dev/null
made=1
errors=$("$pg_restore" --no-owner -d "$scratch" "$dump" 2>&1 | grep -ci "error" || true)

count() { # database, table, read-only?
  PGOPTIONS="${3:-}" "$psql" -At -d "$1" -c "select count(*) from \"$2\"" 2>/dev/null | tr -d '\r' || echo "?"
}
tables=$("$psql" -At -d "$scratch" -c "select table_name from information_schema.tables where table_schema = 'public' and table_type = 'BASE TABLE' order by 1" | tr -d '\r')
n=0; same=0; rows=0; differ=""
for t in $tables; do
  [ "$t" = "authority_records" ] && continue
  n=$((n + 1))
  a=$(count "$scratch" "$t"); b=$(count "$live" "$t" "-c default_transaction_read_only=on")
  if [ "$a" = "$b" ] && [ "$a" != "?" ]; then same=$((same + 1)); rows=$((rows + a)); else differ+=" $t(restored $a, store $b)"; fi
done
missing=$(PGOPTIONS="-c default_transaction_read_only=on" "$psql" -At -d "$live" -c "select count(*) from information_schema.tables where table_schema = 'public' and table_type = 'BASE TABLE'" | tr -d '\r')
echo "restore check: $(basename "$dump") restored into a scratch database in $(( $(date +%s) - start )) s with $errors error line(s); $((n + 1)) tables restored of $missing in the store; $same of $n compared tables have the store's row count ($rows rows)${differ:+; DIFFER:$differ}; scratch database dropped"
[ -z "$differ" ] && [ "$errors" = 0 ]
