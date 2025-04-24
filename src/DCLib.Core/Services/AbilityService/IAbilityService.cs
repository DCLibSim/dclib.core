namespace DCLib.Core.Services.AbilityService;

using DCLib.Core.Game;

public interface IAbilityService
{
    /// <summary>
    /// Adds an ability to the ability service for it to track.
    /// </summary>
    /// <param name="ability">The ability to add.</param>
    public void AddAbility(Ability ability);
}
