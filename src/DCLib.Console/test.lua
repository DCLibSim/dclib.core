
function condition()
    return true
end

function operation()
    local b = 1 + 1
    return b
end

local ability = CreateAbility()
ability:SetCondition(condition)
ability:SetOperation(operation)
ability:SetDescription('Testing')

WriteMessage('Test')