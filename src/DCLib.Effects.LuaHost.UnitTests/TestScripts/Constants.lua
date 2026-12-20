-- Constants.lua: the shared constants (COLOUR_*, TIMING_*, ABILITY_*, LOCATION_*, TRIGGER_*, REASON_*, KEYWORD_*, CUSTOM_*), loaded by Initialise.lua
-- with Game.LoadScript. They are plain integers so card scripts stay independent of the engine's C# enums. Some are built from earlier ones
-- (LOCATION_FIELD, REASON_ICECLAD, ...), so keep the order.
--
-- This is merely a sample constants script for the purpose of Unit Testing.
-- It will not include everything a proper constants script will require.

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
ABILITY_MODIFIER_PRECHECK   = 0x100


EFFECT_RUSH = 6
EFFECT_UPDATE_DP = 603
EFFECT_UPDATE_SECURITY_ATTACK = 607

-- The values of the Reason enum. Reasons are flags: the kinds of digivolution include REASON_DIGIVOLVE, so they combine with | and test with &.
REASON_NONE             = 0
REASON_EFFECT           = 1 << 0
REASON_RULE             = 1 << 1
REASON_DELETED          = 1 << 2
REASON_COST             = 1 << 3
REASON_GAIN             = 1 << 4
REASON_LOSE             = 1 << 5
REASON_BATTLE           = 1 << 10
REASON_ICECLAD          = (1 << 11) | REASON_BATTLE
REASON_DIGIVOLVE        = 1 << 15
REASON_NORMAL_DIGIVOLVE = (1 << 16) | REASON_DIGIVOLVE
REASON_DNA_DIGIVOLVE    = (1 << 17) | REASON_DIGIVOLVE
REASON_BURST_DIGIVOLVE  = (1 << 18) | REASON_DIGIVOLVE
REASON_APP_FUSE         = (1 << 19) | REASON_DIGIVOLVE

-- The values of the CardFacing enum: which way up a card is placed when it moves. Pass nil to use the zone's own default.
FACING_FACE_UP   = 1
FACING_FACE_DOWN = 2

RESET_END_OF_TURN = 0x4

-- The values of the AbilityCountResetType enum: when an activation count limit (count_limit.reset) starts over.
COUNT_RESET_TURN                       = 0
COUNT_RESET_GAME                       = 1
COUNT_RESET_IMMEDIATE_TRIGGER_RESOLVED = 2
COUNT_RESET_TRIGGER_RESOLVED           = 3

-- The values of the EffectIcon enum (flags). Categorical only: the engine uses them for no rules.
EFFECT_ICON_NONE           = 0x0
EFFECT_ICON_ONCE_PER_TURN  = 0x1
EFFECT_ICON_TWICE_PER_TURN = 0x2
EFFECT_ICON_THRICE_PER_TURN = 0x4
EFFECT_ICON_HAND           = 0x8
EFFECT_ICON_TRASH          = 0x10
EFFECT_ICON_BREEDING       = 0x20
EFFECT_ICON_SECURITY       = 0x40

-- The values of the AbilityProperty enum (flags).
ABILITY_PROPERTY_NONE         = 0x0
ABILITY_PROPERTY_EFFECT       = 0x1
ABILITY_PROPERTY_ABILITY      = 0x2
ABILITY_PROPERTY_RULE         = 0x4
ABILITY_PROPERTY_SPECIAL_RULE = 0x8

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
LOCATION_PLAYING        = 0x800

-- Built-in trigger events: the values of the TriggerEvent enum. An ability listens to exactly one.
TRIGGER_ATTACKDECLARATION = 2
TRIGGER_DELETE            = 3
TRIGGER_SECURITYADDED     = 4
TRIGGER_SECURITYREMOVED   = 5
TRIGGER_TURNSTART         = 6
TRIGGER_DRAWSTART         = 7
TRIGGER_BREEDINGSTART     = 8
TRIGGER_MAINSTART         = 9
TRIGGER_TURNEND           = 10
TRIGGER_DIGIVOLVED        = 11
TRIGGER_COUNTER           = 12
TRIGGER_BLOCK             = 13
TRIGGER_WINBATTLE         = 14
TRIGGER_ENDOFBATTLE       = 15
TRIGGER_ENDOFATTACK       = 16
TRIGGER_LINKED            = 17
TRIGGER_PLAYED            = 18
TRIGGER_PLAYING_RULE      = 19
TRIGGER_TOHAND            = 20
TRIGGER_TRASHED           = 22
TRIGGER_OPTION_USED       = 40

