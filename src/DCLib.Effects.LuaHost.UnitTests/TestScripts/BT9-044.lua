--  BT9-044 Magnamon (X Antibody)
-- Local Constants here are simply for testing purposes, and are mocking a value to be used in the Tests.
-- Constants should be replaced to match the Database values when used in the actual client.
local NAME_X_ANTIBODY = 101
local NAME_MAGNAMON = 103

local DESC_REDIRECTATTACK = 5
local DESC_PREVENTDELETION = 6

local s, id = GetId()
function s.initial_function(card)
    -- Digivolution Requirement
    Digivolve.Register({
        card = card,
        colour = COLOUR_YELLOW | COLOUR_BLUE, -- Either Blue or Yellow
        level = 5,
        cost = 3,
    })
    
    -- Special Digivolution Requirement
    Digivolve.Register({
        card = card,
        filter = s.is_magnamon,
        cost = 4
    })
    
    -- Redirect attack.
    -- TODO:
    
    -- Interrupt Deletion
    Ability.Register({
        source = card,
        handler = card,
        desc = DESC_PREVENTDELETION,
        type = ABILITY_TYPE_IMMEDIATE,
        modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_OPTIONAL,
        location = LOCATION_BATTLE_AREA,
        timing = TIMING_ALLTURNS,
        trigger = TRIGGER_DELETE,
        operation = s.interrupt_operation
    })
end
function s.is_magnamon(card)
    return card:IsName(NAME_MAGNAMON) -- Replace 100 with the actual ID for Magnamon
end

function s.interrupt_operation(self, player, tgcd, tgch, tgplayer, reasonAbility, reason, reasonPlayer)
    -- By placing this card as the top card to security.
    local handler = self:GetHandler()
    local topcard = handler:GetTopCard()
    if Game.AddSecurity(topcard, player, REASON_EFFECT) then
        -- Prevent deletion of this Character.
        Game.PreventDeletion(handler, REASON_EFFECT)
    end
end