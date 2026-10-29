// namespace DCLib.Core.Rules.UnitTests.EndToEndHandlerTests;
//
// using AbilityActivationService.Activate;
// using Abstractions.Models;
// using BaseQueryServices.Abilities;
// using DCLib.Core.Data;
// using DCLib.Core.Data.Types;
// using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
// using DCLib.Core.Rules.Abstractions.Types;
// using DCLib.Core.Rules.InterruptiveHandler;
// using DCLib.Core.Rules.Repositories.AbilityRepository;
// using Mocking;
// using NSubstitute;
// using Rules.Repositories.GameStateRepository;
// using Xunit;
//
// /// <summary>
// /// Coverage for <c>ReducePaidCost</c> and <c>SetInterruptingOperationAsCancelled</c> on <c>InterruptiveHandler</c>.
// /// </summary>
// /// <remarks>
// /// Developer requirements (agreed 2026-10-29):
// /// <list type="bullet">
// /// <item><description>An interrupt can cancel the event it interrupts, and cancelling does not stop the other interrupts triggered by the same event.</description></item>
// /// <item><description>An event that is already cancelled cannot be cancelled again: the second call returns <c>false</c>.</description></item>
// /// <item><description>Both accessors only act on the window of the event they name, and return <c>false</c> otherwise (including outside any window).</description></item>
// /// </list>
// /// These tests drive the handler directly, so they do not wait for the Action services to be wired in.
// /// Operation delegates are synchronous today, so nested windows are blocked on with <c>GetResult()</c>.
// /// That is safe here because no player choice is awaited (the mock answers synchronously).
// /// </remarks>
// public class InterruptiveHandlerAccessorsShould
// {
//     [Fact]
//     public async Task SetTheCancelFlagOnTheReturnedInformationWhenAnInterruptCancelsTheEvent()
//     {
//         // Scenario (per developer): an interrupt on Deleted cancels the deletion.
//         // Expected: the call succeeds and the window's returned information reports the cancellation.
//         var scenario = Arrange();
//         var cancelResults = new List<bool>();
//         RegisterInterrupt(scenario, TriggerEvent.Deleted,
//             () => cancelResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted)));
//
//         var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);
//
//         Assert.Equal(new[] { true }, cancelResults);
//         Assert.True(result.CancelAction);
//     }
//
//     [Fact]
//     public async Task ReturnFalseWhenCancellingADifferentEventThanTheOneInterrupted()
//     {
//         // Scenario (per developer): an interrupt on Deleted tries to cancel Played.
//         // Expected: the call fails and the Deleted window is not cancelled.
//         var scenario = Arrange();
//         var cancelResults = new List<bool>();
//         RegisterInterrupt(scenario, TriggerEvent.Deleted,
//             () => cancelResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Played)));
//
//         var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);
//
//         Assert.Equal(new[] { false }, cancelResults);
//         Assert.False(result.CancelAction);
//     }
//
//     [Fact]
//     public void ReturnFalseWithoutThrowingWhenNoWindowIsOpen()
//     {
//         // Scenario (per developer): the accessors are called while no interrupt window is open.
//         // Expected: both return false. They must not throw on the empty window stack.
//         var scenario = Arrange();
//
//         Assert.False(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted));
//         Assert.False(scenario.Handler.ReducePaidCost(TriggerEvent.Played, 1));
//     }
//
//     [Fact]
//     public async Task AccumulateReductionsFromEveryInterruptInTheSameWindow()
//     {
//         // Scenario (per developer): two interrupts on Played reduce the paid cost by 1 and by 2.
//         // Expected: both succeed and the returned information reports a total reduction of 3.
//         var scenario = Arrange();
//         var reduceResults = new List<bool>();
//         RegisterInterrupt(scenario, TriggerEvent.Played,
//             () => reduceResults.Add(scenario.Handler.ReducePaidCost(TriggerEvent.Played, 1)));
//         RegisterInterrupt(scenario, TriggerEvent.Played,
//             () => reduceResults.Add(scenario.Handler.ReducePaidCost(TriggerEvent.Played, 2)));
//
//         var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Played), CancellationToken.None);
//
//         Assert.Equal(new[] { true, true }, reduceResults);
//         Assert.Equal(3, result.ReducePaidCost);
//     }
//
//     [Fact]
//     public async Task NotCancelTheOuterWindowWhenANestedWindowIsCancelled()
//     {
//         // Scenario (per developer): an interrupt on Deleted opens a nested Played window, and an interrupt
//         // there cancels Played.
//         // Expected: the nested window reports the cancellation, and the outer Deleted window does not.
//         var scenario = Arrange();
//         var nestedCancelFlags = new List<bool>();
//         RegisterInterrupt(scenario, TriggerEvent.Deleted, () =>
//             nestedCancelFlags.Add(scenario.Handler
//                 .TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Played), CancellationToken.None)
//                 .GetAwaiter().GetResult()
//                 .CancelAction));
//         RegisterInterrupt(scenario, TriggerEvent.Played,
//             () => scenario.Handler.CancelInterruptingEvent(TriggerEvent.Played));
//
//         var outerResult = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);
//
//         Assert.Equal(new[] { true }, nestedCancelFlags);
//         Assert.False(outerResult.CancelAction);
//     }
//
//     [Fact]
//     public async Task ReturnFalseWhenCancellingAnEventThatIsAlreadyCancelled()
//     {
//         // Scenario (per developer): two interrupts on Deleted both try to cancel the deletion.
//         // Expected: the first succeeds, the second returns false (it cannot cancel what is already cancelled),
//         // and both interrupts still run, because cancelling does not stop the other interrupts.
//         var scenario = Arrange();
//         var cancelResults = new List<bool>();
//         RegisterInterrupt(scenario, TriggerEvent.Deleted,
//             () => cancelResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted)));
//         RegisterInterrupt(scenario, TriggerEvent.Deleted,
//             () => cancelResults.Add(scenario.Handler.CancelInterruptingEvent(TriggerEvent.Deleted)));
//
//         var result = await scenario.Handler.TriggerInterruptiveAbilities(scenario.Event(TriggerEvent.Deleted), CancellationToken.None);
//
//         Assert.Equal(new[] { true, false }, cancelResults);
//         Assert.True(result.CancelAction);
//     }
//
//     /// <summary>
//     /// Registers an Immediate ability on <paramref name="triggerEvent"/> to the scenario's character. It is always
//     /// eligible, because the event targets that character.
//     /// </summary>
//     private static void RegisterInterrupt(Scenario scenario, TriggerEvent triggerEvent, Action operation)
//     {
//         var abilityRepository = scenario.AbilityRepository;
//         var abilityId = abilityRepository.CreateAbility(scenario.CardId);
//         abilityRepository.SetAbilityType(abilityId, AbilityType.Immediate);
//         abilityRepository.SetEvent(abilityId, triggerEvent);
//         abilityRepository.SetCondition(abilityId, (_, _, _, _, _, _, _, _) => true);
//         abilityRepository.SetOperation(abilityId, (_, _, _, _, _, _, _) =>
//         {
//             operation();
//             return 0;
//         });
//         abilityRepository.RegisterAbility(abilityId, scenario.CharacterId);
//     }
//
//     private static Scenario Arrange()
//     {
//         var setup = PuzzleHandlerMockCreation.Create();
//         setup.PuzzleHandler.InitializeDuelPuzzle();
//
//         var player = new Player(0);
//         var card = new Card
//         {
//             SetId = "BT1-001",
//             CardType = CardTypes.Digimon,
//             Colour = Colour.Red,
//             CardName = 1,
//             PlayCost = 2,
//             DP = 1000,
//         };
//         var cardId = setup.PuzzleHandler.AddCardToLocation(player, card, Location.BattleArea | Location.TopCard);
//         var characterId = setup.PuzzleHandler.CreateCharacterOnField(player, cardId, Location.BattleArea);
//
//         // Several interrupts can be eligible in one window, so the player is asked for the order.
//         // The mock always picks the first offered, which keeps registration order.
//         setup.MockGameMessageService
//             .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellationToken: Arg.Any<CancellationToken>())
//             .Returns(callInfo => Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).FirstOrDefault()));
//
//         IInterruptiveHandler handler = new IInterruptiveHandler(
//             setup.GetRequiredService<IAbilityActivateService>(),
//             setup.GetRequiredService<IAbilityRepository>(),
//             setup.GetRequiredService<IGameStateRepository>(),
//             setup.MockGameMessageService,
//             setup.GetRequiredService<IQueryAbilityService>());
//
//         return new Scenario(handler, setup.GetRequiredService<IAbilityRepository>(), cardId, characterId);
//     }
//
//     private sealed record Scenario(
//         IInterruptiveHandler Handler,
//         IAbilityRepository AbilityRepository,
//         GameCardId CardId,
//         GameCharacterId CharacterId)
//     {
//         /// <summary>Builds an event that targets the scenario's character, so its abilities are eligible.</summary>
//         public EventProperties Event(TriggerEvent triggerEvent) => new()
//         {
//             TriggerEvent = triggerEvent,
//             TargetCharacters = [CharacterId],
//             EventReason = Reason.None,
//         };
//     }
// }