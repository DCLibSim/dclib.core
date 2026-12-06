# DCLib.Core.Data.Sqlite

This package reads the card data represented by `DCLib.Core.Data.Card` from a SQLite database. It does not resolve localized text; `CardName` and alias values remain localization IDs.

`SqliteCardReader.ReadAll(path)` is the existing direct SQLite reader. `EfSqliteCardReader.ReadAll(path)` is an EF Core draft using the same normalized tables and opens the database read-only.

## Schema evolution

The EF model and migrations are the source of truth for the SQLite schema. The packaged `Schema.sql` is generated from the migration script and includes the EF migration history table.

The EF draft uses persistence row types to retain the normalized collection tables. Those row types are not generated from `DCLib.Core.Data.Card`, so changes to the data model still require reviewing the EF mapping and adding a migration. EF Core generates schema changes from its model; it does not automatically generate that model from the DCLib data types.

From the repository root, restore the pinned EF tool and add a migration after changing the EF model:

```sh
dotnet tool restore
dotnet ef migrations add MigrationName \
  --project src/DCLib.Core.Data.Sqlite/DCLib.Core.Data.Sqlite.csproj \
  --startup-project src/DCLib.Core.Data.Sqlite/DCLib.Core.Data.Sqlite.csproj \
  --output-dir Migrations
```

Regenerate the packaged schema script after reviewing the migration:

```sh
bash src/DCLib.Core.Data.Sqlite/GenerateSchema.sh
```
