# DCLib.Effects.LuaHost

A Lua interpreter and registration layer for card scripts. It runs each card's Lua script and turns what the script defines into the C# delegates and abilities the rules engine already uses.

## How it works

1. **Load.** `DcLibScriptRuntime.InitialiseAsync` creates one Lua state and runs a shared initialisation script, then every card script.
2. **Define.** A card script starts with `local s, id = GetId()`: `s` is a fresh table associated with the set number in `id`. Define `s.initial_function(card)` and any helpers as fields on `s`; helpers can be declared after the entry point because it runs only after the script has loaded.
3. **Register.** After the script loads, the runtime associates `s.initial_function` with the set number. `RegisterCardAbilitiesAsync(cardId, cardNumber)` invokes that function for one physical card. It calls `Ability.Register({ ... })`, which creates the ability through `IAbilityService`. A card with no script or no `initial_function` is skipped and the call returns `false`.
4. **Convert.** Lua functions in an ability (`value`, `target`, `activation`, `condition`, and `operation`) are wrapped as engine delegates. Lua operations run synchronously, then return their result through the engine's awaitable operation contract.

```lua
local s, id = GetId()

function s.initial_function(card)
    Ability.Register({
        source   = card,
        handler  = card,
        type     = ABILITY_TYPE_CONTINUOUS,
        modifier = ABILITY_MODIFIER_INHERITED,
        location = LOCATION_BATTLE_AREA,
        effect   = EFFECT_UPDATE_DP,
        value    = 1000,
        operation = function(self, player, targetCards, targetCharacters, targetPlayer, reasonAbility, reason, reasonPlayer)
            -- Run the ability's operation.
        end,
    })
end

-- Helpers live on s, so they can be declared after the entry point.
s.bonus = 1000
```

## What Lua can call

