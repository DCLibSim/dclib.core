-- SP-002 (test fixture, not a real card): a card that mentions [Omnimon] in its text.
-- The same property as SP-001 (in_text) with a different value, registered in the same main table (CardScripts) under its own card number.
local s, id = GetId()
function s.initial_function(card)
end

s.in_text = { "Omnimon" }

CardScripts = CardScripts or {}
CardScripts[id] = s
