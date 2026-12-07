namespace DCLib.Core.Data.Sqlite.Reading;

using Schema;

internal static class DcLibSqliteCardQueries
{
    public static string ReadCards(DcLibSqliteSetIdFilter? filter) => $"""
        SELECT {DcLibSqliteSchema.SetId}, {DcLibSqliteSchema.DcLibSqliteCards.CardType}, {DcLibSqliteSchema.DcLibSqliteCards.CharacterColour},
               {DcLibSqliteSchema.DcLibSqliteCards.OptionColour}, {DcLibSqliteSchema.DcLibSqliteCards.CardName}, {DcLibSqliteSchema.DcLibSqliteCards.PlayCost},
               {DcLibSqliteSchema.DcLibSqliteCards.UseCost}, {DcLibSqliteSchema.DcLibSqliteCards.Dp}, {DcLibSqliteSchema.DcLibSqliteCards.Level}
        FROM {DcLibSqliteSchema.DcLibSqliteCards.Table}
        {DcLibSqliteSetIdFilter.WhereClause(filter)}
        ORDER BY {DcLibSqliteSchema.SetId};
        """;

    public static string ReadCollection(string tableName, string valueColumn, DcLibSqliteSetIdFilter? filter) =>
        $"SELECT {DcLibSqliteSchema.SetId}, {valueColumn} FROM {tableName} {DcLibSqliteSetIdFilter.WhereClause(filter)};";
}
