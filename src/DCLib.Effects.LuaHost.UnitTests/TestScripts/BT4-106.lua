-- BT4-106 (Option) Purge Shine
-- Local Constants here are simply for testing purposes, and are mocking a value to be used in the Tests.
-- Constants should be replaced to match the Database values when used in the actual client.
-- Rules text:
--   [Main] All of your opponent's Digimon get -3000 DP for the turn.
local DESC_MAIN = 20
local s, id = GetId()
function s.initial_function(card)
    Ability.Register({
        source = card,
        handler = card,
        desc = DESC_MAIN,
        type = ABILITY_TYPE_PROCEDURE,
        location = LOCATION_HAND,
        timing = TIMING_MAIN,
        operation = s.main_operation,
        value = 4
    })
end

function s.main_operation(self, player, tgcd, tgch, tgplayer, reasonAbility, reason, reasonPlayer)
    -- A Field effect that lasts until the end of the turn, on every Digimon the opponent controls.
    Ability.Register({
        source = self:GetHandler(),
        handler = player,
        type = ABILITY_TYPE_CONTINUOUS,
        modifier = ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_GRANTED,
        effect = EFFECT_UPDATE_DP,
        targetRange = {0, LOCATION_BATTLE_AREA},
        value = -3000,
        reset = RESET_END_OF_TURN,
    })
end
