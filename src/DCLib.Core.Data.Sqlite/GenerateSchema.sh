#!/usr/bin/env bash
set -euo pipefail

schema_path="src/DCLib.Core.Data.Sqlite/Schema.sql"
temporary_path="$(mktemp)"
trap 'rm -f "$temporary_path"' EXIT

dotnet ef migrations script \
  --project src/DCLib.Core.Data.Sqlite/DCLib.Core.Data.Sqlite.csproj \
  --startup-project src/DCLib.Core.Data.Sqlite/DCLib.Core.Data.Sqlite.csproj \
  --output "$temporary_path"

{
  printf 'PRAGMA foreign_keys = ON;\n\n'
  printf '%s\n' '-- CardName and AliasId are localization IDs; localized text is intentionally not stored here.'
  cat "$temporary_path"
} | awk '
  NF {
    while (blank_lines > 0) {
      print ""
      blank_lines--
    }
    print
    next
  }
  { blank_lines++ }
' > "$schema_path"
