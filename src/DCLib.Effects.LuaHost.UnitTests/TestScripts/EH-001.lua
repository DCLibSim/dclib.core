-- EH-001 (sample Event Hook card for Unit Testing)
-- Rules text: (none printed) Whenever a Digimon is deleted, record "a Digimon was deleted this turn" for this card's controller until the end of the turn.
--   Other abilities read it with Game.GetFlag(player, FLAG_DIGIMON_DELETED) > 0, as in "If a Digimon was deleted this turn, ...".
--
-- An Event Hook is mandatory, takes no player input, runs the moment its trigger event occurs, and is only meant to register flags, not to change the game.
-- The flag is registered on the controller (a player number), so it does not matter which Digimon was deleted, or whose.
-- Local constants here are simply for testing purposes: the test reads the same flag group (1) from the engine.
local FLAG_DIGIMON_DELETED = 1
local s, id = GetId()
function s.initial_function(card)
    Ability.Register({
        source = card,
        handler = card,
        type = ABILITY_TYPE_EVENTHOOK,
        -- Field: hear every deletion, not only this card's own.
        modifier = ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD,
        location = LOCATION_BATTLE_AREA,
        trigger = TRIGGER_DELETE,
        operation = s.register_flag
    })
end

function s.register_flag(self, player, tgcd, tgch, tgplayer, reasonAbility, reasonPlayer)
    Game.RegisterFlag(player, FLAG_DIGIMON_DELETED, RESET_END_OF_TURN)
end
