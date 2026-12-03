-- EX10-059 DarknessBagramon (Digimon, level 7, cost 16, [Bagra Army]). Test script for the cost-reduction scenarios.
-- [DigiXros -3] [Bagramon] x [DarkKnightmon]. All the DigiXros rules are in DigiXros.lua.
if not DigiXros then Game.LoadScript("DigiXros.lua") end

local NAME_DARKNESS_BAGRAMON = 7900
local NAME_BAGRAMON = 7906
local NAME_DARKKNIGHTMON = 7907
local NAME_KIRIHA = 7904

local s, id = GetId()
function s.initial_function(card)
    DigiXros.Register({
        card = card,
        name = NAME_DARKNESS_BAGRAMON,
        per_card = 3,
        requirements = { { name = NAME_BAGRAMON }, { name = NAME_DARKKNIGHTMON } },
        ready_filter = s.is_ready_kiriha
    })
end

function s.is_ready_kiriha(character)
    return character:IsName(NAME_KIRIHA) and not character:IsSuspended()
end