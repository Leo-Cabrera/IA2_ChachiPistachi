
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Flee : GAction
{
    public override bool PrePerform()
    {
        return base.unidad != null &&
               agent.beliefs.HasState("puedeMoverse");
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
        StartCoroutine(FleeCoroutine());

    }

    private IEnumerator FleeCoroutine()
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
                " no puede huir más este turno.");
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

        int origenX = unidad.coordenadaX;
        int origenY = unidad.coordenadaY;
        HexTile destinoPrevisto = ruta[ruta.Count - 1];

        yield return StartCoroutine(control.MoverRutaGOAP(unidad, ruta));

        Debug.Log($"[HUIDA REAL] {unidad.datosTropa.nombreTropa} | " +
          $"Origen ({origenX}, {origenY}) | " +
          $"Previsto ({destinoPrevisto.coordenadaX}, {destinoPrevisto.coordenadaY}) | " +
          $"Final ({unidad.coordenadaX}, {unidad.coordenadaY})");

        finished = true;
    }
}
