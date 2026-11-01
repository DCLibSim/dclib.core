namespace DCLib.Effects.LuaHost.UnitTests.Converters;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Converters;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

public class LuaValueConvertersShould
{
    [Fact]
    public void ReadAbilityIdFromGuidString()
    {
        var expected = new AbilityId(Guid.NewGuid());

        var luaValue = LuaValueConverters.ToLuaValue(expected);
        var actual = LuaValueConverters.ReadAbilityId(luaValue);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void RejectNonStringAbilityId()
    {
        Assert.Throws<InvalidLuaDataTypeException<AbilityId>>(
            () => LuaValueConverters.ReadAbilityId(LuaValue.Nil));
    }
}
