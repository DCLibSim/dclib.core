-- BDNA-001 (sample Blast DNA Digivolution card for Unit Testing)
-- Rules text: [Counter] Blast DNA Digivolve: Red Lv.3 + Blue Lv.3. One is a character on the field, and the other is a card in the hand.
if not BlastDnaDigivolve then Game.LoadScript("BlastDnaDigivolve.lua") end

local s, id = GetId()
function s.initial_function(card)
    -- The card's DNA Digivolution requirement, in the order the colours are printed on it, left to right.
    -- (The same table is what DnaDigivolve.Register takes for the card's normal DNA Digivolution.)
    local dnaRequirements = {
        { colour = COLOUR_RED, level = 3 },
        { colour = COLOUR_BLUE, level = 3 },
    }
    BlastDnaDigivolve.Register({
        card = card,
        requirements = dnaRequirements,
    })
end
