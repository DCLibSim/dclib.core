namespace DCLib.Core.Data.UnitTests.CardIdEncoderTests;

using IdEncoder;

public sealed class CardIdEncoderShould
{
    private const int MaximumId = 1_827_799_999; // ZZZ99-999

    [Fact]
    public void ReturnTheSameIdWhenConvertedTwice()
    {
        Assert.Equal(CardIdEncoder.GetLuaId("BT1-001"), CardIdEncoder.GetLuaId("BT1-001"));
    }

    // Golden values: these pin the released mapping. If one fails, the encoding has changed and every stored or
    // scripted id is now wrong. Fix the code, not the test, unless the change is deliberate and versioned.
    [Theory]
    [InlineData("A-001", 1)]
    [InlineData("B1-001", 101001)]
    [InlineData("P-001", 1500001)]
    [InlineData("BT-001", 7100001)]
    [InlineData("BT1-001", 7101001)]
    [InlineData("BT2-001", 7102001)]
    [InlineData("BT10-001", 7110001)]
    [InlineData("BT99-999", 7199999)]
    [InlineData("EX1-001", 15301001)]
    [InlineData("LM-001", 32400001)]
    [InlineData("ST1-001", 51301001)]
    [InlineData("ZZZ99-999", MaximumId)]
    public void KeepTheReleasedMapping(string cardId, int expected)
    {
        Assert.Equal(expected, CardIdEncoder.GetLuaId(cardId));
    }

    [Theory]
    [InlineData("BT1-001", "BT2-001")]   // different sets
    [InlineData("BT1-001", "BT10-001")]
    [InlineData("BT1-001", "BT1-002")]   // different cards
    [InlineData("P-001", "P-002")]
    [InlineData("BT1-001", "EX1-001")]   // different prefixes
    [InlineData("BT1-001", "ST1-001")]
    [InlineData("ST1-001", "P-001")]
    [InlineData("P-001", "LM-001")]
    [InlineData("BT-001", "BT1-001")]    // with and without a set number
    public void GiveDifferentIdsToDifferentIdentifiers(string first, string second)
    {
        Assert.NotEqual(CardIdEncoder.GetLuaId(first), CardIdEncoder.GetLuaId(second));
    }

    // Regression: counting letters from zero makes a leading 'A' vanish, so B, AB and AAB all gave the same prefix.
    [Fact]
    public void NotLetALeadingAMakeTwoPrefixesCollide()
    {
        var ids = new[] { "B1-001", "AB1-001", "AAB1-001" }.Select(CardIdEncoder.GetLuaId).ToArray();

        Assert.Equal(3, ids.Distinct().Count());
    }

    [Fact]
    public void GiveEveryOneToThreeLetterPrefixItsOwnId()
    {
        // 26 + 676 + 17,576 prefixes, each with the corner combinations of set and card number.
        // Together with the decimal-field test below, this shows the mapping is one-to-one.
        var seen = new HashSet<int>();
        var prefixCount = 0;
        foreach (var prefix in AllPrefixes())
        {
            prefixCount++;
            foreach (var (set, card) in new[] { ("", "001"), ("", "999"), ("1", "001"), ("99", "999"), ("50", "500") })
            {
                var cardId = $"{prefix}{set}-{card}";
                var id = CardIdEncoder.GetLuaId(cardId);

                Assert.InRange(id, 1, MaximumId);
                Assert.True(seen.Add(id), $"{cardId} collided with an earlier identifier.");
            }
        }

        Assert.Equal(18278, prefixCount);
    }

    [Theory]
    [InlineData("BT1-001", 1, 1)]
    [InlineData("BT-001", 0, 1)]
    [InlineData("BT99-999", 99, 999)]
    [InlineData("P-050", 0, 50)]
    [InlineData("EX10-012", 10, 12)]
    public void KeepTheSetAndCardNumberAsReadableDecimalFields(string cardId, int set, int card)
    {
        var id = CardIdEncoder.GetLuaId(cardId);

        Assert.Equal(card, id % 1000);
        Assert.Equal(set, id / 1000 % 100);
    }

    [Theory]
    [InlineData("A-001")]
    [InlineData("BT1-001")]
    [InlineData("ZZZ99-999")]
    public void ReturnAPositiveIdWithoutOverflowAtTheBoundaries(string cardId)
    {
        var id = CardIdEncoder.GetLuaId(cardId);

        Assert.True(id > 0);
        Assert.True(id <= MaximumId);
        Assert.True(id < int.MaxValue);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" BT1-001")]
    [InlineData("BT1-001 ")]
    [InlineData("BT1-001\n")]
    [InlineData("BT1_001")]
    [InlineData("BT1001")]
    [InlineData("BT1-001-")]
    [InlineData("-001")]
    [InlineData("1BT-001")]
    [InlineData("B1T-001")]
    [InlineData("BT1-")]
    [InlineData("P-")]
    [InlineData("BT1-1")]
    [InlineData("BT1-01")]
    [InlineData("BT1-0001")]
    [InlineData("BT1-1000")]
    [InlineData("BT1-000")]
    [InlineData("P-000")]
    [InlineData("BT0-001")]
    [InlineData("BT01-001")]
    [InlineData("BT100-001")]
    [InlineData("BTXX1-001")]
    [InlineData("ABCD-001")]
    [InlineData("BT1-00١")] // an Arabic-Indic digit, which is not an ASCII digit
    public void RejectIdentifiersThatDoNotFollowThePattern(string cardId)
    {
        Assert.Throws<FormatException>(() => CardIdEncoder.GetLuaId(cardId));
    }

    [Fact]
    public void RejectNull()
    {
        Assert.Throws<ArgumentNullException>(() => CardIdEncoder.GetLuaId(null!));
    }

    private static IEnumerable<string> AllPrefixes()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        foreach (var first in letters)
        {
            yield return $"{first}";
        }

        foreach (var first in letters)
        {
            foreach (var second in letters)
            {
                yield return $"{first}{second}";
            }
        }

        foreach (var first in letters)
        {
            foreach (var second in letters)
            {
                foreach (var third in letters)
                {
                    yield return $"{first}{second}{third}";
                }
            }
        }
    }
}