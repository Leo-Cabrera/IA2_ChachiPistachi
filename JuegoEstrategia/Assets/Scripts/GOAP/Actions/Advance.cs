
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Advance : GAction
{
    public override bool PrePerform()
    {
        return unidad != null && agent.beliefs.HasState("puedeMoverse");
    }

    public override bool PostPerform()
    {
        agent.RefreshBeliefs();
        unidad.yaSeHaMovido = true;
        agent.beliefs.RemoveState("turnoIntacto");
        base.unidad.haElegidoStayStillEsteTurno = false;
        base.unidad.haRecibidoRecompensaStayStillEsteTurno = false;
        return true;
    }

    public override void IniciateAction()
    {
        finished = false;
        StartCoroutine(AdvanceCoroutine());
    }

    public override bool IsAchievable()
    {
        return base.IsAchievable() && unidad != null && unidad.puntosMovimientoRestantes > 0;
    }


    private IEnumerator AdvanceCoroutine()
    {
        if (base.unidad == null)
        {
            finished = true;
            yield break;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
        {
            Debug.LogError(
                "No se ha encontrado ControlUnidades o EvaluadorTactico."
            );

            finished = true;
            yield break;
        }


        if (!agent.rutaCacheValida)
        {
            if (agent.objetivoUnidad == null && agent.destinoActual == null)
            {
                finished = true;
                yield break;
            }
            if(agent.objetivoUnidad != null)
            {
                agent.rutaCache = control.evaluador.RutaHaciaUnidad(unidad, agent.objetivoUnidad);
            }
            else if(agent.destinoActual != null)
            {
                agent.rutaCache = control.evaluador.RutaHaciaTile(unidad, agent.destinoActual);
            }
            
            agent.rutaCacheValida = true;
        }
        List<HexTile> ruta = agent.rutaCache;

        if (ruta == null || ruta.Count <= 1)
        {
            Debug.Log(base.unidad.datosTropa.nombreTropa +
                " no puede avanzar más este turno.");
            finished = true;
            yield break;
        }

        yield return StartCoroutine(control.MoverRutaGOAP(unidad, ruta));

        Debug.Log(
            base.unidad.datosTropa.nombreTropa +
            " ha terminado de avanzar."
        );

        finished = true;
    }



}
