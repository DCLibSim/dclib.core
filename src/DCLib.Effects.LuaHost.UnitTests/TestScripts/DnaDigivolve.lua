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
--The engine raises Digivolved afterwards, whether the Procedure is performed from the Main phase or by an effect (Game.PerformProcedure).
DnaDigivolve.Finish = function(player, merged)
    Game.DrawCards(player, 1)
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

--The cards the effect that performs a Procedure supplied, from the operation's cards (tgcd). The engine adds the Procedure's own handler card
--to the cards a Procedure is performed with, at the end, so everything before it is supplied: nothing from the Main phase, and for Blast DNA
--Digivolution the card from the hand. Lua ids cannot be compared, so this is how the handler is told apart.
DnaDigivolve.SuppliedCards = function(cards)
    local supplied = CardGroup.ToTable(cards)
    table.remove(supplied)
    return supplied
end

--Orders the two materials of a DNA Digivolution by the requirements: the one that meets the first requirement goes first, and the other meets the
--second. Each is a character or a card (Digivolve.Meets takes either). Returns the two in order, or nil if they do not fit the requirements.
DnaDigivolve.OrderMaterials = function(spec, a, b)
    local first, second = DnaDigivolve.Requirements(spec)
    if Digivolve.Meets(first, a) and Digivolve.Meets(second, b) then return { a, b } end
    if Digivolve.Meets(second, a) and Digivolve.Meets(first, b) then return { b, a } end
    return nil
end

--DNA Digivolution: two materials merge under the card, which becomes a new Digimon.
--spec.requirements lists the two requirements ({ filter, colour, level }) in the order the colours are printed on the card, left to right.
--The first requirement's material goes first, with all of its cards, and the second's after it (see DnaDigivolve.Perform).
--Both characters leave the field. What the operation is given decides where the two materials come from:
--  2 characters: they are the materials, and both are checked against the requirements.
--  1 character and a supplied card (Blast DNA Digivolution): they are the materials, and both are checked against the requirements.
--  1 character: the player selects the other character, which meets the requirement the first one does not.
DnaDigivolve.Operation = function(spec)
    local first, second = DnaDigivolve.Requirements(spec)
    return function(self, player, cards, characters)
        local targets = CharacterGroup.ToTable(characters)
        local supplied = DnaDigivolve.SuppliedCards(cards)
        local materials
        if #targets >= 2 then
            materials = DnaDigivolve.OrderMaterials(spec, targets[1], targets[2])
        elseif #targets == 1 and #supplied >= 1 then
            materials = DnaDigivolve.OrderMaterials(spec, targets[1], supplied[1])
        elseif #targets == 1 then
            local character = targets[1]
            local requirement
            if Digivolve.Meets(first, character) then requirement = second
            elseif Digivolve.Meets(second, character) then requirement = first end
            if not requirement then return 0 end
            local other = function(candidate) return Digivolve.Meets(requirement, candidate) end
            local selected = Game.SelectMatchingCharacter(player, other, player, LOCATION_BATTLE_AREA, 0, 1, 1, CharacterGroup.New(character))
            local chosen = CharacterGroup.ToTable(selected)[1]
            materials = chosen and DnaDigivolve.OrderMaterials(spec, character, chosen)
        end
        if not materials then return 0 end
        local merged = DnaDigivolve.Perform(self, player, materials)
        if not merged then return 0 end
        DnaDigivolve.Finish(player, merged)
        return 1
    end
end

--The Procedure's target function, which the engine calls for each target a Procedure is performed with (unless an effect skips the requirements).
--A character from the Main phase has to meet the first requirement, with a second character on the field to meet the second.
--A card (supplied by an effect) only has to meet one of the requirements.
DnaDigivolve.Target = function(spec)
    local firstRequirement, secondRequirement = DnaDigivolve.Requirements(spec)
    return function(self, card, character)
        if not character then
            return card ~= nil and (Digivolve.Meets(firstRequirement, card) or Digivolve.Meets(secondRequirement, card))
        end
        if not Digivolve.Meets(firstRequirement, character) then return false end
        --The second argument of a target function is not the player, so the player is the character's controller.
        local player = character:GetController()
        local second = function(other) return Digivolve.Meets(secondRequirement, other) end
        return Game.IsExistingMatchingCharacter(second, player, LOCATION_BATTLE_AREA, 0, 1, CharacterGroup.New(character))
    end
end

DnaDigivolve.Register = function(spec)
    DnaDigivolve.Requirements(spec)
    return Ability.Register({
        source = spec.card, handler = spec.card,
        type = ABILITY_TYPE_PROCEDURE, modifier = ABILITY_MODIFIER_RULE, location = LOCATION_HAND,
        trigger = TRIGGER_DIGIVOLVED, reason_modifier = REASON_DNA_DIGIVOLVE,
        target = DnaDigivolve.Target(spec), value = spec.cost,
        operation = spec.operation or DnaDigivolve.Operation(spec)
    })
end
