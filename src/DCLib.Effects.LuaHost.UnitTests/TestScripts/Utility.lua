-- Utility.lua: the Util utility table, small helpers shared by card scripts. A script that needs it loads it with
-- `if not Util then Game.LoadScript("Utility.lua") end`; Initialise.lua may load it once for every script instead.
Util = Util or {}

-- Whether the script registered in the main table (CardScripts) under the card number lists the name in its in_text property.
-- Every script that declares a custom property registers its table there, as `CardScripts[id] = s`. A number that was never registered, or a
-- script that never declared in_text, lists nothing, and neither is an error. Check inside an operation or a filter, never while a script is loading,
-- because the script that is looked at may not have registered itself yet.
Util.InTextContains = function(number, name)
    local script = CardScripts and CardScripts[number]
    if script == nil or script.in_text == nil then
        return false
    end
    for _, listed in ipairs(script.in_text) do
        if listed == name then
            return true
        end
    end
    return false
end
