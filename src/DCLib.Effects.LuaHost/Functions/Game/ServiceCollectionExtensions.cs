namespace DCLib.Effects.LuaHost.Functions.Game;

using Actions;
using Conditions;
using Handler.Abilities;
using Properties;
using Microsoft.Extensions.DependencyInjection;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLuaGameFunctions(this IServiceCollection services)
    {
        services.AddScoped<GetMatchingCharactersFunction>();
        services.AddScoped<GetMatchingCardsFunction>();
        services.AddScoped<GetAbilitiesWithKeywordFunction>();
        services.AddScoped<GetAbilitiesWithKeywordActionFunction>();
        services.AddScoped<GetAbilitiesWithTimingFunction>();
        services.AddScoped<IsHasAbilitiesWithKeywordActionFunction>();
        services.AddScoped<IsExistingMatchingCharacterFunction>();
        services.AddScoped<PreventDeletionFunction>();
        services.AddScoped<EnablePiercingFunction>();
        services.AddScoped<ChangeAttackTargetFunction>();
        services.AddScoped<CanPayCostFunction>();
        services.AddScoped<ActivateAbilityFunction>();
        services.AddScoped<GetMemoryFunction>();
        services.AddScoped<GetTurnPlayerFunction>();
        services.AddScoped<GetAttackingCharacterFunction>();
        services.AddScoped<GetAttackTargetFunction>();
        services.AddScoped<TrashFunction>();
        services.AddScoped<HasKeywordFunction>();
        services.AddScoped<GainMemoryFunction>();
        services.AddScoped<LoseMemoryFunction>();
        services.AddScoped<PlayCardsFunction>();
        services.AddScoped<GetReducedPaidCostFunction>();
        services.AddScoped<ReducePaidCostFunction>();
        services.AddScoped<SuspendFunction>();
        services.AddScoped<UnsuspendFunction>();
        services.AddScoped<SelectMatchingCharacterFunction>();
        services.AddScoped<SelectAbilityFunction>();
        services.AddScoped<SelectCardsFunction>();
        services.AddScoped<SelectMatchingCardFunction>();
        services.AddScoped<DeleteFunction>();
        services.AddScoped<CharacterToHandFunction>();
        services.AddScoped<MoveCardToHandFunction>();
        services.AddScoped<DeclareAttackFunction>();
        services.AddScoped<SelectAndDeclareAttackFunction>();
        services.AddScoped<AddSecurityFunction>();
        services.AddScoped<LoadScriptFunction>();
        services.AddScoped<DrawCardsFunction>();
        services.AddScoped<RevealCardsFunction>();
        services.AddScoped<UnrevealCardsFunction>();
        services.AddScoped<CreateCharacterFunction>();
        services.AddScoped<PerformProcedureFunction>();
        services.AddScoped<DnaDigivolveFunction>();
        services.AddScoped<RaiseEventFunction>();
        return services;
    }
}
