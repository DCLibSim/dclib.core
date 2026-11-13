-- initialise.lua: shared Lua-side helpers, run once before any card script.
-- Anything defined here is global to every card script, so keep it to small, side-effect-free utilities.
--
-- This is merely a sample utility script for the purpose of Unit Testing.
-- It will not include everything a proper utility script will require.

COLOUR_RED      = 0x1
COLOUR_BLUE     = 0x2
COLOUR_YELLOW   = 0x4
COLOUR_GREEN    = 0x8
COLOUR_PURPLE   = 0x10
COLOUR_BLACK    = 0x20
COLOUR_WHITE    = 0x40

TIMING_DIGIVOLVE    = 0x2
TIMING_ENDOFATTACK  = 0x4
TIMING_YOURTURN     = 0x6
TIMING_ALLTURNS     = 0x8
TIMING_MAIN         = 0xf

ABILITY_TYPE_CONTINUOUS = 1
ABILITY_TYPE_MANUAL     = 2
ABILITY_TYPE_TRIGGERED  = 3
ABILITY_TYPE_IMMEDIATE  = 4
ABILITY_TYPE_PROCEDURE  = 5
ABILITY_TYPE_COUNTER    = 6
ABILITY_TYPE_SECURITY   = 7
ABILITY_TYPE_EVENTHOOK  = 8

ABILITY_MODIFIER_OPTIONAL   = 0x1
ABILITY_MODIFIER_FIELD      = 0x2
ABILITY_MODIFIER_PLAYER     = 0x4
ABILITY_MODIFIER_CHARACTER  = 0x8
ABILITY_MODIFIER_INHERITED  = 0x10
ABILITY_MODIFIER_LINK       = 0x20
ABILITY_MODIFIER_RULE       = 0x40
ABILITY_MODIFIER_GRANTED    = 0x80

EFFECT_UPDATE_DP = 13

REASON_EFFECT = 0x1

RESET_END_OF_TURN = 0x4

LOCATION_DECK           = 0x1
LOCATION_EGGDECK        = 0x2
LOCATION_HAND           = 0x4
LOCATION_BREEDING_AREA  = 0x8
LOCATION_BATTLE_AREA    = 0x10
LOCATION_FIELD          = LOCATION_BREEDING_AREA | LOCATION_BATTLE_AREA
LOCATION_TOPCARD        = 0x20
LOCATION_DIGIVOLUTION   = 0x40
LOCATION_LINK           = 0x80
LOCATION_CHARACTER      = LOCATION_TOPCARD | LOCATION_DIGIVOLUTION | LOCATION_LINK
LOCATION_SECURITY       = 0x100
LOCATION_TRASH          = 0x200
LOCATION_ALLZONES       = LOCATION_TRASH | LOCATION_SECURITY | LOCATION_CHARACTER | LOCATION_FIELD | LOCATION_HAND | LOCATION_EGGDECK | LOCATION_DECK
LOCATION_REMOVED        = 0x400

TRIGGER_DELETE          = 0x4
TRIGGER_SECURITYREMOVED = 0x10 
TRIGGER_ENDOFATTACK     = 0x8000

-- Custom values. The engine treats any TriggerEvent with the top bit set as one opaque custom event, and any
-- applied effect at or above CUSTOM_EFFECT as one opaque custom effect. It never interprets the rest of the value,
-- and collisions between scripts are the script author's responsibility.
-- Lua integers are 64-bit, so 0x8000000000000000 is math.mininteger. That is intended: the engine reads it as unsigned.
CUSTOM_TRIGGER          = 0x8000000000000000
CUSTOM_EFFECT           = 1 << 24

Digivolve = {}
Digivolve.Register = function(spec)
    local function requirements(self, _, character)
        if spec.filter and spec.filter(character) then return true end
        if spec.colour and spec.level then return character:IsColour(spec.colour) and character:IsLevel(spec.level) end
        return false
    end
    return Ability.Register({
        source = spec.card,
        handler = spec.card,
        type = ABILITY_TYPE_PROCEDURE,
        modifier = ABILITY_MODIFIER_RULE,
        location = LOCATION_HAND,
        target = requirements,
        value = spec.cost
    })
end