| Lua | Purpose |
|---|---|
| `GetId()` | Returns the card's own helper table `s` and set number `id` |
| `Ability.Register({...})` | Register an ability; returns its id |
| `ability:GetLabelObject()` / `ability:SetLabelObject(obj)` | The object an ability keeps track of: an ability, card or character id, or nil (keep a player in the label instead). Also the `label_object` field of `Ability.Register` |
| `Ability.Create({...})` | Create an ability without registering it (same fields as `Register`, without `handler`); returns its id |
| `ability:GetX()` / `ability:SetX(value)` | Read or change one property of an ability (see below) |
| `Game.LoadScript(name)` | Run another Lua script, read through the host's `ILuaScriptSource`. Each name runs once; returns false if it was already loaded |
| `Game.CreateCharacter(card, player, location)` | Create a new character from a card on the player's field, without the play trigger. Returns the character, or nil |
| `Game.PerformProcedure({ player, handler, trigger, reason, cards, characters, skip_requirements, override_cost })` | Perform a Procedure of the card `handler` for `player`, found from the trigger event and exact reason modifier (not from an ability). If more than one is valid the player chooses. The Procedure pays its cost, runs its own operation with `cards` and `characters` (nil, an id or a group), and raises its event once it succeeds. `skip_requirements` (default false) skips its activation condition and target function; `override_cost` replaces its memory cost. Returns true if it succeeded |
| `Game.ActivateAbility(ability[, player[, cards[, characters]]])` | Activate a registered ability directly, with no trigger event. `player` (a player number), `cards` and `characters` (each nil, an id or a group) become the target player, target cards and target characters its operation is given. It is activated for its handler's player. An Option's Use Procedure activates the Option's Main ability this way. Returns true if it activated |
| `Game.SelectAbility(player, abilities, min, max)` | Ask `player` to choose between `min` and `max` of the abilities (a plain array, such as `Game.GetAbilitiesForHandlerWithTiming` returns), and return the chosen ones as a plain array. When exactly `min` can be chosen, they are all returned without asking. Further arguments are ignored |
| `Game.GetTurnPlayer()` | The player whose turn it is, as a player number. `[Your Turn]` is `self:GetHandlerPlayer() == Game.GetTurnPlayer()` |
| `Game.GetAttackingCharacter()` | The character making the attack in progress, or nil when there is none |
| `Game.DeclareAttack(attacker, target)` | Declare an attack on `target`, a character or a player number. A character does not have to be suspended. False when the attack is not allowed |
| `Game.SelectAndDeclareAttack(attacker, filter, canTargetPlayer[, ...])` | Ask the attacker's controller what to attack and declare it. `filter` limits the Digimon (nil allows any), and further arguments are passed to it. False when there is no legal target |
| `Game.Suspend(character)` | Suspend the character and raise the Suspended event, with the reason of the effect or procedure that is running. Returns true if it was suspended, false if it already was |
| `Game.ChangeAttackTarget(target)` | Change the target of the attack in progress to `target`, a character (suspended or not) or a player number. False when there is no attack, it is past its battle step, or `target` cannot be attacked by it |
| `Game.EnablePiercing()` | Applies <Piercing> to the attack in progress; false when there is none or it was already applied |
| `Game.GainMemory(player, amount[, reason])` | `player` gains `amount` memory (from their own perspective); a negative amount is memory lost. Returns how much it changed. `reason` is accepted but not used yet |
| `Game.PlayCards(cards, player[, location[, cost]])` | `player` plays a CardGroup (or one card) from wherever it is, through the normal play (interrupts, `[On Play]`). `cost` replaces the play cost: `0` plays it for free. Returns how many were played |
| `card:RegisterAbility(ability)` | Register an ability made with `Ability.Create` on the card (also on a character, and `Game.RegisterAbility` for a player's) |
| `card:GetOptionColour()`, `card:GetSetId()`, `card:GetUseCost()` | The colour flags an Option needs the player to control to be Used (0 if not an Option), the set number such as `"ST1-03"` (the key of the card's `CardScripts` table), and the Use cost (nil if none) |
| `character:IsColour(colour)`, `character:IsLevel(level)`, `character:IsName(cardName)` | Query a character. `IsColour` accepts a mask and is true for at least one of its colours (`COLOUR_RED \| COLOUR_YELLOW` is red or yellow), as on a card |
| `character:IsLevelOrLower(level)`, `card:IsLevelOrLower(level)` | Whether the level is the level or lower (false with no level) |
| `character:IsDigimon()`, `character:IsTamer()` | Whether the character is a Digimon, or a Tamer |
| `character:Link(card)` | Link `card` to the character, as a Link Procedure's operation does. Only moves the card. False if the character cannot have links or the move is refused |
| `character:CanDeclareAttack()` | Whether the character can declare an attack at all, whatever the target |
| `character:CanAttackPlayer()`, `character:CanAttackTarget(target)` | Whether it can declare an attack on the opposing player, or on `target`, under the normal attack rules and applied effects. An unsuspended `target` needs an effect that allows it |

### Ability fields and properties

Each `Ability.Create` / `Ability.Register` table field has a getter and a setter on the ability id. Delegates (Lua functions) can be set, but not read back.

| Table field | Getter | Setter | Value |
|---|---|---|---|
| `source` | `GetSource()` | (at creation only) | Card, character or player |
| (from the source) | `GetOriginalSource()` | (none) | Card |
| `handler` | `GetHandler()` | (at registration only) | Card, character or player |
| `type` | `GetType()` | `SetType(t)` | `ABILITY_TYPE_*` |
| `modifier` | `GetModifier()` | `SetModifier(m)` | `ABILITY_MODIFIER_*` flags |
| `location` | `GetLocation()` | `SetLocation(l)` | `LOCATION_*` flags |
| `effect` | `GetEffect()` | `SetEffect(e)` | `EFFECT_*` |
| `trigger` | `GetTrigger()` | `SetTrigger(t)` | `TRIGGER_*` |
| `reset`, `reset_countdown` | `GetReset()`, `GetResetCountdown()` | `SetReset(r[, countdown])` | `RESET_*` flags; countdown defaults to 0 |
| `keyword` | `GetKeyword()` | `SetKeyword(k)` | `KEYWORD_*` |
| `keyword_action` | `GetKeywordAction()` | `SetKeywordAction(k)` | `KEYWORD_ACTION_*` flags |
| `timing` | `GetTiming()` | `SetTiming(t)` | `TIMING_*` |
| `reason_modifier` | `GetReasonModifier()` | `SetReasonModifier(r)` | `REASON_*` flags |
| `effect_icon` | `GetEffectIcon()` | `SetEffectIcon(i)` | `EFFECT_ICON_*` flags |
| `properties` | `GetProperties()` | `SetProperties(p)` | `ABILITY_PROPERTY_*` flags |
| `description` | `GetDescription()` | `SetDescription(d)` | `{ set_id = "BT1-001", value = 1 }`, or nil |
| `count_limit` | `GetCountLimit()` | `SetCountLimit(c)` | `{ count = 1, group = 0, reset = COUNT_RESET_TURN, set_id = nil }`, or nil. Only `count` is required; a `set_id` makes the count shared across the game |
| `targetRange` | `GetTargetRange()` | `SetTargetRange(r)` | `{ ownLocation, opponentLocation }` |
| `label` | `GetLabel()` | `SetLabel(n)` | A number the script keeps; the engine never reads it |
| `value`, `target`, `activation`, `condition`, `mandatory_when`, `operation` | (none) | `SetValue(f)`, `SetTarget(f)`, `SetActivation(f)`, `SetCondition(f)`, `SetMandatoryWhen(f)`, `SetOperation(f)` | Lua functions |

Cards, characters and abilities appear in Lua as ID objects. Methods are called on them with `:` (for example `target:IsColour(COLOUR_RED)`).

## Using the host from an app

An app (the server, the client or the Tester Console App) uses `ILuaInterpreter`. Resolve one **per game**, from that game's DI scope; the scope owns the Lua state, so two games never share one.

```csharp
var services = new ServiceCollection();
services.RegisterPuzzleHandler();                                      // DCLib.Core.Rules
services.RegisterPublicApiServices();                                  // DCLib.Core.Rules
services.AddDcLibLuaHost();
services.AddSingleton<IGameMessageService, ConsoleGameMessageService>();   // how the game asks players to choose
services.AddSingleton<ILuaScriptSource, DirectoryScriptSource>();           // where Game.LoadScript reads scripts from
var provider = services.BuildServiceProvider();

using var game = provider.CreateScope();
var interpreter = game.ServiceProvider.GetRequiredService<ILuaInterpreter>();
await interpreter.InitialiseAsync(initialiseLuaSource, cardScriptsByNumber);

var puzzle = game.ServiceProvider.GetRequiredService<IPuzzleHandler>();
var cardId = puzzle.AddCardToLocation(player, card, Location.Hand);
await interpreter.RegisterCardAbilitiesAsync(cardId, card.SetId);   // false if the card has no script
```

`InitialiseAsync` runs once per interpreter and loads every script it is given; `RegisterCardAbilitiesAsync` is called for each card as it enters the game. The host never reads files itself: the app supplies `ILuaScriptSource`, and passes the `Initialise.lua` and card script text in.

## Loading other scripts

`Initialise.lua` runs first and can call `Game.LoadScript("Utility.lua")` for the scripts it needs, and any loaded script can load more. The host
implements `ILuaScriptSource` (an async `ReadAsync(name)`) and registers it next to `AddDcLibLuaHost`; it decides where a name is found
(by convention, beside `Initialise.lua`). Names are relative with forward slashes: rooted paths, `..` and backslashes are rejected. A missing
script throws `LuaScriptNotFoundException`. Scripts run through NuLua's async API, so `Game.LoadScript` can be called from a script body or an
`operation`, but not from `value`, `target` or `condition`, which the engine calls synchronously.

## Layout

| Folder | Contents |
|---|---|
| `DcLibScriptRuntime.cs` | Entry point: load scripts, register a card's abilities |
| `Builder/` | Builds the Lua state: tables, functions and scripts, in order |
| `Card/`, `Ability/`, `Character/`, `Game/` | Small table registration classes; function implementations are split into type-based subfolders such as `Properties/`, `Actions/`, `Conditions/` and `Fields/` |
| `Converters/` | Convert between Lua values and engine types, and read function arguments |

## Adding a Lua function

1. Write a class implementing `ILuaFunction<TRequest>`: a request record decoded from the Lua arguments, and a `Handle` method that calls an engine service.
2. Put the implementation in a type-based subfolder of its table folder (`Properties/`, `Actions/`, `Conditions/`, `Fields/`, or another fitting category).
3. Add it to the table in the matching `Register...Table` method.
4. Register the class in that table folder's `ServiceCollectionExtensions`.

## Tests

`DCLib.Effects.LuaHost.UnitTests` loads real `.lua` scripts (ST1-03 Agumon) and drives them through `PuzzleHandler`.