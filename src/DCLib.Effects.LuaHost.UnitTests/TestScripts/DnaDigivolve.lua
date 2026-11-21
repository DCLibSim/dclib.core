DnaDigivolve = {}
if not Digivolve then Game.LoadScript("Digivolve.lua") end

--A card's DNA Digivolution requirement: spec.requirements, two requirements ({ filter, colour, level }) in the order the colours are printed
--on the card, left to right. Blast DNA Digivolution is built on it too, so both read it here. Returns the first and the second requirement.
DnaDigivolve.Requirements = function(spec)
    local requirements = spec.requirements
    if not requirements or not requirements[1] or not requirements[2] then
        error("A DNA Digivolution needs the card's DNA Digivolution requirement (spec.requirements, two of them).")
    end
    return requirements[1], requirements[2]
end

--What every DNA Digivolution does once the new Digimon holds its cards: it draws one card, as a normal Digivolution does.
--A Procedure's DNA Digivolution has the engine raise Digivolved afterwards. An effect that performs a DNA Digivolution (Blast DNA
--Digivolution) has no Procedure to do that, so it passes raiseDigivolved to raise it here.
DnaDigivolve.Finish = function(player, merged, raiseDigivolved)
    Game.DrawCards(player, 1)
    if raiseDigivolved then
        Game.RaiseEvent(TRIGGER_DIGIVOLVED, REASON_DNA_DIGIVOLVE, nil, merged, player, nil, player)
    end
end

--Performs the DNA Digivolution itself, whatever the materials are. materials is the two DNA materials in requirement order (the first
--requirement's material first). Each is a character or a card, and merged:Merge(material) takes either, so this does not need to tell
--them apart: a character leaves the field with its stack, and a card is placed under on its own.
--The new Digimon is created from the card (without the play trigger, so it starts Unsuspended) and the materials are merged into it in order.
--Returns the new Digimon, or nil if anything was refused.
DnaDigivolve.Perform = function(self, player, materials)
    local merged = Game.CreateCharacter(self:GetHandler(), player, LOCATION_BATTLE_AREA)
    if not merged then return nil end
    for _, material in ipairs(materials) do
        if not merged:Merge(material) then return nil end
    end
    return merged
end

--DNA Digivolution: two of your Digimon merge under the card, which becomes a new Digimon.
--spec.requirements lists the two requirements ({ filter, colour, level }) in the order the colours are printed on the card, left to right.
--The first requirement picks the first character, and the second requirement picks the second one.
--Both characters leave the field, and the first character's cards go first and the second's after them (see DnaDigivolve.Perform).
DnaDigivolve.Operation = function(spec)
    local _, secondRequirement = DnaDigivolve.Requirements(spec)
    local second = function(character) return Digivolve.Meets(secondRequirement, character) end
    return function(self, player, _, characters)
        local first = characters[1]
        if not first then return 0 end
        local selected = Game.SelectMatchingCharacter(player, second, player, LOCATION_BATTLE_AREA, 0, 1, 1, CharacterGroup.New(first))
        local other = CharacterGroup.ToTable(selected)[1]
        if not other then return 0 end
        local merged = DnaDigivolve.Perform(self, player, { first, other })
        if not merged then return 0 end
        DnaDigivolve.Finish(player, merged)
        return 1
    end
end

DnaDigivolve.Register = function(spec)
    local firstRequirement, secondRequirement = DnaDigivolve.Requirements(spec)
    --The second argument of a target function is not the player, so the player is the first character's controller.
    local function requirements(self, _, character)
        if not Digivolve.Meets(firstRequirement, character) then return false end
        local player = character:GetController()
        local second = function(other) return Digivolve.Meets(secondRequirement, other) end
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
