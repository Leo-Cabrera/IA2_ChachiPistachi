
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Protect : GAction
{
    public override bool PrePerform()
    {
        if(base.unidad == null || !agent.beliefs.HasState("puedeMoverse"))
            return false;
        if (!Blackboard.Instancia.ReclamarObjetivoProteccion(unidad, agent.objetivoUnidad))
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
        agent.beliefs.RemoveState("turnoIntacto");
        unidad.yaSeHaMovido = true;
        base.unidad.haElegidoStayStillEsteTurno = false;
        base.unidad.haRecibidoRecompensaStayStillEsteTurno = false;
        return true;
    }
    public override bool IsAchievable()
    {
        if (unidad == null || unidad.puntosMovimientoRestantes <= 0) return false;
        if (agent.objetivoUnidad == null) return false;

        ControlUnidades control = ControlUnidades.instance;
        if (control == null || control.evaluador == null) return false;

        List<HexTile> ruta = control.evaluador.RutaHaciaUnidad(unidad, agent.objetivoUnidad);
        if (ruta == null || ruta.Count <= 1) return false;

        int coste = 0;
        for (int i = 1; i < ruta.Count; i++)
        {
            int c = control.ObtenerCosteMovimiento(unidad, ruta[i]);
            if (c == int.MaxValue) return false;
            coste += c;
        }
        //que ejecute la acción si en este turno queda lo suficientemente cerca como para ser una amenaza
        //si no lo es no vale la pena proteger
        int pmDosTurnos = unidad.puntosMovimientoRestantes + unidad.puntosMovimientoMaximos;
        return coste <= pmDosTurnos;
    }


    public override void IniciateAction()
    {
        finished = false;
        StartCoroutine(ProtectCoroutine());
    }
    private IEnumerator ProtectCoroutine()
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
            if (agent.objetivoUnidad != null)
            {
                agent.rutaCache = control.evaluador.RutaHaciaUnidad(unidad, agent.objetivoUnidad);
            }
            else if (agent.destinoActual != null)
            {
                agent.rutaCache = control.evaluador.RutaHaciaTile(unidad, agent.destinoActual);
            }

            agent.rutaCacheValida = true;
        }
        List<HexTile> ruta = agent.rutaCache;


        if (ruta == null || ruta.Count <= 1)
        {
            Debug.Log(base.unidad.datosTropa.nombreTropa +
                " no puede ir a proteger más este turno.");
            finished = true;
            yield break;
        }

        /*
        for (int i = 1; i < ruta.Count; i++)
        {
            if (base.unidad.puntosMovimientoRestantes <= 0)
                break;

            int coste = control.ObtenerCosteMovimiento(
                base.unidad,
                ruta[i]
            );

            if (coste == int.MaxValue ||
                coste > base.unidad.puntosMovimientoRestantes)
            {
                break;
            }

            control.movimientoEnCurso = true;

            yield return StartCoroutine(
                control.MoverUnidad(base.unidad, ruta[i])
            );
        }*/

        yield return StartCoroutine(control.MoverRutaGOAP(unidad, ruta));

        Debug.Log(base.unidad.datosTropa.nombreTropa + " Ha ido a proteger");



        finished = true;
    }
}
