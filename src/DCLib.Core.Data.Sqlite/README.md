# DCLib.Core.Data.Sqlite

Reads DCLib card data from a SQLite database. This is for card data only; localised text is not stored here (`CardName` and `AliasId` are localisation ids).

```csharp
IReadOnlyList<Card> cards = SqliteCardReader.ReadAll("cards.db");
```

`ReadAll` opens the file read-only, reads every table in one transaction, and returns the cards. A value that does not fit its data type, or a row that refers to a card that does not exist, throws `InvalidDataException`.

## Database layout

`Schema/Schema.sql` is the definition of the database and is shipped in the package under `contentFiles/any/any/`. A card is one row in `Cards`; its aliases, traits and archetypes are rows in `CardAliases`, `CardTraits` and `CardArchetypes`, linked by `SetId`.

## Project layout

| Folder / file | What goes there |
| --- | --- |
| `SqliteCardReader.cs` | The public entry point. Opens the database and assembles `Card` objects, nothing more. |
| `Schema/` | `Schema.sql`, and `SqliteSchema`, the one place in code that repeats its table and column names. |
| `Reading/` | Internal helpers for reading: plain row records, `SqliteDataReader` extensions and the child-table reader. |
| `Writing/` | Reserved for the writer, if one is added. It should use `SqliteSchema` too. |

Only `SqliteCardReader` (and a future writer) is public. Everything else is `internal`. This project depends on `DCLib.Core.Data` only; `DCLib.Core.Rules` and `DCLib.Effects.LuaHost` must not reference it.
