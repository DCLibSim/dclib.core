namespace DCLib.Core.Rules.UnitTests.Repositories.AbilityRepositoryTests;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using Xunit;

public sealed class CloneAbilityShould
{
    [Fact]
    public void CopiesTargetAndTargetLocation()
    {
        var target = (TargetFunc)((_, _, _, _, _) => true);
        var ability = new Ability
        {
            AbilityIdentifier = Guid.NewGuid(),
            OriginalSource = new GameCardId(),
            Source = new GameCardId(),
            Target = target,
            TargetLocation = (Location.BattleArea, Location.Hand),
        };
        var repository = new AbilityRepository();
        repository.AddAbility(ability);

        var clonedAbilityId = repository.CloneAbility(ability.AbilityIdentifier);

        var clonedAbility = repository.GetAbilityById(clonedAbilityId);
        Assert.NotNull(clonedAbility);
        Assert.Same(target, clonedAbility.Target);
        Assert.Equal((Location.BattleArea, Location.Hand), clonedAbility.TargetLocation);
    }
}
