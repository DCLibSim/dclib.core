BlastDnaDigivolve = {}
if not Digivolve then Game.LoadScript("Digivolve.lua") end
if not DnaDigivolve then Game.LoadScript("DnaDigivolve.lua") end

--Blast DNA Digivolution is a [Counter] effect that performs a DNA Digivolution differently: its two materials are a character on the field
--and another card in the hand, instead of two characters. The card that does it is the one in the hand.
--It is built on DNA Digivolution: it needs the card's DNA Digivolution requirement, so spec.requirements is the same list
--DnaDigivolve.Register takes, and it is read with DnaDigivolve.Requirements. The field character can meet either requirement,
--and the hand card meets the other.
--The card must also register that DNA Digivolution Procedure (DnaDigivolve.Register): Blast DNA Digivolution does not have a Procedure of its own,
--it performs the card's through Game.PerformProcedure with the trigger Digivolved and the reason DNA Digivolve. The engine
--finds the Procedure, pays its cost (so the cost is the DNA Digivolution's, and the Blast ability has no value of its own) and raises Digivolved,
--as it does from the Main phase. The field character is the target character and the hand card is a target card, and the Procedure's operation
--puts the two materials in requirement order (see DnaDigivolve.Operation).
--The requirements are skipped (skip_requirements), because the Procedure's target function expects two characters: this effect has already
--checked the field character and the hand card against the requirements itself, with Digivolve.Meets.
BlastDnaDigivolve.Register = function(spec)
    local first, second = DnaDigivolve.Requirements(spec)

    local function handCards(self, player, requirement)
        local meets = function(card) return Digivolve.Meets(requirement, card) end
        return Game.GetMatchingCards(meets, player, LOCATION_HAND, 0, CardGroup.New(self:GetHandler()))
    end
    local function handHas(self, player, requirement)
        return CardGroup.GetCount(handCards(self, player, requirement)) > 0
    end
    --The field character goes first when it meets the first requirement and the hand has a card for the second.
    local function fieldIsFirst(self, player, character)
        return Digivolve.Meets(first, character) and handHas(self, player, second)
    end
    local function canUse(self, player, character)
        return fieldIsFirst(self, player, character)
            or (Digivolve.Meets(second, character) and handHas(self, player, first))
    end

    local function condition(self, player)
        local usable = function(character) return canUse(self, player, character) end
        return Game.IsExistingMatchingCharacter(usable, player, LOCATION_BATTLE_AREA, 0, 1, nil)
    end

    local function operation(self, player)
        local usable = function(character) return canUse(self, player, character) end
        local selectedCharacter = Game.SelectMatchingCharacter(player, usable, player, LOCATION_BATTLE_AREA, 0, 1, 1, nil)
        local field = CharacterGroup.ToTable(selectedCharacter)[1]
        if not field then return end
        local fieldFirst = fieldIsFirst(self, player, field)
        local handRequirement = fieldFirst and second or first
        local meets = function(card) return Digivolve.Meets(handRequirement, card) end
        local selectedCard = Game.SelectMatchingCard(player, meets, player, LOCATION_HAND, 0, 1, 1, CardGroup.New(self:GetHandler()))
        local handCard = CardGroup.ToTable(selectedCard)[1]
        if not handCard then return end
        Game.PerformProcedure({
            player = player, handler = self:GetHandler(), trigger = TRIGGER_DIGIVOLVED, reason = REASON_DNA_DIGIVOLVE,
            cards = handCard, characters = field, skip_requirements = true
        })
    end

    return Ability.Register({
        source = spec.card, handler = spec.card,
        type = ABILITY_TYPE_COUNTER, modifier = ABILITY_MODIFIER_RULE, location = LOCATION_HAND,
        timing = TIMING_COUNTER,
        condition = condition,
        operation = spec.operation or operation
    })
end
