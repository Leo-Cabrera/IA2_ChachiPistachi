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
        if (base.unidad == null)
            return false;

        base.unidad.puntosMovimientoRestantes = 0;

        agent.RefreshBeliefs();

        return true;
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