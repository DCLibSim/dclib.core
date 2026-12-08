# DCLib.Core.Data.Sqlite

Reads DCLib card data from a SQLite database. This is for card data only; localised text is not stored here (`CardName` and `AliasId` are localisation ids).

```csharp
IReadOnlyList<Card> cards = DCLibSqliteCardReader.ReadAll("cards.db");
```

`ReadAll` opens the file read-only, reads every table in one transaction, and returns the cards. For a client that makes repeated queries, hold an open session:

```csharp
await using var database = await DCLibSqliteCardDatabase.OpenReadOnlyAsync("cards.db");
Card card = await database.Cards.GetBySetIdAsync("BT1-001");
```

The database session owns its connection; dispose it when the client is finished. `OpenAsync` defaults to read-only and can open an existing database read-write for future writer support. A value that does not fit its data type, or a row that refers to a card that does not exist, throws `InvalidDataException`.

## Database layout

`Schema/Schema.sql` is the definition of the database and is shipped in the package under `contentFiles/any/any/`. A card is one row in `Cards`; its aliases and traits are rows in `CardAliases` and `CardTraits`, linked by `SetId`. Archetypes belong to names, not cards: `NameArchetypes` is keyed by name id (`CardName`, the same id as `Cards.CardName` and `CardAliases.AliasId`), and a card has the archetypes of its own name and of each alias.

### Cards with no value (NULL)

`PlayCost`, `UseCost`, `Dp` and `Level` are nullable. NULL means the card has no such value (a Tamer has no `Dp`, an Option has no `Level`), and a stored number is a real value of 0 or more. The reader leaves a NULL column at whatever default `Card` declares for it (currently `-1`), so only this library deals with NULL; nothing in `DCLib.Core.Data` or the rules engine changes. A negative number is rejected by the schema.

A database created before this change has these columns as `NOT NULL` and stores `-1`. It still reads correctly (the `-1` comes through as `-1`), but to move it to the new schema run `Schema/Migrations/001-nullable-card-values.sql` on a copy of the database. It rebuilds `Cards`, turns `-1` into NULL, and keeps the alias, trait and archetype rows.

### Metadata the engine does not read

These tables and columns are kept in the database for clients and importers. The rules engine, the Lua interpreter and their abstractions do not read them, and `DCLib.Core.Data` (`Card`, `Trait`) is unchanged; `DCLibSqliteCardReader` does not read them yet either. If a consumer needs one, extend the relevant contract and reader at that point.

| Table / column | What it holds |
| --- | --- |
| `Cards.Format` | A one-byte card format for the client. Defaults to 0. This schema does not name the values. |
| `CardTraits.Category` | `TraitCategory` of the trait on that card: 0 Form, 1 Attribute, 2 Type. Independent of where a card stores the trait, and authoritative over any numeric range convention. |
| `CardArtwork` | One row per printing of a card artwork: `SetId`, `ImageKey` (an opaque key the client resolves to the image), `Block` and `SetNumber` (plain numbers). The same image repeats across rows when blocks, sets or languages reuse it. `IsPrimary` marks the one row that represents an `ImageKey` (at most one per key). Language availability is expressed by `Block`. |

## Project layout

| Folder / file | What goes there |
| --- | --- |
| `DCLibSqliteCardDatabase.cs` | Public session and connection owner; composes readers (and a future writer) over one connection. |
| `DCLibSqliteCardReader.cs` | Public card reader for session queries and one-shot reads. |
| `DCLibSqliteDatabaseAccessMode.cs` | Public read-only/read-write connection mode. |
| `Connections/` | Internal shared connection lifetime and operation serialization. |
| `Reading/` | Internal DCLib-prefixed SQL builders, row records, reader extensions, filters and child-table reader. |
| `Schema/` | `Schema.sql`, `DCLibSqliteSchema` (the only code location for table and column names) and `TraitCategory`. `Schema/Migrations/` holds the numbered scripts that move an older database to the current schema. |
| `Writing/` | Reserved for a future writer, composed over the database session. |

Public API types use the `DCLibSqlite` prefix to distinguish this DCLib-specific reader from general SQLite utilities. Implementation helpers are internal. This project depends on `DCLib.Core.Data` and the SQLite provider; `DCLib.Core.Rules` and `DCLib.Effects.LuaHost` must not reference it.
