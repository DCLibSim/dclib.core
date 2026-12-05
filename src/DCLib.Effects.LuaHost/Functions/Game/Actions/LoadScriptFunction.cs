namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using Exceptions;
using NuLua;

/// <summary>
/// <c>Game.LoadScript(name)</c>: reads the named script through the host's <see cref="ILuaScriptSource"/> and runs it in this state,
/// waiting for it to finish, so a loaded script can load further scripts. Each name is loaded once per state: it returns
/// true when it ran the script, and false when the script had already been loaded (or is still loading, which is how two
/// scripts that load each other avoid looping). It can be called from <c>Initialise.lua</c>, a card script's body, or an operation, but not
/// from <c>value</c>, <c>target</c> or <c>condition</c>, which the engine calls synchronously.
/// </summary>
internal sealed class LoadScriptFunction : IAsyncLuaFunction<LoadScriptFunction.Request>
{
    private readonly ILuaFuncArgumentsReader argumentsReader;
    private readonly LuaStateAccessor stateAccessor;
    private readonly ILuaScriptSource? scriptSource;

    // This function is scoped, so there is one set per Lua state.
    private readonly HashSet<string> loadedScripts = new(StringComparer.Ordinal);

    public record Request([LuaFuncArgument(0)] string Name);

    public LoadScriptFunction(
        ILuaFuncArgumentsReader argumentsReader,
        LuaStateAccessor stateAccessor,
        ILuaScriptSource? scriptSource = null)
    {
        this.argumentsReader = argumentsReader;
        this.stateAccessor = stateAccessor;
        this.scriptSource = scriptSource;
    }

    public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

    public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken)
    {
        var name = ValidateName(request.Name);
        if (loadedScripts.Contains(name))
        {
            return false;
        }

        var source = scriptSource
            ?? throw new InvalidOperationException("Game.LoadScript needs an ILuaScriptSource: register one next to AddDcLibLuaHost.");
        var script = await source.ReadAsync(name, cancellationToken) ?? throw new LuaScriptNotFoundException(name);
        var state = stateAccessor.State ?? throw new InvalidOperationException("The Lua state is not initialized.");

        // Marked before it runs, so a script that (indirectly) loads itself does not recurse.
        loadedScripts.Add(name);
        await LuaScriptRunner.RunAsync(state, script, cancellationToken);
        return true;
    }

    private static string ValidateName(string name)
    {
        var valid = !string.IsNullOrWhiteSpace(name)
            && !name.Contains('\\')
            && !name.Contains(':')
            && !name.StartsWith('/')
            && name.Split('/').All(segment => segment.Length > 0 && segment != "." && segment != "..");
        return valid ? name : throw new InvalidLuaScriptNameException(name);
    }
}
