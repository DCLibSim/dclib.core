namespace DCLib.Effects.LuaHost;

using Ability;
using Builder;
using Converters;
using DCLib.Core.Rules.Abstractions.Models;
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
    private IReadOnlyDictionary<string, string> individualCardScripts = new Dictionary<string, string>();

    private ILuaState? luaState;

    public DcLibScriptRuntime(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        this.serviceProvider = serviceProvider;
        this.luaStateAccessor = serviceProvider.GetRequiredService<LuaStateAccessor>();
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
        luaStateBuilder.AddScript(initialiseScript);
        luaState = await luaStateBuilder.BuildAsync(cancellationToken);
        this.individualCardScripts = new Dictionary<string, string>(individualCardScripts);
    }

    /// <summary>
    /// Registers the abilities defined by a card script onto one card instance.
    /// </summary>
    /// <param name="card">The card instance receiving the abilities.</param>
    /// <param name="cardNumber">The card number whose script defines the abilities.</param>
    /// <param name="cancellationToken">Cancels ability registration.</param>
    /// <returns><see langword="true"/> if a script defined the card's abilities.</returns>
    public async Task<bool> RegisterCardAbilitiesAsync(
        GameCardId card,
        string cardNumber,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cardNumber);
        cancellationToken.ThrowIfCancellationRequested();

        var state = luaState
            ?? throw new InvalidOperationException("The Lua script runtime has not been initialized.");
        if (!individualCardScripts.TryGetValue(cardNumber, out var script))
        {
            return false;
        }

        var cardIdConverter = serviceProvider.GetRequiredService<ILuaConverter<GameCardId>>();
        state["__DCLIB_CURRENT_CARD"] = cardIdConverter.ConvertToScript(card);
        await state.DoStringAsync(script, cancellationToken: cancellationToken);
        return true;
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
