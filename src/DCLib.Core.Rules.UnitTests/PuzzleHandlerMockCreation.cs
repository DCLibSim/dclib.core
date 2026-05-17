namespace DCLib.Core.Rules.UnitTests;

using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Repositories.ServiceCollectionExtensions;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Services.ServiceCollectionExtensions;

/// <summary>
/// Factory service for creating a PuzzleHandler with mocked game message service for unit tests.
/// </summary>
internal sealed class PuzzleHandlerMockCreation
{
    private IServiceProvider ServiceProvider { get; }
    
    public IGameMessageService MockGameMessageService { get; }
    
    public PuzzleHandler PuzzleHandler { get; }

    private PuzzleHandlerMockCreation(
        IServiceProvider serviceProvider,
        IGameMessageService mockGameMessageService,
        PuzzleHandler puzzleHandler)
    {
        ServiceProvider = serviceProvider;
        MockGameMessageService = mockGameMessageService;
        PuzzleHandler = puzzleHandler;
    }

    public T GetRequiredService<T>() where T : notnull
    {
        return this.ServiceProvider.GetRequiredService<T>();
    }

    /// <summary>
    /// Creates a new PuzzleHandler with a mocked IGameMessageService and all required dependencies.
    /// </summary>
    public static PuzzleHandlerMockCreation Create()
    {
        var mockGameMessageService = Substitute.For<IGameMessageService>();
        var serviceProvider = RegisterServices(mockGameMessageService);
        var puzzleHandler = new PuzzleHandler(
            serviceProvider,
            serviceProvider.GetRequiredService<IAbilityService>(),
            mockGameMessageService);

        return new PuzzleHandlerMockCreation(serviceProvider, mockGameMessageService, puzzleHandler);
    }

    /// <summary>
    /// Creates a new PuzzleHandler with a custom mocked IGameMessageService and all required dependencies.
    /// </summary>
    public static PuzzleHandlerMockCreation Create(IGameMessageService customMockGameMessageService)
    {
        var serviceProvider = RegisterServices(customMockGameMessageService);
        var puzzleHandler = new PuzzleHandler(
            serviceProvider,
            serviceProvider.GetRequiredService<IAbilityService>(),
            customMockGameMessageService);

        return new PuzzleHandlerMockCreation(serviceProvider, customMockGameMessageService, puzzleHandler);
    }

    private static IServiceProvider RegisterServices(IGameMessageService mockGameMessageService)
    {
        var services = new ServiceCollection();
        services.RegisterGameRepositories();
        services.RegisterGameServices();
        services.AddSingleton(mockGameMessageService);

        return services.BuildServiceProvider();
    }
}
