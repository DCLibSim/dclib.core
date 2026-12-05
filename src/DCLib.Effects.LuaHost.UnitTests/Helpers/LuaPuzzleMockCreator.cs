namespace DCLib.Effects.LuaHost.UnitTests.Helpers;

using Core.Rules.GameHandlers;
using DCLib.Core.Rules;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.PublicServices;
using DCLib.Core.Rules.ServiceCollectionExtensions;
using DCLib.Effects.LuaHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using ServiceCollectionExtensions;

internal sealed class LuaPuzzleMockCreator
{
    private LuaPuzzleMockCreator(
        IServiceProvider serviceProvider,
        IGameMessageService mockGameMessageService,
        EmbeddedScriptSource scriptSource)
    {
        ServiceProvider = serviceProvider;
        ScriptSource = scriptSource;
        MockGameMessageService = mockGameMessageService;
        PuzzleHandler = new PuzzleHandler(serviceProvider, mockGameMessageService);
        LuaScriptRuntime = new DcLibScriptRuntime(serviceProvider);
    }

    public DcLibScriptRuntime LuaScriptRuntime { get; set; }

    public PuzzleHandler PuzzleHandler { get; set; }

    public IGameMessageService MockGameMessageService { get; set; }

    /// <summary>Where <c>Game.LoadScript</c> reads from: the TestScripts folder, in place of the one beside Initialise.lua.</summary>
    public EmbeddedScriptSource ScriptSource { get; }

    public IServiceProvider ServiceProvider { get; set; }

    public static LuaPuzzleMockCreator Create()
    {
        var gameMessageService = Substitute.For<IGameMessageService>();
        var scriptSource = new EmbeddedScriptSource();
        var serviceProvider = RegisterServices(gameMessageService, scriptSource);
        return new LuaPuzzleMockCreator(serviceProvider, gameMessageService, scriptSource);
    }

    private static IServiceProvider RegisterServices(IGameMessageService mockGameMessageService, EmbeddedScriptSource scriptSource)
    {
        var services = new ServiceCollection();
        services.RegisterPuzzleHandler();
        services.RegisterPublicApiServices();
        services.AddDcLibLuaHost();
        services.AddSingleton(mockGameMessageService);
        services.AddSingleton<ILuaScriptSource>(scriptSource);

        return services.BuildServiceProvider();
    }
}