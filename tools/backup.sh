#!/usr/bin/env bash
# A dump of the alignment store without the authority files' rows, for keeping off the machine.
#
#   tools/backup.sh <folder>           make a dump in the folder, prune old ones, print a line
#   tools/backup.sh <folder> --list    show the dumps kept there
#   LINKEDART_BACKUP_DIR=<folder> tools/backup.sh      the folder from the environment
#
# What is in it: every table's rows but authority_records' (32 of 36 GB on 2026-12-14, and reloadable from the
# authorities' bulk files; its table is made empty on a restore). NOT in it: records pulled live from an authority
# (the "pulled" facts inside authority_records), which can be pulled again.
# Measured 2026-12-14: 338 MB, two and a half minutes.
#
# Kept: the newest KEEP_DAILY dumps (7), and of the older ones the newest of each of the last KEEP_WEEKLY weeks (4).
# Only files this script named (linkedart-YYYYMMDD-HHMM.dump) are ever removed.
#
# To restore into a new, empty database (never over the live one):
#   createdb linkedart_restored
#   pg_restore --no-owner -d linkedart_restored <folder>/linkedart-YYYYMMDD-HHMM.dump
# then load the authority files again (Align load-authority ...).
#
# The connection string comes from the environment only (LINKEDART_PG, as tools/pg.sh reads it); nothing is printed.
set -euo pipefail

dir="${1:-${LINKEDART_BACKUP_DIR:-}}"
[ -n "$dir" ] || { echo "tools/backup.sh: name the folder, or set LINKEDART_BACKUP_DIR" >&2; exit 2; }
[ -d "$dir" ] || { echo "tools/backup.sh: $dir is not a folder" >&2; exit 2; }
keep_daily="${KEEP_DAILY:-7}"; keep_weekly="${KEEP_WEEKLY:-4}"

if [ "${2:-}" = "--list" ]; then ls -lh "$dir"/linkedart-*.dump 2>/dev/null || echo "no dumps in $dir"; exit 0; fi

var="${LINKEDART_PG_VAR:-LINKEDART_PG}"
conn="${!var:-}"
[ -n "$conn" ] || conn=$(powershell -NoProfile -Command "[Environment]::GetEnvironmentVariable('$var','User')" 2>/dev/null | tr -d '\r')
[ -n "$conn" ] || { echo "tools/backup.sh: $var is not set in this shell or at user level" >&2; exit 2; }
IFS=';' read -ra pairs <<< "$conn"
for pair in "${pairs[@]}"; do
  key="${pair%%=*}"; value="${pair#*=}"; key=$(echo "$key" | tr '[:upper:]' '[:lower:]' | tr -d ' ')
  case "$key" in
    host|server) export PGHOST="$value" ;;
    port) export PGPORT="$value" ;;
    database|dbname) export PGDATABASE="$value" ;;
    username|userid|user|uid) export PGUSER="$value" ;;
    password|pwd) export PGPASSWORD="$value" ;;
  esac
done

bin="/c/Program Files/PostgreSQL/15/bin"
pg_dump="$bin/pg_dump.exe"; [ -x "$pg_dump" ] || pg_dump="pg_dump"
pg_restore="$bin/pg_restore.exe"; [ -x "$pg_restore" ] || pg_restore="pg_restore"

stamp="$(date +%Y%m%d-%H%M)"
target="$dir/linkedart-$stamp.dump"
start=$(date +%s)
# written beside it and renamed when whole, so a dump cut short is never mistaken for one
"$pg_dump" -Fc -Z 6 --no-owner --exclude-table-data=authority_records -f "$target.tmp"
# its table of contents reads back, or it is not kept
tables=$("$pg_restore" --list "$target.tmp" | grep -c "TABLE DATA" || true)
[ "$tables" -gt 0 ] || { rm -f "$target.tmp"; echo "tools/backup.sh: the dump did not read back; nothing kept" >&2; exit 1; }
mv "$target.tmp" "$target"

# prune: the newest dailies, then one a week
n=0; weeks=0; seen=" "; removed=0
for f in $(ls -1 "$dir"/linkedart-[0-9]*-[0-9]*.dump 2>/dev/null | sort -r); do
  n=$((n + 1))
  day=$(basename "$f" | sed -E 's/^linkedart-([0-9]{8})-.*/\1/')
  week=$(date -d "$day" +%G%V 2>/dev/null || echo "$day")
  # a week the dailies already reach needs no weekly of its own
  if [ "$n" -le "$keep_daily" ]; then [[ "$seen" == *" $week "* ]] || seen+="$week "; continue; fi
  if [[ "$seen" != *" $week "* ]] && [ "$weeks" -lt "$keep_weekly" ]; then seen+="$week "; weeks=$((weeks + 1)); continue; fi
  rm -f "$f"; removed=$((removed + 1))
done

size=$(du -h "$target" | cut -f1)
echo "backup: $(basename "$target"), $size, $tables tables' rows, $(( $(date +%s) - start )) s; $removed old dump(s) removed; $(ls -1 "$dir"/linkedart-*.dump | wc -l) kept in $dir"
