-- DNA-001 (sample DNA Digivolution card for Unit Testing)
-- Rules text: DNA Digivolve: Red Lv.3 + Blue Lv.3, cost 0.
local s, id = GetId()
function s.initial_function(card)
    DnaDigivolve.Register({
        card = card,
        cost = 0,
        -- In the order the colours are printed on the card, left to right.
        requirements = {
            { colour = COLOUR_RED, level = 3 },
            { colour = COLOUR_BLUE, level = 3 },
        },
    })
end
