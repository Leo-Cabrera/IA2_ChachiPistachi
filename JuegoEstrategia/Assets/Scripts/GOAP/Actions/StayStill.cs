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
        unidad.yaSeHaMovido = true;
        return true;
    }

    public override float GetCost()
    {
        int quieto = Mathf.Clamp(unidad.datosTropa.nivel, 0, 2) + 1;
        float coste = -quieto;
        Debug.Log("el coste de satystill es: " + coste);
        return -quieto;
    }


    public override void IniciateAction()
    {
        finished = false;

        if (base.unidad == null)
        {
            finished = true;
            return;
        }
        base.unidad.haElegidoStayStillEsteTurno = true;
        // No modificamos seHaDesplazadoEsteTurno.
        // No se ha movido realmente.
        Debug.Log(
            base.unidad.datosTropa.nombreTropa +
            " ha pasado su turno con StayStill."
        );

        finished = true;
    }
}