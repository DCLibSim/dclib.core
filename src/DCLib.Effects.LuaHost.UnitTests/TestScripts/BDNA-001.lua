-- BDNA-001 (sample DNA Digivolution card with a Blast DNA Digivolution, for Unit Testing)
-- Rules text:
--   DNA Digivolve: Red Lv.3 + Blue Lv.3, cost 0.
--   [Counter] Blast DNA Digivolve: Red Lv.3 + Blue Lv.3. One is a character on the field, and the other is a card in the hand.
if not BlastDnaDigivolve then Game.LoadScript("BlastDnaDigivolve.lua") end

local s, id = GetId()
function s.initial_function(card)
    -- The card's DNA Digivolution requirement, in the order the colours are printed on it, left to right.
    -- Both of the card's ways to DNA Digivolve are built on it.
    local dnaRequirements = {
        { colour = COLOUR_RED, level = 3 },
        { colour = COLOUR_BLUE, level = 3 },
    }
    -- DNA Digivolution: the Procedure, from the hand, with two characters on the field.
    DnaDigivolve.Register({
        card = card,
        cost = 0,
        requirements = dnaRequirements,
    })
    -- Blast DNA Digivolution: the [Counter] effect, with a character on the field and a card in the hand.
    -- It performs the DNA Digivolution Procedure above, so its cost is that Procedure's.
    BlastDnaDigivolve.Register({
        card = card,
        requirements = dnaRequirements,
    })
end
