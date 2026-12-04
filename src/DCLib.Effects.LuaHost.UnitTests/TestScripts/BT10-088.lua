-- BT10-088 Kiriha Aonuma (Tamer, cost 4). Test script for the cost-reduction scenarios.
-- [Your Turn] When you would play a Digimon with DigiXros requirements, by suspending this Tamer, you may use cards from under your Tamers
-- for the DigiXros. It reduces nothing itself, so its value is 0. ([Start of Your Turn] "memory 2 or less: set to 3" is not part of these scenarios.)
if not DigiXros then Game.LoadScript("DigiXros.lua") end

local s, id = GetId()
function s.initial_function(card)
    Ability.Register({
        source = card,
        handler = card,
        type = ABILITY_TYPE_IMMEDIATE,
        modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_PRECHECK,
        location = LOCATION_BATTLE_AREA,
        timing = TIMING_YOURTURN,
        trigger = TRIGGER_PLAYED,
        condition = s.condition,
        value = function() return 0 end,
        -- Mandatory when the played card cannot be paid for without the cards under the Tamers: the DigiXros reduction it enables is needed.
        mandatory_when = function(self, player, tgcd) return s.needed(self, player, tgcd[1]) end,
        operation = s.operation
    })
end

function s.condition(self, player, tgcd)
    -- This is an invalid condiion, the real script should check the condition against each and every card in tgcd, and check that one of them is true.
    return tgcd[1] ~= nil and tgcd[1]:HasDigiXros()
end

function s.needed(self, player, played)
    -- Kiriha reduces nothing itself, so it is needed only when the played card's DigiXros could not make the cost payable without the cards under the Tamers.
    return DigiXros.AreTamerCardsNeeded(player, played, TRIGGER_PLAYED)
end

function s.operation(self, player, tgcd)
    Game.Suspend(self:GetHandler())
    DigiXros.AllowTamerCards(tgcd[1])
end