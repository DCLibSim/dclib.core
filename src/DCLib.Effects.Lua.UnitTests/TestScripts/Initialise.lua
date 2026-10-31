-- initialise.lua: shared Lua-side helpers, run once before any card script.
-- Anything defined here is global to every card script, so keep it to small, side-effect-free utilities.
--
-- `Util` already exists: DCLibScriptRuntime installs it with Util.IsHandler(self, card, character), because the
-- comparison needs engine types (a handler can be a card or a character). Add to the table, never reassign it.

-- Script-defined applied effects. They do nothing on their own; a script marks an ability with one
-- (effect = EFFECT_EXAMPLE_MARKER) and other scripts ask whether a target is affected by it.
-- Declare them all here so their numbers are the same on every run.
EFFECT_EXAMPLE_MARKER = Custom.Effect("ExampleMarker")