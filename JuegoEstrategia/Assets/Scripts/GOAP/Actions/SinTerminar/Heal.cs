
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Heal : GAction
{
    public override bool PrePerform()
    {
        if (unidad == null || agent == null) return false;

        if (agent.objetivoUnidad == null) return false;

        if (unidad.yaHaAtacadoEsteTurno) return false;

        if (unidad.datosTropa.tipoTropa != TipoTropa.Happiny) return false;

        if (!agent.beliefs.HasState("preparadoAtacar") ||
            !agent.beliefs.HasState("puedeMoverse"))
            return false;

        if (!Blackboard.Instancia.ReclamarObjetivoCuracion(
           unidad, agent.objetivoUnidad, base.agent.control.evaluador,
           base.agent.control.turnoActual))
        {
            agent.objetivoUnidad = null;
            return false;
        }
       
        bool espero = Blackboard.Instancia.PacienteSeAcerca(agent.objetivoUnidad);
        agent.destinoActual = null;
        agent.rutaCacheValida = false;
        return espero || base.agent.control.evaluador.RutaHaciaUnidad(unidad, agent.objetivoUnidad).Count > 0;
    }   

    public override bool PostPerform()
    {
        agent.RefreshBeliefs();
        agent.beliefs.RemoveState("turnoIntacto");
        agent.beliefs.RemoveState("preparadoAtacar");
        unidad.yaSeHaMovido = true;
        base.unidad.haElegidoStayStillEsteTurno = false;
        base.unidad.haRecibidoRecompensaStayStillEsteTurno = false;
        Blackboard.Instancia.LiberarCuracion(unidad, agent.objetivoUnidad);
        return true;
    }

    public override void IniciateAction()
    {
        finished = false;
        Debug.Log(base.unidad.datosTropa.nombreTropa + " Ha curado");

        finished = true;
    }
}
