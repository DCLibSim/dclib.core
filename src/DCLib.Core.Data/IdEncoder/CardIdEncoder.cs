namespace DCLib.Core.Data.IdEncoder;

using System.Globalization;
using System.Text.RegularExpressions;

internal static partial class CardIdEncoder
{
    // 1-3 upper-case letters, optional set 1-99, exactly 3 card digits. ASCII only, \z rejects a trailing newline.
    // This is the standard DigiCa Pattern for a Set Number for a Card.
    [GeneratedRegex(@"^(?<prefix>[A-Z]{1,3})(?<set>[1-9][0-9]?)?-(?<card>[0-9]{3})\z")]
    private static partial Regex CardIdPattern();

    /// <summary>
    /// Generates the Integer Identifier to be used for Custom Triggers and Continuous Effects.
    /// </summary>
    /// <param name="cardId">The set identifier following the matching <see cref="CardIdPattern"/></param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException">The cardId is null, and can't be used.</exception>
    /// <exception cref="FormatException">The set identifier does not follow the required set identifier pattern.</exception>
    public static int GetLuaId(string cardId)
    {
        ArgumentNullException.ThrowIfNull(cardId);
        var match = CardIdPattern().Match(cardId);
        if (!match.Success)
        {
            throw new FormatException($"Invalid card identifier '{cardId}'.");
        }

        // Bijective base-26: A=0 .. Z=25, AA=26 .. ZZZ=18277.
        var prefix = 0;
        foreach (var c in match.Groups["prefix"].Value)
        {
            prefix = (prefix * 26) + (c - 'A') + 1;
        }

        // Reduce it by 1 so that we aren't wasting a value.
        prefix--;

        var set = match.Groups["set"].Success ? int.Parse(match.Groups["set"].Value, CultureInfo.InvariantCulture) : 0;
        var card = int.Parse(match.Groups["card"].Value, CultureInfo.InvariantCulture);
        if (card < 1)
        {
            throw new FormatException($"Invalid card identifier '{cardId}': the card number starts at 001.");
        }

        return (((prefix * 100) + set) * 1000) + card;
    }
}