-- BT10-093 Yuu Amano (Tamer, cost 3). Test script for the cost-reduction scenarios.
-- [Your Turn][Once Per Turn] When you would play a level 4+ Digimon with the [Bagra Army] trait, by placing up to 3 purple Digimon cards from
-- under your Tamers into its digivolution cards, reduce its memory cost by 2 for each card placed.
-- (The [All Turns] "purple card placed under this Tamer: draw 1, memory +1" ability is not part of these scenarios.)
--
-- PROPOSED API (does not exist yet, edit when the real names are decided):
--   ABILITY_MODIFIER_PRECHECK, Ability.Register field mandatory_when, Game.ReducePaidCost(trigger, amount),
--   Util.GetTamerDigivolutionCards(player) -> CardGroup, Util.AddDigivolutionCards(character, group),
--   Game.CanPayCost(player, cost), Game.GetReducedPaidCost(trigger).
if not DigiXros then Game.LoadScript("DigiXros.lua") end

local NAME_BAGRAMON = 7906
local NAME_DARKKNIGHTMON = 7907
local TRAIT_BAGRA_ARMY = 901
local PER_CARD = 2
local MAXIMUM_CARDS = 3

local s, id = GetId()
function s.initial_function(card)
    Ability.Register({
        source = card,
        handler = card,
        type = ABILITY_TYPE_IMMEDIATE,
        modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_PRECHECK,
        location = LOCATION_BATTLE_AREA,
        timing = TIMING_YOURTURN,
        trigger = TRIGGER_PLAYED,
        condition = s.condition,
        value = s.value,
        mandatory_when = s.mandatory_when,
        operation = s.operation
    })
end

function s.condition(self, player, tgcd)
    -- This is an invalid condiion, the real script should check the condition against each and every card in tgcd, and check that one of them is true.
    local played = tgcd[1]
    return played ~= nil and played:IsTrait(TRAIT_BAGRA_ARMY) and played:GetLevel() >= 4
end

-- Purple Digimon under the Tamers. Bagramon and DarkKnightmon are kept for DigiXros, so they are not "extra" cards for this ability.
function s.extra_cards(player)
    return Util.GetTamerDigivolutionCards(player):Filter(function(c)
        return c:IsColour(COLOUR_PURPLE) and not c:IsName(NAME_BAGRAMON) and not c:IsName(NAME_DARKKNIGHTMON)
    end)
end

function s.value(self, tgcd, tgch, tgplayer)
    local count = math.min(MAXIMUM_CARDS, s.extra_cards(self:GetHandlerPlayer()):GetCount())
    return count * PER_CARD
end

-- Mandatory when the card is worth reducing and could still not be paid for with the reductions made so far in the played window.
function s.mandatory_when(self, player, tgcd)
    return s.value(self) > 0 and Util.IsPlayCostStillTooHigh(player, tgcd[1], TRIGGER_PLAYED)
end

-- The cards go under the character being played (tgch[1]), not the card in hand, because only a character can have cards placed under it.
function s.operation(self, player, tgcd, tgch)
    local cards = s.extra_cards(player)
    local count = math.min(MAXIMUM_CARDS, cards:GetCount())
    if count <= 0 then
        return
    end
    -- All of the reduction is mandatory, so the player must take exactly `count` cards, and is only asked when there are more extra cards than that.
    Util.AddDigivolutionCards(tgch[1], Game.SelectCards(player, cards, count, count))
    Game.ReducePaidCost(TRIGGER_PLAYED, count * PER_CARD)
end