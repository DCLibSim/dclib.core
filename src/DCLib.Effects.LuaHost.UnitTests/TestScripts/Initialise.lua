-- initialise.lua: runs once before any card script. It only loads the shared scripts, which the host's script source finds by name.
-- Anything those scripts define is global to every card script, so keep them to constants and small, side-effect-free utilities.
--
-- This is merely a sample initialise script for the purpose of Unit Testing.
-- It will not include everything a proper initialise script will require.

Game.LoadScript("Constants.lua")
Game.LoadScript("CardMethods.lua")
Game.LoadScript("Utility.lua")
Game.LoadScript("Digivolve.lua")
Game.LoadScript("DnaDigivolve.lua")
