// namespace DCLib.Core.UnitTests.AbilityService;

// using DCLib.Core.Data;
// using DCLib.Core.Data.Types;
// using DCLib.Core.Game;
// using DCLib.Core.Services.AbilityService;
// using DCLib.Core.Services.AbilityService.Models;

// public class GetTriggeredAbilitiesShould
// {
//     private readonly AbilityService sut;

//     private readonly GameCard sourceCard;


//     public GetTriggeredAbilitiesShould()
//     {
//         sut = new AbilityService();
//         var cardData = new Card
//         {
//             SetId = string.Empty,
//             CardName = 0,
//             CardType = CardTypes.Digimon,
//             Colour = Colour.White,
//             Cost = 5,
//         };
//         sourceCard = new GameCard(cardData, 0, sut)
//         {
//             CardLocation = Location.BattleArea,
//         };
//     }

//     [Fact]
//     public void GetTriggeredAbilities_ShouldFilterOutNonMatchingAbilities()
//     {
//         var handler = Substitute.For<GameCard>();
//         handler.Controller.Returns(Player.One);

//         var ability = Substitute.For<Ability>();
//         ability.Handler.Returns(handler);
//         ability.HandlerPlayer.Returns(Player.One);
//         ability.AbilityType.Returns(AbilityType.Triggered);
//         ability.AbilityTypeModifier.Returns(AbilityTypeModifier.Normal);
//         ability.Source.Returns(new GameCard { CardLocation = Location.BattleArea });
//         ability.Location.Returns(Location.BattleArea);
//         ability.Condition.Returns((ab, hp, t, tp, te, ra, rp) => true);

//         sut.AddAbility(ability);

//         var result = sut.GetTriggeredAbilities(TriggerEvent.Attack, new TriggerParameters());

//         Assert.Contains(ability, result);
//     }

//     [Fact]
//     public void GetImmediateAbilities_ShouldCallConditionAndReturnIfTrue()
//     {
//         var handler = Substitute.For<GameCard>();
//         handler.Controller.Returns(Player.One);

//         var ability = Substitute.For<Ability>();
//         ability.Handler.Returns(handler);
//         ability.HandlerPlayer.Returns(Player.One);
//         ability.AbilityType.Returns(AbilityType.Immediate);
//         ability.AbilityTypeModifier.Returns(AbilityTypeModifier.Normal);
//         ability.Source.Returns(new GameCard { CardLocation = Location.BattleArea });
//         ability.Location.Returns(Location.BattleArea);
//         ability.Condition.Returns((ab, hp, t, tp, te, ra, rp) => true);

//         sut.AddAbility(ability);

//         var result = sut.GetImmediateAbilities(TriggerEvent.Attack, new TriggerParameters());

//         Assert.Contains(ability, result);
//     }

//     [Fact]
//     public void GetContinuousAbilities_ShouldReturnOnlyFilteredOnes_AfterUpdate()
//     {
//         var valid = Substitute.For<Ability>();
//         var invalid = Substitute.For<Ability>();

//         valid.Handler.Returns(Substitute.For<GameCard>());
//         valid.Handler.Controller.Returns(Player.One);
//         valid.AbilityType.Returns(AbilityType.Continuous);
//         valid.AbilityTypeModifier.Returns(AbilityTypeModifier.Normal);
//         valid.Source.Returns(new GameCard { CardLocation = Location.BattleArea });
//         valid.Location.Returns(Location.BattleArea);
//         valid.Condition.Returns((ab, hp, t, tp, te, ra, rp) => true);

//         invalid.Handler.Returns(Substitute.For<GameCard>());
//         invalid.Handler.Controller.Returns(Player.One);
//         invalid.AbilityType.Returns(AbilityType.Continuous);
//         invalid.AbilityTypeModifier.Returns(AbilityTypeModifier.Normal);
//         invalid.Source.Returns(new GameCard { CardLocation = Location.BattleArea });
//         invalid.Location.Returns(Location.BattleArea);
//         invalid.Condition.Returns((ab, hp, t, tp, te, ra, rp) => false);

//         sut.AddAbility(valid);
//         sut.AddAbility(invalid);

//         sut.UpdateContinuousAbilities();

//         var result = sut.GetContinuousAbilities();

//         Assert.Single(result);
//         Assert.Contains(valid, result);
//     }

//     [Fact]
//     public void FilterAbilities_ShouldExcludeInherited_WhenNotInDigivolutionLocation()
//     {
//         var ability = Substitute.For<Ability>();
//         ability.AbilityTypeModifier.Returns(AbilityTypeModifier.Inherited);
//         ability.Source.Returns(new GameCard { CardLocation = Location.BattleArea });

//         var result = sut.GetTriggeredAbilities(TriggerEvent.Attack, new TriggerParameters());

//         Assert.Empty(result);
//     }

//     private Ability CreateTestAbility()
//     {
//         return new()
//         {
//             AbilityIdentifier = Guid.NewGuid(),
//             Source = sourceCard,
//         };
//     }
// }
