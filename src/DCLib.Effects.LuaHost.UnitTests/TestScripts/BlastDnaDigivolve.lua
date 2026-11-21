BlastDnaDigivolve = {}
if not Digivolve then Game.LoadScript("Digivolve.lua") end
if not DnaDigivolve then Game.LoadScript("DnaDigivolve.lua") end

--Blast DNA Digivolution is a [Counter] effect that performs a DNA Digivolution differently: its two materials are a character on the field
--and another card in the hand, instead of two characters. The card that does it is the one in the hand.
--It is built on DNA Digivolution: it needs the card's DNA Digivolution requirement, so spec.requirements is the same list
--DnaDigivolve.Register takes, and it is read with DnaDigivolve.Requirements. The field character can meet either requirement,
--and the hand card meets the other.
--Blast DNA Digivolution performs a DNA Digivolution Procedure through Game.PerformProcedure with the parameters it is handing it (the
--field character as the target character, the event and the reason), so the engine pays the cost (the ability's value, spec.cost) and raises Digivolved, as it does for the
--DNA Digivolution Procedure the card registers. Only the materials (and so the operation) differ.
--The materials are a character and a card, and DnaDigivolve.Perform takes them in requirement order without telling them apart, so the
--material that meets the first requirement goes first. Requirements are checked with Digivolve.Meets, which works on both.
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
        local materials = fieldFirst and { field, handCard } or { handCard, field }
        Game.PerformProcedure({
            ability = self, handler = self:GetHandler(), characters = field,
            trigger = TRIGGER_DIGIVOLVED, reason = REASON_DNA_DIGIVOLVE,
            operation = function()
                local merged = DnaDigivolve.Perform(self, player, materials)
                if not merged then return 0 end
                DnaDigivolve.Finish(player, merged)
                return 1
            end
        })
    end

    return Ability.Register({
        source = spec.card, handler = spec.card,
        type = ABILITY_TYPE_COUNTER, modifier = ABILITY_MODIFIER_RULE, location = LOCATION_HAND,
        timing = TIMING_COUNTER,
        value = spec.cost or 0,
        condition = condition,
        operation = spec.operation or operation
    })
end
