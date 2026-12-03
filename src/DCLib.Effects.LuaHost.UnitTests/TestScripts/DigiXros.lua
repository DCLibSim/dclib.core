-- DigiXros.lua: the DigiXros utility table, shared by every card with DigiXros requirements and by the cards that change how DigiXros works
-- (such as Kiriha Aonuma). A script that needs it loads it with `if not DigiXros then Game.LoadScript("DigiXros.lua") end`.
-- It owns the flags and details for DigiXros, and the shared pieces of a mandatory_when check, so card scripts stay short.
--
-- PROPOSED API (C# primitives do not exist yet; Util.GetTamerDigivolutionCards, and Util.AddDigivolutionCards are Lua utilities to write in Utility.lua): ABILITY_MODIFIER_PRECHECK, LOCATION_PLAYING, the Ability.Register field mandatory_when, Game.ReducePaidCost,
--   Util.GetTamerDigivolutionCards, Util.AddDigivolutionCards, Game.CanPayCost, Game.GetPreCheckReduction, Game.IsExistingMatchingCharacter,
--   Card:GetPlayCost, Card:GetFlag/RegisterFlag, Character:IsSuspended.
-- The engine's quick check (a cost that is already payable makes the ability optional) runs before mandatory_when is ever called.
DigiXros = DigiXros or {}

-- The flag group on the card being played that says cards under the Tamers may be used. Set by the effect that allows it (Kiriha Aonuma).
-- A flag group is a whole number, so this is a number, not a name.
DigiXros.FLAG_TAMER_CARDS = 1001

-- Allows the card being played to use cards from under the player's Tamers for its DigiXros.
DigiXros.AllowTamerCards = function(played)
    played:RegisterFlag(DigiXros.FLAG_TAMER_CARDS, RESET_END_OF_TURN)
end

-- Whether the card being played may use cards under Tamers, because an effect has allowed it, or a ready Kiriha-like Tamer could.
-- ready_filter(character) decides which Tamers on the field could allow it; the default is none.
DigiXros.CanUseTamerCards = function(played, player, ready_filter)
    if played:GetFlag(DigiXros.FLAG_TAMER_CARDS) > 0 then
        return true
    end
    return ready_filter ~= nil and Game.IsExistingMatchingCharacter(ready_filter, player, LOCATION_BATTLE_AREA, 1)
end

-- For each requirement ({ name = <card name> }), the first card the player can use, from hand and battle area, plus the Tamers' cards if allowed.
DigiXros.MatchedCards = function(requirements, player, includeTamerCards)
    local matched = {}
    for _, requirement in ipairs(requirements) do
        local function is_required(card) return card:IsName(requirement.name) end
        local found = Game.GetMatchingCards(is_required, player, LOCATION_HAND | LOCATION_BATTLE_AREA, 0, nil)[1]
        if found == nil and includeTamerCards then
            found = Util.GetTamerDigivolutionCards(player):Filter(is_required)[1]
        end
        if found ~= nil then
            matched[#matched + 1] = found
        end
    end
    return matched
end

-- Registers a DigiXros ability on a card. params: card, per_card (reduction for each card placed), requirements ({{ name = ... }, ...}),
-- ready_filter (optional, which Tamers on the field could allow cards under Tamers to be used).
DigiXros.Register = function(params)
    local card, per_card, requirements, ready_filter = params.card, params.per_card, params.requirements, params.ready_filter
    local function matched(self)
        local player = self:GetHandlerPlayer()
        return DigiXros.MatchedCards(requirements, player, DigiXros.CanUseTamerCards(self:GetHandler(), player, ready_filter))
    end
    local function value(self)
        return #matched(self) * per_card
    end
    Ability.Register({
        source = card,
        handler = card,
        type = ABILITY_TYPE_IMMEDIATE,
        modifier = ABILITY_MODIFIER_FIELD | ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_PRECHECK | ABILITY_MODIFIER_RULE,
        location = LOCATION_HAND | LOCATION_PLAYING,
        keyword_action = KEYWORD_ACTION_DIGIXROS,
        trigger = TRIGGER_PLAYING_RULE,
        condition = function(self) return #matched(self) > 0 end,
        value = value,
        mandatory_when = function(self, player) return DigiXros.IsNeeded(self, player, self:GetHandler(), value(self)) end,
        operation = function(self, player)
            local cards = matched(self)
            if #cards == 0 then return end
            Util.AddDigivolutionCards(self:GetHandler(), CardGroup.New(table.unpack(cards)))
            Game.ReducePaidCost(TRIGGER_PLAYING_RULE, #cards * per_card)
        end
    })
end

-- Shared mandatory_when check: this ability (worth ownValue) is mandatory when the card could not be paid for without it,
-- after the reductions that every other triggered cost-reducing ability would give.
DigiXros.IsNeeded = function(self, player, played, ownValue)
    if ownValue <= 0 then
        return false
    end
    local others = Game.GetPreCheckReduction(TRIGGER_PLAYED, played, self) + Game.GetPreCheckReduction(TRIGGER_PLAYING_RULE, played, self)
    return not Game.CanPayCost(player, played:GetPlayCost() - others)
end