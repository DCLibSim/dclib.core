-- BT9-016 WarGreymon (X Antibody)
-- Local Constants here are simply for testing purposes, and are mocking a value to be used in the Tests.
-- Constants should be replaced to match the Database values when used in the actual client.
local NAME_WARGREYMON = 100
local NAME_X_ANTIBODY = 101
local DESC_GAINMEMORY = 1
local DESC_DELETEDIGIMON = 2
local s, id = GetId()
function s.initial_function(card)
    -- Use Digivolve Registration Utility Function
    -- Basic Digivolution Requirement
    Digivolve.Register({
        card = card,
        colour = COLOUR_RED,
        level = 5,
        cost = 4,
    })
    
    -- Special Digivolution Requirement
    Digivolve.Register({
        card = card,
        filter = s.is_wargreymon,
        cost = 1,
    })
    
    -- Gain 1 memory each time a security card(s) is removed from the security stack.
    Ability.Register({
        source = card,
        handler = card,
        desc = DESC_GAINMEMORY,
        type = ABILITY_TYPE_TRIGGERED,
        modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD,
        location = LOCATION_BATTLE_AREA,
        timing = TIMING_ALLTURNS,
        trigger = TRIGGER_SECURITYREMOVED,
        operation = s.gainmemory_operation
    })
    
    -- Delete a Digimon at the End of its own Attack.
    Ability.Register({
        source = card,
        handler = card,
        desc = DESC_DELETEDIGIMON,
        type = ABILITY_TYPE_TRIGGERED,
        modifier = ABILITY_MODIFIER_CHARACTER,
        location = LOCATION_BATTLE_AREA,
        timing = TIMING_ENDOFATTACK,
        trigger = TRIGGER_ENDOFATTACK,
        activation = s.activation_condition,
        operation = s.deletedigimon_operation
    })
end

function s.is_wargreymon(card)
    return card:IsName(NAME_WARGREYMON)
end

function s.gainmemory_operation(self, player, tgcd, tgch, tgplayer, reasonAbility, reason, reasonPlayer)
    Game.GainMemory(player, 1, REASON_EFFECT)
end

function s.is_wargreymon_orxantibody(card)
    return card:IsName(NAME_WARGREYMON) or card:IsName(NAME_X_ANTIBODY)
end

function s.activation_condition(self, player, tgcd, tgch, tgplayer, reasonAbility, reason, reasonPlayer)
    local handler=self:GetHandler()
    local digivolutioncards = handler:GetDigivolutionCards()
    return digivolutioncards:IsExists(s.is_wargreymon_orxantibody, 1, nil)
end

function s.less_than_dp(character, dp)
    return character:GetDP() <= dp
end

function s.deletedigimon_operation(self, player, tgcd, tgch, tgplayer, reasonAbility, reason, reasonPlayer)
    local handler=self:GetHandler()
    local handlerDP = handler:GetDP()
    local target = Game.SelectMatchingCharacter(player, s.less_than_dp, player, LOCATION_BATTLE_AREA, LOCATION_BATTLE_AREA, 1, 1, nil, handlerDP)
    Game.Delete(target, REASON_EFFECT)
end