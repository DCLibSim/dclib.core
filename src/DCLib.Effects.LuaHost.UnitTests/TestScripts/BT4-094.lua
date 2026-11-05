-- BT4-094 Tai Kamiya (Tamer)
-- Local Constants here are simply for testing purposes, and are mocking a value to be used in the Tests.
-- Constants should be replaced to match the Database values when used in the actual client.
-- Rules text:
--   Effect
--     While you have 3 or fewer security cards, all of your Digimon get +1000 DP.
--     When an opponent's Digimon is deleted by dropping to 0 DP, you may suspend this Tamer to gain 1 memory.
--   Security effect
--     Play this card without paying the cost.
local DESC_DPBOOST = 10
local DESC_GAINMEMORY = 11
local DESC_SECURITY = 12
local s, id = GetId()
function s.initial_function(card)
    -- TODO: While you have 3 or fewer security cards, all of your Digimon get +1000 DP.
    -- TODO: Security effect: play this card without paying the cost.

    -- When an opponent's Digimon is deleted by dropping to 0 DP, you may suspend this Tamer to gain 1 memory.
    Ability.Register({
        source = card,
        handler = card,
        desc = DESC_GAINMEMORY,
        type = ABILITY_TYPE_TRIGGERED,
        modifier = ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_CHARACTER,
        location = LOCATION_BATTLE_AREA,
        timing = TIMING_ALLTURNS,
        trigger = TRIGGER_DELETE,
        condition = s.opponent_digimon_deleted,
        operation = s.gainmemory_operation
    })
end

function s.is_opponents_digimon(character, player)
    return character:GetController() ~= player
end

function s.opponent_digimon_deleted(self, player, tgcd, tgch, tgplayer, trigger, reasonAbility, reasonPlayer)
    -- Dropping to 0 DP is a rules deletion, so no ability caused it.
    if reasonAbility ~= nil then
        return false
    end
    -- tgch is a CharacterGroup of the Digimon being deleted. At least one must be the opponent's.
    return tgch:IsExists(s.is_opponents_digimon, 1, nil, player)
end

function s.gainmemory_operation(self, player, tgcd, tgch, tgplayer, reasonAbility, reasonPlayer)
    -- TODO: Suspend this Tamer as the cost.
    Game.GainMemory(player, 1, REASON_EFFECT)
end
