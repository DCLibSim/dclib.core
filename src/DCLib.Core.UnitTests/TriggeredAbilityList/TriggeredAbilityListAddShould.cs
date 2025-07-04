// namespace DCLib.Core.UnitTests.TriggeredAbilityList;

// using DCLib.Core.Data.Types;
// using DCLib.Core.Game;
// using DCLib.Core.Services.AbilityService.Models;

// public sealed class TriggeredAbilityListAddShould
// {
//     [Fact]
//     public void Add_SortsByTriggerEvent()
//     {
//         var list = new TriggeredAbilityList();
//         var a = new TestAbility(TriggerEvent.EndTurn);
//         var b = new TestAbility(TriggerEvent.StartTurn);
//         var c = new TestAbility(TriggerEvent.OnAttack);

//         list.Add(a);
//         list.Add(b);
//         list.Add(c);

//         var sorted = list.ToList();

//         Assert.Equal(new[] { b, c, a }, sorted);
//     }

//     private sealed class TestAbility : Ability
//     {
//         Ability ability;

//         public TestAbility(TriggerEvent triggerEvent)
//         {
//             this.ability = new(null);
//         }
//     }
// }