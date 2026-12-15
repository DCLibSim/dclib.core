-- BT12-100 (Option) Final Xros Blade
-- Local Constants here are simply for testing purposes, and are mocking a value to be used in the Tests.
-- Constants should be replaced to match the Database values when used in the actual client.
-- Rules text:
--   [Main] Delete 1 of your opponent's Digimon. Then, you may unsuspend 1 of your [Shoutmon X7: Superior Mode]
--          cards and attack a player with it.
--   [Security] Delete 1 of your opponent's Digimon.
local NAME_SHOUTMON_X7 = 120
local DESC_MAIN = 30
local DESC_SECURITY = 31
local PLAY_COST = 9
local s, id = GetId()
function s.initial_function(card)
    -- [Main]: an Option's Main effect is a procedure. Using it needs no target: the only requirement is a Red Digimon,
    -- and the Digimon to delete is chosen inside the operation.
    Ability.Register({
        source = card,
        handler = card,
        desc = DESC_MAIN,
        type = ABILITY_TYPE_PROCEDURE,
        modifier = ABILITY_MODIFIER_RULE,
        location = LOCATION_HAND,
        timing = TIMING_MAIN,
        condition = s.has_red_digimon,
        value = PLAY_COST,
        operation = s.main_operation
    })

    -- [Security]
    Ability.Register({
        source = card,
        handler = card,
        desc = DESC_SECURITY,
        type = ABILITY_TYPE_SECURITY,
        modifier = ABILITY_MODIFIER_RULE,
        location = LOCATION_SECURITY,
        operation = s.security_operation
    })
end

function s.is_red_digimon(character)
    -- TODO: Only Digimon, not Tamers, once a Digimon check exists on Character.
    return character:IsColour(COLOUR_RED)
end

function s.has_red_digimon(self, player, tgcd, tgch, tgplayer, reasonAbility, reason, reasonPlayer)
    -- You must control a Red Digimon to use this Option.
    return Game.IsExistingMatchingCharacter(s.is_red_digimon, player, LOCATION_BATTLE_AREA, 0, 1, nil)
end

function s.is_opponents_character(character)
    return true -- Only the opponent's Battle Area is offered, see SelectMatchingCharacter below.
end

function s.is_shoutmon(character)
    return character:IsName(NAME_SHOUTMON_X7)
end

function s.main_operation(self, player, tgcd, tgch, tgplayer, reasonAbility, reason, reasonPlayer)
    -- Delete 1 of your opponent's Digimon, chosen now.
    local target = Game.SelectMatchingCharacter(player, s.is_opponents_character, player, 0, LOCATION_BATTLE_AREA, 1, 1, nil)
    Game.Delete(target, REASON_EFFECT)
    -- Then, you may unsuspend 1 of your [Shoutmon X7: Superior Mode] and attack a player with it.
    -- This is only offered once the deletion above has fully resolved, including any interrupt such as Magnamon's.
    local shoutmon = Game.SelectMatchingCharacter(player, s.is_shoutmon, player, LOCATION_BATTLE_AREA, 0, 0, 1, nil)
    -- TODO: Unsuspend the chosen Digimon and attack a player with it.
end

function s.security_operation(self, player, tgcd, tgch, tgplayer, reasonAbility, reason, reasonPlayer)
    local target = Game.SelectMatchingCharacter(player, nil, player, 0, LOCATION_BATTLE_AREA, 1, 1, nil)
    Game.Delete(target, REASON_EFFECT)
end
