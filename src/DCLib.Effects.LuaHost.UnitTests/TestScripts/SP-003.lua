-- SP-003 (test fixture, not a real card): checks the in_text property of other cards' scripts by card number.
-- Rules text (invented for the test):
--   [Main] Check which of the listed cards mention which Digimon in their text, and record each match as a flag on this card.
-- The check is done inside the operation, when every script has long finished loading. It must not be done while this script loads, because the
-- scripts that it looks at may not have registered themselves yet. A card number that was never registered (SP-404), or a script that never
-- declared in_text, matches nothing and is not an error.
-- The flag groups are local constants for testing: the test reads the same groups from the engine.
local CHECKS = {
    { group = 1, number = "SP-001", name = "Greymon" },
    { group = 2, number = "SP-001", name = "Garurumon" },
    { group = 3, number = "SP-001", name = "Omnimon" },
    { group = 4, number = "SP-002", name = "Omnimon" },
    { group = 5, number = "SP-002", name = "Greymon" },
    { group = 6, number = "SP-404", name = "Greymon" },
}
if not Util then Game.LoadScript("Utility.lua") end
local DESC_MAIN = 1
local s, id = GetId()
function s.initial_function(card)
    Ability.Register({
        source = card,
        handler = card,
        desc = DESC_MAIN,
        type = ABILITY_TYPE_MANUAL,
        modifier = ABILITY_MODIFIER_CHARACTER,
        location = LOCATION_BATTLE_AREA,
        operation = function(self, player)
            for _, check in ipairs(CHECKS) do
                if Util.InTextContains(check.number, check.name) then
                    card:RegisterFlag(check.group)
                end
            end
        end
    })
end
