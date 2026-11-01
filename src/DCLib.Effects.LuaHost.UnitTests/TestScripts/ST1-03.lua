-- ST1-03 Agumon (example card script)
-- Rules text: [Continuous] This Digimon gets +1000 DP.
--
-- Loaded by DCLibScriptRuntime.LoadScriptsAsync. Nothing is registered at load time;
-- the function below runs once per card instance, from RegisterCardAbilitiesAsync.
--
-- Constants are flat integer globals generated from the C# enums:
--   ABILITY_TYPE_*  ABILITY_MODIFIER_*  EFFECT_*  LOCATION_*  EVENT_*  REASON_*
-- e.g. BattleArea -> LOCATION_BATTLE_AREA, UpdateDp -> EFFECT_UPDATE_DP.
local setId, id = GetId()
Card.Define(setId, function(card)
    -- Use Digivolve Registration Utility Function
    -- Colour
    Digivolve.Register({
        card = card,
        colour = COLOUR_RED,
        level = 2,
        cost = 0,
    })
    Ability.Register({
        source = card,
        handler = card,
        type     = ABILITY_TYPE_CONTINUOUS,
        modifier = ABILITY_MODIFIER_INHERITED,   -- a printed ability on the Digimon card itself
        location = LOCATION_BATTLE_AREA,
        effect   = EFFECT_UPDATE_DP,
        timing   = TIMING_YOURTURN,
    
        -- No `target`: a Continuous ability targets its own handler unless the Field modifier is set.
    
        -- The amount added by UpdateDp. A plain number is enough for a fixed amount...
        value    = 1000,
        -- ...or pass a function when it depends on the board, e.g. +1000 per link:
        -- value = function(self, card, character, player, ability, reason) ... end   (needs future Public API queries)
    })
end)

-- Field effects opt out of the default and say who they affect, e.g.
-- "[Continuous] Your other Digimon get +1000 DP". Everything is an integer, so flags combine with bit32.bor
-- (Lua 5.2 has no | operator):
--
--   Ability.Register({
--     type     = ABILITY_TYPE_CONTINUOUS,
--     modifier = bit32.bor(ABILITY_MODIFIER_CHARACTER, ABILITY_MODIFIER_FIELD),
--     location = LOCATION_BATTLE_AREA,
--     effect   = EFFECT_UPDATE_DP,
--     target   = function(self, card, character, player, ability)
--       return character ~= nil and not Util.IsHandler(self, card, character)   -- plus a controller check
--     end,
--     value    = 1000,
--   })

-- Triggered abilities take `event` as one code or a list (not bit32.bor). A custom event is EVENT_CUSTOM plus any
-- integer, e.g. the card's own id, and is matched by its exact code, never by flag:
--
--   Ability.Register({
--     type     = ABILITY_TYPE_TRIGGERED,
--     modifier = ABILITY_MODIFIER_CHARACTER,
--     location = LOCATION_BATTLE_AREA,
--     event    = { EVENT_DELETED, EVENT_CUSTOM + 1234 },
--     operation = function(...) return 0 end,
--   })
--
-- Raising EVENT_CUSTOM + 1234 from another script needs the future Public API (not built yet), and the custom
-- code only registers once Ability holds a set of event codes (see ToTriggerEvent in DCLibScriptRuntime).

-- After registration, change one property at a time (like YGOPro's e:SetValue). Register returns the ability id:
--
--   local id = Ability.Register({ ... })
--   Ability.SetValue(id, 2000)
--   Ability.SetLocation(id, bit32.bor(LOCATION_BATTLE_AREA, LOCATION_BREEDING_AREA))
--
-- Available: SetType, SetModifier, SetLocation, SetEffect, SetEvent, SetCondition, SetTarget, SetValue, SetOperation.