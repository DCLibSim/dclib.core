--Gabumon
local s=s4061529794
local id=4061529794
function s4061529794.initialize(c)
    local a1=c:CreateAbility()
    a1:SetType(0x0064) --Triggered, Mandatory, Single
    a1:SetEvent(1) --Played
    a1:SetOperation(s.activate)
end
function s.activate(e,tp,eg,ep,ev,re,rp)
    Game.Draw(tp,1,tp)
end