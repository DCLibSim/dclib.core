-- EH-001 (sample Event Hook card for Unit Testing)
-- Rules text:
--   (Event Hook, no printed text) Whenever a Digimon is deleted, record that it happened until the end of the turn.
--   [Main] If a Digimon was deleted this turn, (no further effect: this sample only has to become available).
--
-- An Event Hook is mandatory, takes no player input, runs the moment its trigger event occurs, and is only meant to register flags, not to change the game.
-- A flag is registered on a handler, and read from the same one:
--   a player:     Game.RegisterFlag(player, group, reset)   Game.GetFlag(player, group)
--   a card:       card:RegisterFlag(group, reset)           card:GetFlag(group)
--   a character:  character:RegisterFlag(group, reset)      character:GetFlag(group)
-- This hook registers one on each, so the test covers all three. Local constants here are simply for testing purposes: the test reads the same groups from the engine.
local FLAG_PLAYER = 1
local FLAG_CARD = 2
local FLAG_CHARACTER = 3
local s, id = GetId()
function s.initial_function(card)
    -- Hear every deletion, not only this card's own (the Field modifier), and remember it until the end of the turn.
    Ability.Register({
        source = card,
        handler = card,
        type = ABILITY_TYPE_EVENTHOOK,
        modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD,
        location = LOCATION_BATTLE_AREA,
        trigger = TRIGGER_DELETE,
        operation = function(self, player)
            Game.RegisterFlag(player, FLAG_PLAYER, RESET_END_OF_TURN)
            card:RegisterFlag(FLAG_CARD, RESET_END_OF_TURN)
            -- The handler of a Character ability is the character on the field.
            self:GetHandler():RegisterFlag(FLAG_CHARACTER, RESET_END_OF_TURN)
        end
    })

    -- Only available once all three flags are set.
    Ability.Register({
        source = card,
        handler = card,
        type = ABILITY_TYPE_MANUAL,
        modifier = ABILITY_MODIFIER_CHARACTER,
        location = LOCATION_BATTLE_AREA,
        condition = function(self, player)
            return Game.GetFlag(player, FLAG_PLAYER) > 0
                and card:GetFlag(FLAG_CARD) > 0
                and self:GetHandler():GetFlag(FLAG_CHARACTER) > 0
        end,
        operation = function() end
    })
end
