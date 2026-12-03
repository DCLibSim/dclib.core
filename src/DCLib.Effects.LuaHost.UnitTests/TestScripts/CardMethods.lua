-- CardMethods.lua: card methods that are written in Lua on top of what the engine exposes.
-- The engine hands over plain data and the script asks its own questions of it.
-- Loaded by Initialise.lua, so every card script can call them.
-- (Card:IsTrait is not here: the interpreter registers it itself, on top of the public service's GetTraits.)

-- Whether the card has a DigiXros. DigiXros is not an effect, but it is treated as an effect keyword (KEYWORD_ACTION_DIGIXROS),
-- which DigiXros.Register sets on the ability it registers, so this only asks which of the card's abilities perform it.
function Card.HasDigiXros(card)
    return #Game.GetAbilitiesForHandlerWithKeywordAction(card, KEYWORD_ACTION_DIGIXROS) > 0
end
