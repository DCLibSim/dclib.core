-- SP-001 (test fixture, not a real card): a card that mentions [Greymon] and [Garurumon] in its text.
-- It declares a custom property on its script table, the way YGOPro does: after initial_function, as a plain Lua value. The C# engine never sees it.
-- It then registers that table in the shared main table, CardScripts, under its card number, so another script can check it by card number.
-- SP-002 declares the same property with a different value, and SP-003 checks both.
local s, id = GetId()
function s.initial_function(card)
end

s.in_text = { "Greymon", "Garurumon" }

CardScripts = CardScripts or {}
CardScripts[id] = s
