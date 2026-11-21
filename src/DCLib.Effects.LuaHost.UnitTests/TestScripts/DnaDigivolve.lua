DnaDigivolve = {}
if not Digivolve then Game.LoadScript("Digivolve.lua") end

--DNA Digivolution: two of your Digimon merge under the card, which becomes a new Digimon.
--spec.requirements lists the two requirements ({ filter, colour, level }) in the order the colours are printed on the card, left to right.
--The first requirement picks the first character, and the second requirement picks the second one.
--Both characters leave the field. The new Digimon is created from the card (without the play trigger, so it starts Unsuspended) and
--the first character, then the second, is merged into it, which keeps the first character's cards first and the second's after them.
DnaDigivolve.Operation = function(spec)
    local second = function(character) return Digivolve.Meets(spec.requirements[2], character) end
    return function(self, player, _, characters)
        local first = characters[1]
        if not first then return 0 end
        local selected = Game.SelectMatchingCharacter(player, second, player, LOCATION_BATTLE_AREA, 0, 1, 1, CharacterGroup.New(first))
        local other = CharacterGroup.ToTable(selected)[1]
        if not other then return 0 end
        local merged = Game.CreateCharacter(self:GetHandler(), player, LOCATION_BATTLE_AREA)
        if not merged then return 0 end
        if not (merged:Merge(first) and merged:Merge(other)) then return 0 end
        Game.DrawCards(player, 1)
        return 1
    end
end

DnaDigivolve.Register = function(spec)
    --The second argument of a target function is not the player, so the player is the first character's controller.
    local function requirements(self, _, character)
        if not Digivolve.Meets(spec.requirements[1], character) then return false end
        local player = character:GetController()
        local second = function(other) return Digivolve.Meets(spec.requirements[2], other) end
        return Game.IsExistingMatchingCharacter(second, player, LOCATION_BATTLE_AREA, 0, 1, CharacterGroup.New(character))
    end
    return Ability.Register({
        source = spec.card, handler = spec.card,
        type = ABILITY_TYPE_PROCEDURE, modifier = ABILITY_MODIFIER_RULE, location = LOCATION_HAND,
        trigger = TRIGGER_DIGIVOLVED, reason_modifier = REASON_DNA_DIGIVOLVE,
        target = requirements, value = spec.cost,
        operation = spec.operation or DnaDigivolve.Operation(spec)
    })
end
