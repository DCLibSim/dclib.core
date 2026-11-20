-- Digivolve.lua: the Digivolve utility table, loaded by Initialise.lua with Game.LoadScript.
-- It only reads the shared constants (ABILITY_TYPE_*, TRIGGER_*, REASON_*, LOCATION_*, ...) when Digivolve.Register runs, after Initialise.lua has finished.

Digivolve = {}

-- The default Digivolve operation, in two steps:
--   1. The Procedure's card (its handler) goes on top of the chosen character.
--   2. The player draws a card. A refused move stops here, so there is no draw.
-- Returns 1 when the card was added, which makes the engine raise the Digivolved trigger event, and 0 when the move was refused.
Digivolve.Operation = function(self, player, _, characters)
    local character = characters[1]
    if not (character and character:Digivolve(self:GetHandler())) then return 0 end
    Game.DrawCards(player, 1)
    return 1
end

--Register Normal Digivolution only, other types of Digivolution should have their own tables.
Digivolve.Register = function(spec)
    local function requirements(self, _, character)
        if spec.filter and spec.filter(character) then return true end
        if spec.colour and spec.level then return character:IsColour(spec.colour) and character:IsLevel(spec.level) end
        return false
    end
    return Ability.Register({
        source = spec.card,
        handler = spec.card,
        type = ABILITY_TYPE_PROCEDURE,
        modifier = ABILITY_MODIFIER_RULE,
        location = LOCATION_HAND,
        trigger = TRIGGER_DIGIVOLVED,
        reason_modifier = REASON_NORMAL_DIGIVOLVE,
        target = requirements,
        value = spec.cost,
        operation = spec.operation or Digivolve.Operation
    })
end
