namespace DCLib.Effects.LuaHost.UnitTests.Helpers;

using Ability;
using Card;
using Character;
using DCLib.Core.Rules;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.PublicServices;
using DCLib.Core.Rules.ServiceCollectionExtensions;
using DCLib.Effects.LuaHost;
using DCLib.Effects.LuaHost.Converters;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

internal sealed class LuaPuzzleMockCreator
{
    private LuaPuzzleMockCreator(
        IServiceProvider serviceProvider,
        IGameMessageService mockGameMessageService)
    {
        ServiceProvider = serviceProvider;
        MockGameMessageService = mockGameMessageService;
        PuzzleHandler = new PuzzleHandler(serviceProvider, mockGameMessageService);
        LuaScriptRuntime = new DcLibScriptRuntime(serviceProvider);
    }

    public DcLibScriptRuntime LuaScriptRuntime { get; set; }

    public PuzzleHandler PuzzleHandler { get; set; }

    public IGameMessageService MockGameMessageService { get; set; }

    public IServiceProvider ServiceProvider { get; set; }

    public static LuaPuzzleMockCreator Create()
    {
        var gameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(gameMessageService);
        return new LuaPuzzleMockCreator(serviceProvider, gameMessageService);
    }

    private static IServiceProvider RegisterServices(IGameMessageService mockGameMessageService)
    {
        var services = new ServiceCollection();
        services.RegisterPuzzleHandler();
        services.RegisterPublicApiServices();
        services.AddLuaConverters();
        services.AddLuaAbilityFunctions();
        services.AddLuaCardFunctions();
        services.AddLuaCharacterFunctions();
        services.AddSingleton(mockGameMessageService);

        return services.BuildServiceProvider();
    }
}