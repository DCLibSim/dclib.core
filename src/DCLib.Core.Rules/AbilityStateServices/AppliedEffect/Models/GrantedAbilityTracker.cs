namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect.Models;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;

/// <summary>
/// A tracker for keeping track of abilities that were granted by the effects of a continuous ability.
/// </summary>
internal sealed class GrantedAbilityTracker
{
    private readonly Dictionary<GrantedAbilityKey, AbilityId> grantedAbilities = new();
    private readonly Dictionary<GrantedAbilityKey, List<CardFieldId>> attachedFieldIds = new();
    private readonly Dictionary<GrantedAbilityKey, AbilityHandler> registeredHandlers = new();

    /// <summary>
    /// Adds an ability as a continuously granted ability.
    /// </summary>
    /// <param name="key">The key associated with the granted ability.</param>
    /// <param name="newAbility">The new ability we have created.</param>
    /// <param name="associatedFieldIds">Field identifiers associated with the ability upon registration.</param>
    /// <returns>The identifier of the old ability, if it is different from the new one.</returns>
    public AbilityId? AddGrantedAbility(GrantedAbilityKey key, AbilityId newAbility, List<CardFieldId>? associatedFieldIds = null)
    {
        if (grantedAbilities.TryGetValue(key, out var oldAbility))
        {
            // If the key already has an associated ability, we should return the old value for the service to clear out.
            grantedAbilities[key] = newAbility;
            return oldAbility == newAbility ? null : oldAbility;
        }
        
        // Adds the ability as a new ability to the key.
        grantedAbilities.Add(key, newAbility);

        if (associatedFieldIds is not null)
        {
            attachedFieldIds[key] = associatedFieldIds;
        }
        
        return null;
    }

    public IEnumerable<GrantedAbilityKey> GetAllGrantedAbilityKeys()
    {
        return grantedAbilities.Keys;
    }

    public List<CardFieldId> GetFieldIdsForAbilityKey(GrantedAbilityKey grantingKey)
    {
        return attachedFieldIds.GetValueOrDefault(grantingKey, []);
    }

    /// <summary>
    /// Records the handler a granted ability was registered to.
    /// This is kept, as an unregistered ability no longer has a handler, but its activation counts are still tied to it.
    /// </summary>
    /// <param name="key">The key associated with the granted ability.</param>
    /// <param name="handler">The handler the ability was registered to.</param>
    public void SetRegisteredHandler(GrantedAbilityKey key, AbilityHandler handler)
    {
        registeredHandlers[key] = handler;
    }

    /// <summary>
    /// Gets the handler a granted ability was last registered to.
    /// </summary>
    /// <param name="key">The key associated with the granted ability.</param>
    /// <param name="handler">The handler the ability was registered to.</param>
    /// <returns><c>false</c> if the granted ability has never been registered.</returns>
    public bool TryGetRegisteredHandler(GrantedAbilityKey key, out AbilityHandler handler)
    {
        return registeredHandlers.TryGetValue(key, out handler);
    }

    public AbilityId GetGrantedAbilityByKey(GrantedAbilityKey grantingKey)
    {
        return grantedAbilities[grantingKey];
    }

    public bool TryGetGrantedAbilityByKey(GrantedAbilityKey grantingKey, out AbilityId abilityId)
    {
        return grantedAbilities.TryGetValue(grantingKey, out abilityId);
    }

    /// <summary>
    /// Gets all the keys associated with a copying ability.
    /// </summary>
    /// <param name="copyingAbilityId">The unique identifier of the ability doing the copying.</param>
    /// <returns>A list of all keys where the copying ability is associated with.</returns>
    public IEnumerable<GrantedAbilityKey> GetAllKeysFromCopyingAbility(AbilityId copyingAbilityId)
    {
        return [.. grantedAbilities.Keys.Where(key => key.CopyingAbility == copyingAbilityId)];
    }

    public void RemoveAllForKey(GrantedAbilityKey key)
    {
        grantedAbilities.Remove(key);
        attachedFieldIds.Remove(key);
        registeredHandlers.Remove(key);
    }
}