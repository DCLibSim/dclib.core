-- CardMethods.lua: card methods that are written in Lua on top of what the engine exposes.
-- The engine hands over plain data and the script asks its own questions of it.
-- Loaded by Initialise.lua, so every card script can call them.
-- (Card:IsTrait is not here: the interpreter registers it itself, on top of the public service's GetTraits.)

-- Whether the card has a DigiXros (a special rule of the card that plays it at the play interrupt, as DigiXros.Register sets up).
-- The engine only lists the card's abilities and what kind each is; deciding what counts as DigiXros is up to this script.
function Card.HasDigiXros(card)
    for _, ability in ipairs(Game.GetAbilitiesForHandler(card)) do
        if (ability:GetProperties() & ABILITY_PROPERTY_SPECIAL_RULE) ~= 0 and ability:GetTrigger() == TRIGGER_PLAYING_RULE then
            return true
        end
    end
    return false
end
