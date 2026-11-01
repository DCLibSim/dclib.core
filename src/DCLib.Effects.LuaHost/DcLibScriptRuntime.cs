namespace DCLib.Effects.LuaHost;

using Builder;
using Converters.TypeConverters;
using Converters.TypeConverters.LuaUserData;
using DCLib.Core.Rules.Abstractions.Models;
using Functions.Ability;
using Functions.Card;
using Functions.Character;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;

/// <summary>
/// The main entry-point for Lua-scripted card abilities.
/// </summary>
internal sealed class DcLibScriptRuntime : IDisposable
{
    private readonly IServiceProvider serviceProvider;
    private readonly LuaStateBuilder<Lua54State> luaStateBuilder;
    private readonly LuaStateAccessor luaStateAccessor;
    private readonly CardScriptRegistry cardScriptRegistry;

    private ILuaState? luaState;

    public DcLibScriptRuntime(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        this.serviceProvider = serviceProvider;
        this.luaStateAccessor = serviceProvider.GetRequiredService<LuaStateAccessor>();
        this.cardScriptRegistry = serviceProvider.GetRequiredService<CardScriptRegistry>();
        this.luaStateBuilder = new LuaStateBuilder<Lua54State>(serviceProvider, CreateState);
    }

    /// <summary>
    /// Loads the initialisation script and card-specific scripts.
    /// </summary>
    /// <param name="initialiseScript">The shared initialisation script.</param>
    /// <param name="individualCardScripts">Scripts keyed by card number.</param>
    /// <param name="cancellationToken">Cancels script loading.</param>
    public async Task InitialiseAsync(
        string initialiseScript,
        Dictionary<string, string> individualCardScripts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(initialiseScript);
        ArgumentNullException.ThrowIfNull(individualCardScripts);
        if (luaState is not null)
        {
            throw new InvalidOperationException("The Lua script runtime has already been initialized.");
        }

        luaStateBuilder.RegisterAbilityTable();
        luaStateBuilder.RegisterCardTable();
        luaStateBuilder.RegisterCharacterTable();
        luaStateBuilder.AddInitializer(_ => serviceProvider.GetRequiredService<LuaIdFactory>().Initialize());
        luaStateBuilder.AddScript(initialiseScript);

        var cardScriptTables = new Dictionary<string, LuaTable>(StringComparer.Ordinal);
        foreach (var cardScript in individualCardScripts)
        {
            luaStateBuilder.AddFunction("GetId", state =>
            {
                var scriptTable = state.CreateTable();
                cardScriptTables.Add(cardScript.Key, scriptTable);
                state.Push(scriptTable);
                state.Push(cardScript.Key);
                return 2;
            });
            luaStateBuilder.AddScript(cardScript.Value);
            luaStateBuilder.AddInitializer(_ =>
            {
                var definition = cardScriptTables[cardScript.Key]["initial_function"];
                if (definition.Type is LuaValueType.Function)
                {
                    cardScriptRegistry.Register(cardScript.Key, definition.Read<LuaFunction>());
                }
            });
        }
        
        luaState = await luaStateBuilder.BuildAsync(cancellationToken);
    }

    /// <summary>
    /// Registers the abilities defined by a card script onto one card instance.
    /// </summary>
    /// <param name="card">The card instance receiving the abilities.</param>
    /// <param name="cardNumber">The card number whose script defines the abilities.</param>
    /// <param name="cancellationToken">Cancels ability registration.</param>
    /// <returns><see langword="true"/> if a script defined the card's abilities.</returns>
    public Task<bool> RegisterCardAbilitiesAsync(
        GameCardId card,
        string cardNumber,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cardNumber);
        cancellationToken.ThrowIfCancellationRequested();

        _ = luaState
            ?? throw new InvalidOperationException("The Lua script runtime has not been initialized.");
        if (!cardScriptRegistry.TryGetDefinition(cardNumber, out var definition))
        {
            return Task.FromResult(false);
        }

        var cardIdConverter = serviceProvider.GetRequiredService<ILuaConverter<GameCardId>>();
        definition.Invoke(cardIdConverter.ConvertToScript(card));
        return Task.FromResult(true);
    }

    private Lua54State CreateState()
    {
        var state = Lua54State.Create();
        luaStateAccessor.State = state;
        return state;
    }

    public void Dispose()
    {
        luaState?.Dispose();
        if (ReferenceEquals(luaStateAccessor.State, luaState))
        {
            luaStateAccessor.State = null;
        }
    }
}
