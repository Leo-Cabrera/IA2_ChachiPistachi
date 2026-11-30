
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SearchHeal : GAction
{
    public override bool PrePerform()
    {
        return true;
    }

    public override bool PostPerform()
    {
        agent.RefreshBeliefs();
        agent.beliefs.RemoveState("turnoIntacto");
        unidad.yaSeHaMovido = true;
        return true;
    }

    public override bool IsAchievable()
    {
        return base.IsAchievable() && unidad != null && unidad.puntosMovimientoRestantes > 0;
    }


    public override void IniciateAction()
    {
        finished = false;




        finished = true;
    }
}
