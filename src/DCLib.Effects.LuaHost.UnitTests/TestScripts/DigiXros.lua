-- DigiXros.lua: the DigiXros utility table, shared by every card with DigiXros requirements and by the cards that change how DigiXros works
-- (such as Kiriha Aonuma). A script that needs it loads it with `if not DigiXros then Game.LoadScript("DigiXros.lua") end`.
-- It owns the flags and details for DigiXros, and the shared pieces of a mandatory_when check, so card scripts stay short.
--
-- PROPOSED API (C# primitives do not exist yet; Util.GetTamerDigivolutionCards, and Util.AddDigivolutionCards are Lua utilities to write in Utility.lua): ABILITY_MODIFIER_PRECHECK, LOCATION_PLAYING, the Ability.Register field mandatory_when, Game.ReducePaidCost,
--   Game.GetReducedPaidCost, Util.IsPlayCostStillTooHigh, Util.GetTamerDigivolutionCards, Util.AddDigivolutionCards, Game.CanPayCost, Game.IsExistingMatchingCharacter,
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
        -- LOCATION_BATTLE_AREA covers every card in a character on the field, including the cards under it, so the field is searched by
        -- character instead: only the card on top of a character on the field counts as being there. Cards under Tamers are a separate, opt-in source.
        local found = Game.GetMatchingCards(is_required, player, LOCATION_HAND, 0, nil)[1]
        if found == nil then
            local on_field = Game.GetMatchingCharacters(function(character) return character:IsName(requirement.name) end, player, LOCATION_BATTLE_AREA, 0)[1]
            found = on_field ~= nil and on_field:GetTopCard() or nil
        end
        if found == nil and includeTamerCards then
            found = Util.GetTamerDigivolutionCards(player):Filter(is_required)[1]
        end
        if found ~= nil then
            matched[#matched + 1] = found
        end
    end
    return matched
end

-- The DigiXros details of every card name that has registered one, so that effects that change how DigiXros works can ask what a card's DigiXros would give.
-- Keyed by card name because two Lua card values cannot be compared, so the card being played cannot be matched to the card that registered.
DigiXros.Registered = DigiXros.Registered or {}

-- Registers a DigiXros ability on a card. params: card, name (the card's name, to find these details again), per_card (reduction for each card placed),
-- requirements ({{ name = ... }, ...}), ready_filter (optional, which Tamers on the field could allow cards under Tamers to be used).
DigiXros.Register = function(params)
    local card, per_card, requirements, ready_filter = params.card, params.per_card, params.requirements, params.ready_filter
    DigiXros.Registered[params.name] = { per_card = per_card, requirements = requirements }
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
        -- The cards go under the character being played (tgch[1]), not the card in hand, because only a character can have cards placed under it.
        operation = function(self, player, tgcd, tgch)
            local cards = matched(self)
            if #cards == 0 then return end
            Util.AddDigivolutionCards(tgch[1], CardGroup.New(table.unpack(cards)))
            Game.ReducePaidCost(TRIGGER_PLAYING_RULE, #cards * per_card)
        end
    })
end

-- The reduction the played card's DigiXros would give with the cards the player can use now, with or without the cards under their Tamers.
-- Returns 0 for a card without a registered DigiXros.
DigiXros.GetReduction = function(played, player, includeTamerCards)
    for name, details in pairs(DigiXros.Registered) do
        if played:IsName(name) then
            return #DigiXros.MatchedCards(details.requirements, player, includeTamerCards) * details.per_card
        end
    end
    return 0
end

-- Whether letting the played card use the cards under the player's Tamers is needed: the cost is still too high after the reductions made so far,
-- and the played card's DigiXros could not bring it low enough without those cards. For effects that allow the cards under Tamers (Kiriha Aonuma).
-- Ignores that other abilities in the same window may still reduce the cost, because the engine only reports the reductions made so far.
DigiXros.AreTamerCardsNeeded = function(player, played, trigger)
    if not Util.IsPlayCostStillTooHigh(player, played, trigger) then
        return false
    end
    local reducedWithoutTamers = Game.GetReducedPaidCost(trigger) + DigiXros.GetReduction(played, player, false)
    return not Game.CanPayCost(player, played:GetPlayCost() - reducedWithoutTamers)
end

-- The mandatory_when check of the DigiXros ability itself: it is mandatory when it is worth something (ownValue) and the card still could not be paid for
-- after the reductions made so far, which is why it only looks at its own trigger, the play interrupt that DigiXros always happens in.
DigiXros.IsNeeded = function(self, player, played, ownValue)
    if ownValue <= 0 then
        return false
    end
    return Util.IsPlayCostStillTooHigh(player, played, TRIGGER_PLAYING_RULE)
end