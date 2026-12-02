-- CardMethods.lua: card methods that are written in Lua on top of what the engine exposes.
-- The engine hands over plain data (here the card's list of trait numbers) and the script asks its own questions of it.
-- Loaded by Initialise.lua, so every card script can call them.

-- Whether the card has the trait (the trait is its number).
function Card.HasTrait(card, trait)
    for _, owned in ipairs(card:GetTraits()) do
        if owned == trait then
            return true
        end
    end
    return false
end
