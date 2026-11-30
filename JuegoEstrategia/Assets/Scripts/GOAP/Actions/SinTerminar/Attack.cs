
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Attack : GAction
{
    public override bool PrePerform()
    {
        return base.unidad != null &&
               agent.beliefs.HasState("puedeMoverse")&&
               agent.beliefs.HasState("preparadoAtacar");
    }

    public override bool PostPerform()
    {
        agent.RefreshBeliefs();
        agent.beliefs.RemoveState("turnoIntacto");
        unidad.yaSeHaMovido = true;
        base.unidad.haElegidoStayStillEsteTurno = false;
        base.unidad.haRecibidoRecompensaStayStillEsteTurno = false;
        return true;
    }


    public override void IniciateAction()
    {
        finished = false;
        Debug.Log(base.unidad.datosTropa.nombreTropa + " Ha atacado");

        SaludPersonaje saludEnemigo = base.agent.objetivoUnidad.saludPersonaje;

        if(saludEnemigo != null)
        {
            //saludEnemigo.RecibirAtaque()
        }
 
        finished = true;
    }
}