-- Custom values. A trigger event is a plain id: one of the built-in TRIGGER_* values above, or CUSTOM_TRIGGER + n for a custom one. An applied effect
-- at or above CUSTOM_EFFECT is a custom effect in the same way. The engine never interprets a custom value, and collisions between scripts are the
-- script author's responsibility. An ability has exactly one trigger event, so register it once per event.
-- Lua numbers are doubles, so keep ids below 2^31.
CUSTOM_TRIGGER          = 1000000000
CUSTOM_EFFECT           = 1000000000

-- Keywords. An ability IS one keyword (an id), so ability keywords are plain numbers and are matched exactly.
KEYWORD_BLOCKER          = 1
KEYWORD_SECURITY_ATTACK  = 2
KEYWORD_PIERCING         = 3
KEYWORD_JAMMING          = 4
KEYWORD_DIGISORPTION     = 5
KEYWORD_REBOOT           = 6
KEYWORD_DE_DIGIVOLVE     = 7
KEYWORD_RETALIATION      = 8
KEYWORD_RUSH             = 9
KEYWORD_DECOY            = 10
KEYWORD_ARMOR_PURGE      = 11
KEYWORD_MATERIAL_SAVE    = 12
KEYWORD_EVADE            = 13
KEYWORD_RAID             = 14
KEYWORD_ALLIANCE         = 15
KEYWORD_BARRIER          = 16
KEYWORD_FORTITUDE        = 17
KEYWORD_PARTITION        = 18
KEYWORD_COLLISION        = 19
KEYWORD_SCAPEGOAT        = 20
KEYWORD_VORTEX           = 21
KEYWORD_OVERCLOCK        = 22
KEYWORD_ICECLAD          = 23
KEYWORD_DECODE           = 24
KEYWORD_FRAGMENT         = 25
KEYWORD_EXECUTE          = 26

-- Keyword actions. An ability can PERFORM several keyword actions, so these are bits that combine with |.
KEYWORD_ACTION_RECOVER            = 1 << 0
KEYWORD_ACTION_DRAW               = 1 << 1
KEYWORD_ACTION_DIGIBURST          = 1 << 2
KEYWORD_ACTION_BLITZ              = 1 << 3
KEYWORD_ACTION_DELAY              = 1 << 4
KEYWORD_ACTION_SAVE               = 1 << 5
KEYWORD_ACTION_BLAST_DIGIVOLVE    = 1 << 6
KEYWORD_ACTION_MIND_LINK          = 1 << 7
KEYWORD_ACTION_BLAST_DNA_DIGIVOLVE = 1 << 8
FIELD_INDEX_LAST                  = -1
FIELD_INDEX_FIRST                 = 0
KEYWORD_ACTION_DIGIXROS           = 1 << 9 -- DigiXros is not an effect, but it is treated as an effect keyword.


-- Timings are categorical only (the engine uses them for no rules), and an ability has exactly one. The built-ins above and below are the
-- values of the Timing enum. TIMING_NONE means "no timing" and never matches a HasTiming check.
-- A custom timing is CUSTOM_TIMING + id, and sits above every built-in timing. Collisions between scripts are the script author's responsibility.
TIMING_NONE                   = 0x0
TIMING_PLAY                   = 0x1
TIMING_ATTACKING              = 0x3
TIMING_DELETION               = 0x5
TIMING_OPPONENTTURN           = 0x7
TIMING_STARTOFYOURTURN        = 0x9
TIMING_STARTOFOPPONENTSTURN   = 0xa
TIMING_ENDOFYOURTURN          = 0xb
TIMING_ENDOFOPPONENTSTURN     = 0xc
TIMING_ENDOFALLTURNS          = 0xd
TIMING_SECURITY               = 0xe
TIMING_STARTOFYOURMAINPHASE   = 0x10
TIMING_STARTOFOPPONENTSMAINPHASE = 0x11
TIMING_STARTOFALLMAINPHASE    = 0x12
TIMING_COUNTER                = 0x13

-- Custom Keywords and Timing, these shouldn't be defined in the official constant file.
-- If a new keyword is required, the test is to make sure that a new keyword from the not defined in the rules engine.
-- 
CUSTOM_KEYWORD          = 1 << 16
CUSTOM_KEYWORD_ACTION   = 1 << 16
CUSTOM_TIMING           = 1 << 16