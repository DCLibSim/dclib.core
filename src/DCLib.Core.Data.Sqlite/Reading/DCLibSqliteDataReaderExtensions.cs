namespace DCLib.Core.Data.Sqlite.Reading;

using System.Numerics;
using Microsoft.Data.Sqlite;

internal static class DCLibSqliteDataReaderExtensions
{
    /// <summary>
    /// Reads an integer column, rejecting values that do not fit in <typeparamref name="T"/> instead of silently truncating them.
    /// </summary>
    /// <typeparam name="T">The integer type the column must fit in.</typeparam>
    /// <param name="reader">The reader, positioned on a row.</param>
    /// <param name="ordinal">The zero-based column ordinal.</param>
    /// <returns>The column value as <typeparamref name="T"/>.</returns>
    /// <exception cref="InvalidDataException">The stored value is outside the range of <typeparamref name="T"/>.</exception>
    public static T ReadInteger<T>(this SqliteDataReader reader, int ordinal)
        where T : IBinaryInteger<T>, IMinMaxValue<T>
    {
        var value = reader.GetInt64(ordinal);
        if (value < long.CreateChecked(T.MinValue) || value > long.CreateChecked(T.MaxValue))
        {
            throw new InvalidDataException(
                $"SQLite value '{value}' in column '{reader.GetName(ordinal)}' is outside the {typeof(T).Name} range.");
        }

        return T.CreateChecked(value);
    }

    /// <summary>
    /// Reads an integer column that may be <c>NULL</c>, rejecting values that do not fit in <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The integer type the column must fit in.</typeparam>
    /// <param name="reader">The reader, positioned on a row.</param>
    /// <param name="ordinal">The zero-based column ordinal.</param>
    /// <returns>The column value as <typeparamref name="T"/>, or <see langword="null"/> if the column is <c>NULL</c>.</returns>
    /// <exception cref="InvalidDataException">The stored value is outside the range of <typeparamref name="T"/>.</exception>
    public static T? ReadNullableInteger<T>(this SqliteDataReader reader, int ordinal)
        where T : struct, IBinaryInteger<T>, IMinMaxValue<T>
    {
        return reader.IsDBNull(ordinal) ? null : reader.ReadInteger<T>(ordinal);
    }
}
