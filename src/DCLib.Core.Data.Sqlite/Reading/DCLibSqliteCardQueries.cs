namespace DCLib.Core.Data.Sqlite.Reading;

using Schema;

internal static class DCLibSqliteCardQueries
{
    public static string ReadCards(DCLibSqliteSetIdFilter? filter) => $"""
        SELECT {DCLibSqliteSchema.SetId}, {DCLibSqliteSchema.DCLibSqliteCards.CardType}, {DCLibSqliteSchema.DCLibSqliteCards.CharacterColour},
               {DCLibSqliteSchema.DCLibSqliteCards.OptionColour}, {DCLibSqliteSchema.DCLibSqliteCards.CardName}, {DCLibSqliteSchema.DCLibSqliteCards.PlayCost},
               {DCLibSqliteSchema.DCLibSqliteCards.UseCost}, {DCLibSqliteSchema.DCLibSqliteCards.Dp}, {DCLibSqliteSchema.DCLibSqliteCards.Level}
        FROM {DCLibSqliteSchema.DCLibSqliteCards.Table}
        {DCLibSqliteSetIdFilter.WhereClause(filter)}
        ORDER BY {DCLibSqliteSchema.SetId};
        """;

    public static string ReadCollection(string tableName, string valueColumn, DCLibSqliteSetIdFilter? filter) =>
        $"SELECT {DCLibSqliteSchema.SetId}, {valueColumn} FROM {tableName} {DCLibSqliteSetIdFilter.WhereClause(filter)};";
}
