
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
        StartCoroutine(SearchHealCoroutine());
    }
    private IEnumerator SearchHealCoroutine()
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
                " no puede ir a avanzar más a por cura.");
            finished = true;
            yield break;
        }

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
        }

        Debug.Log(base.unidad.datosTropa.nombreTropa + " Ha buscado cura");



        finished = true;
    }
}
