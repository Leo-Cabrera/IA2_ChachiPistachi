using UnityEngine;

public class Attack : GAction
{
    private bool ataqueRealizado;

    public override bool PrePerform()
    {
        if (unidad == null || agent == null)
            return false;

        if (agent.objetivoUnidad == null)
            return false;

        if (unidad.yaHaAtacadoEsteTurno)
            return false;

        if (unidad.datosTropa.tipoTropa == TipoTropa.Happiny)
            return false;

        if(!agent.beliefs.HasState("preparadoAtacar")) return false;

        if (!Blackboard.Instancia.ReclamarObjetivoAtaque(unidad, agent.objetivoUnidad))
        {
            agent.objetivoUnidad = null;      // otro se lo ha quedado: replanifica
            agent.rutaCacheValida = false;
            return false;
        }
        return true;
    }

    public override bool PostPerform()
    {
        agent.RefreshBeliefs();

        agent.beliefs.RemoveState("preparadoAtacar");
        agent.beliefs.RemoveState("turnoIntacto");
        unidad.yaSeHaMovido = true;
        base.unidad.haElegidoStayStillEsteTurno = false;
        base.unidad.haRecibidoRecompensaStayStillEsteTurno = false;
        Blackboard.Instancia.LiberarObjetivoAtaque(unidad);
        return true;
    }

    public override void IniciateAction()
    {
        finished = false;
        ataqueRealizado = false;

        if (ControlUnidades.instance != null)
        {
            ataqueRealizado = ControlUnidades.instance.EjecutarAtaque(
                unidad,
                agent.objetivoUnidad
            );

            if (ataqueRealizado)
            {
                Debug.Log(unidad.datosTropa.nombreTropa + " ha atacado.");
            }
            else
            {
                Debug.LogWarning("La IA no ha podido realizar el ataque.");
            }
        }

        finished = true;
    }
}