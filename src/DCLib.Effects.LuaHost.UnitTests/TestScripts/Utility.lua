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

-- Whether the character is a Tamer. Stand-in until the card type is exposed to Lua: a Tamer's top card has no level (card:GetLevel() is nil).
Util.IsTamer = function(character)
    return character:GetTopCard():GetLevel() == nil
end

-- A CardGroup of every card under the player's Tamers.
Util.GetTamerDigivolutionCards = function(player)
    local cards = CardGroup.New()
    for _, tamer in ipairs(Game.GetMatchingCharacters(Util.IsTamer, player, LOCATION_BATTLE_AREA, 0)) do
        cards:Merge(tamer:GetDigivolutionCards())
    end
    return cards
end

-- Places each card of the group under the character, below all of its other cards.
Util.AddDigivolutionCards = function(character, cards)
    for _, card in ipairs(cards:ToTable()) do
        character:AddDigivolutionCard(card)
    end
end

-- Whether the played card could still not be paid for with the reductions made so far in the interrupt window that is open.
-- Asks the engine for those reductions rather than adding them up, because the engine counts what the earlier window of the same play gave too.
Util.IsPlayCostStillTooHigh = function(player, played, trigger)
    return not Game.CanPayCost(player, played:GetPlayCost() - Game.GetReducedPaidCost(trigger))
end
