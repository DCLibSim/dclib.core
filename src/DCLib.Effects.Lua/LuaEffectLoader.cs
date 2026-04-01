namespace DCLib.Effects.Lua;

using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.CardService;

internal sealed class LuaEffectLoader
{
    private readonly ICardService cardService;
    private readonly IAbilityService abilityService;

    public LuaEffectLoader(ICardService cardService, IAbilityService abilityService)
    {
        this.cardService = cardService;
        this.abilityService = abilityService;
    }

    public void RegisterInitialEffect(string setIdentifier, GameCardId gameCardId)
    {
        if (setIdentifier is "BT1-029")
        {
            
        }
    }
}