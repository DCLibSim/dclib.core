DnaDigivolve = {}
if not Digivolve then Game.LoadScript("Digivolve.lua") end

--DNA Digivolution: two of your Digimon merge under the card, which becomes the top card of one merged Digimon.
--spec.requirements lists the two requirements ({ filter, colour, level }) in the order the colours are printed on the card, left to right.
--The first requirement picks the character that is digivolved, and the second picks the character merged under it.
--The merged Digimon keeps the first character's cards first, then the second's, and it is Unsuspended like a newly created Digimon.
DnaDigivolve.Operation = function(spec)
    local second = function(character) return Digivolve.Meets(spec.requirements[2], character) end
    return function(self, player, _, characters)
        local first = characters[1]
        if not first then return 0 end
        local selected = Game.SelectMatchingCharacter(player, second, player, LOCATION_BATTLE_AREA, 0, 1, 1, CharacterGroup.New(first))
        local other = CharacterGroup.ToTable(selected)[1]
        --The merge goes first: if the engine refuses it, nothing has moved. Then the card is placed on top of the merged stack.
        if not other or not first:Merge(other) then return 0 end
        if not first:Digivolve(self:GetHandler()) then return 0 end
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
