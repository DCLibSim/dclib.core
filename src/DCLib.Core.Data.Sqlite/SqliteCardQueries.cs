namespace DCLib.Core.Data.Sqlite;

using Reading;
using Schema;

internal static class SqliteCardQueries
{
    public static string ReadCards(SetIdFilter? filter) => $"""
        SELECT {SqliteSchema.SetId}, {SqliteSchema.Cards.CardType}, {SqliteSchema.Cards.DigimonColour},
               {SqliteSchema.Cards.OptionColour}, {SqliteSchema.Cards.CardName}, {SqliteSchema.Cards.PlayCost},
               {SqliteSchema.Cards.UseCost}, {SqliteSchema.Cards.Dp}, {SqliteSchema.Cards.Level}
        FROM {SqliteSchema.Cards.Table}
        {SetIdFilter.WhereClause(filter)}
        ORDER BY {SqliteSchema.SetId};
        """;

    public static string ReadCollection(string tableName, string valueColumn, SetIdFilter? filter) =>
        $"SELECT {SqliteSchema.SetId}, {valueColumn} FROM {tableName} {SetIdFilter.WhereClause(filter)};";
}
