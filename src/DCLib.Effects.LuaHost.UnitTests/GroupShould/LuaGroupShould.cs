namespace DCLib.Effects.LuaHost.UnitTests.GroupShould;

using Converters.TypeConverters;
using Converters.TypeConverters.LuaUserData;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Builder;
using Functions.Group;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;
using ServiceCollectionExtensions;

/// <summary>
/// Groups are implemented in C# (<see cref="LuaGroup{TId}"/>). These tests build a state with only what groups need:
/// the id tables and the CardGroup / CharacterGroup tables. No Lua source other than the test snippets is involved.
/// </summary>
public sealed class LuaGroupShould : IDisposable
{
    private readonly ServiceProvider provider;
    private readonly IServiceScope scope;
    private readonly Lua54State state;

    public LuaGroupShould()
    {
        var accessor = new LuaStateAccessor();
        var services = new ServiceCollection();
        services.AddSingleton(accessor);
        services.AddDcLibLuaHost();
        provider = services.BuildServiceProvider();
        scope = provider.CreateScope();

        var builder = new LuaStateBuilder<Lua54State>(scope.ServiceProvider, () =>
        {
            var created = Lua54State.Create();
            accessor.State = created;
            return created;
        });
        builder.AddScript("""
            Ability = {}
            Card = {}
            Character = {}
            """);
        builder.AddInitializer(_ => scope.ServiceProvider.GetRequiredService<LuaIdFactory>().Initialize());
        builder.RegisterGroupTables(scope.ServiceProvider);
        state = builder.BuildAsync().AsTask().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        scope.Dispose();
        provider.Dispose();
    }

    private ILuaConverter<IReadOnlyList<GameCardId>> CardGroups =>
        scope.ServiceProvider.GetRequiredService<ILuaConverter<IReadOnlyList<GameCardId>>>();

    private ILuaConverter<IReadOnlyList<GameCharacterId>> CharacterGroups =>
        scope.ServiceProvider.GetRequiredService<ILuaConverter<IReadOnlyList<GameCharacterId>>>();

    private static GameCardId NewCard() => new(Guid.NewGuid());

    private LuaValue Run(string script, params LuaValue[] arguments)
    {
        var function = state.DoString($"return function(...) {script} end")[0].Read<LuaFunction>();
        var result = function.Invoke(arguments);
        return result.Length == 0 ? LuaValue.Nil : result[0];
    }
    
    [Fact]
    public void RoundTripIdsInOrder()
    {
        var ids = new[] { NewCard(), NewCard(), NewCard() };

        Assert.Equal(ids, CardGroups.ConvertToEngine(CardGroups.ConvertToScript(ids)));
    }

    [Fact]
    public void IgnoreDuplicateIds()
    {
        var id = NewCard();

        Assert.Single(CardGroups.ConvertToEngine(CardGroups.ConvertToScript([id, id])));
    }

    [Fact]
    public void ReportCountAndLengthToScripts()
    {
        var group = CardGroups.ConvertToScript([NewCard(), NewCard()]);

        Assert.Equal(4, Run("local g = ...; return g:GetCount() + #g", group).Read<int>());
    }

    [Fact]
    public void ContainAnIdByValue()
    {
        var id = NewCard();
        var group = CardGroups.ConvertToScript([id]);
        var same = CardGroups.ConvertToScript([new GameCardId((Guid)id)]);

        Assert.True(Run("local g, other = ...; return g:IsContains(other[1])", group, same).Read<bool>());
    }

    [Fact]
    public void AddAndRemoveCards()
    {
        var a = NewCard();
        var b = NewCard();
        var group = CardGroups.ConvertToScript([a]);
        var other = CardGroups.ConvertToScript([b]);

        Run("local g, o = ...; g:AddCard(o[1])", group, other);
        Assert.Equal([a, b], CardGroups.ConvertToEngine(group));

        Run("local g, o = ...; g:RemoveCard(o[1])", group, other);
        Assert.Equal([a], CardGroups.ConvertToEngine(group));
    }

    [Fact]
    public void FilterWithExtraArgumentsAndExclusion()
    {
        var a = NewCard();
        var b = NewCard();
        var group = CardGroups.ConvertToScript([a, b]);

        var kept = Run("local g = ...; return g:Filter(function(id, wanted) return true end, g[1], 'x')", group);

        Assert.Equal([b], CardGroups.ConvertToEngine(kept));
    }

    [Fact]
    public void AnswerIsExistsWithACount()
    {
        var group = CardGroups.ConvertToScript([NewCard(), NewCard()]);

        Assert.True(Run("local g = ...; return g:IsExists(function() return true end, 2)", group).Read<bool>());
        Assert.False(Run("local g = ...; return g:IsExists(function() return true end, 3)", group).Read<bool>());
        Assert.False(Run("local g = ...; return g:IsExists(function() return false end)", group).Read<bool>());
    }

    [Fact]
    public void KeepCardAndCharacterGroupsApart()
    {
        var cards = CardGroups.ConvertToScript([NewCard()]);
        var characters = CharacterGroups.ConvertToScript([new GameCharacterId(Guid.NewGuid())]);

        Assert.ThrowsAny<Exception>(() => CharacterGroups.ConvertToEngine(cards));
        Assert.Single(CharacterGroups.ConvertToEngine(characters));
    }
}
