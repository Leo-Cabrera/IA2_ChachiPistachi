using UnityEngine;

public class StayStill : GAction
{
    public override bool PrePerform()
    {
        return base.unidad != null &&
               agent.beliefs.HasState("turnoIntacto");
    }


    public override bool PostPerform()
    {
        agent.RefreshBeliefs();
        agent.beliefs.RemoveState("turnoIntacto");
        base.unidad.puntosMovimientoRestantes = 0;
        base.unidad.haElegidoStayStillEsteTurno = true;
        base.unidad.haRecibidoRecompensaStayStillEsteTurno = false;
        unidad.yaSeHaMovido = true;
        return true;
    }

    public override bool IsAchievable()
    {
        return base.IsAchievable() && unidad != null && unidad.puntosMovimientoRestantes > 0;
    }



    public override float GetCost()
    {
        int quieto = Mathf.Clamp(unidad.datosTropa.nivel, 0, 2) + 1;
        return 10f - quieto;
    }


    public override void IniciateAction()
    {
        finished = false;

        if (base.unidad == null)
        {
            finished = true;
            return;
        }
        
        // No modificamos seHaDesplazadoEsteTurno.
        // No se ha movido realmente.
        Debug.Log(
            base.unidad.datosTropa.nombreTropa +
            " ha pasado su turno con StayStill."
        );

        finished = true;
    }
}