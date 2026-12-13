using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Patrullar : GAction
{
    public override bool IsAchievable()
    {
        // Definir directamente las condiciones de la acci�n.
        preconditions.Clear();
        effects.Clear();

        // Solo podemos patrullar si todav�a podemos movernos.
        preconditions["puedeMoverse"] = 1;

        // Esta acci�n cumple el objetivo GOAP Patrullar.
        effects["Patrullar"] = 1;

        if (unidad == null ||
            agent == null ||
            unidad.puntosMovimientoRestantes <= 0 ||
            agent.destinoActual == null)
        {
            Debug.LogWarning(
                "[Patrullar] No se cumplen las condiciones iniciales."
            );

            return false;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
            return false;

        List<HexTile> ruta =
            control.evaluador.RutaHaciaTile(
                unidad,
                agent.destinoActual
            );

        if (ruta == null || ruta.Count <= 1)
        {
            Debug.LogWarning(
                "[Patrullar] No se encuentra una ruta v�lida."
            );

            return false;
        }

        Debug.Log(
            "[Patrullar] Acci�n disponible. " +
            "Precondici�n puedeMoverse=1 y efecto Patrullar=1."
        );

        return true;
    }

    public override bool PrePerform()
    {
        return unidad != null &&
               agent != null &&
               agent.beliefs.HasState("puedeMoverse") &&
               agent.destinoActual != null;
    }

    public override bool PostPerform()
    {
        if (unidad == null)
            return false;

        agent.RefreshBeliefs();

        agent.beliefs.RemoveState("turnoIntacto");

        unidad.yaSeHaMovido = true;

        return true;
    }

    public override void IniciateAction()
    {
        finished = false;

        if (unidad == null)
        {
            finished = true;
            return;
        }

        StartCoroutine(PatrullarCoroutine());
    }

    private IEnumerator PatrullarCoroutine()
    {
        ControlUnidades control = ControlUnidades.instance;

        if (control == null ||
            control.evaluador == null)
        {
            Debug.LogError(
                "[Patrullar] No se encuentra ControlUnidades o EvaluadorTactico."
            );

            finished = true;
            yield break;
        }

        HexTile destino = agent.destinoActual;

        List<HexTile> ruta =
            control.evaluador.RutaHaciaTile(
                unidad,
                destino
            );

        if (ruta == null || ruta.Count <= 1)
        {
            Debug.Log(
                "[Patrullar] No se ha encontrado una ruta."
            );

            finished = true;
            yield break;
        }

        Debug.Log(
            unidad.datosTropa.nombreTropa +
            " comienza su patrulla hacia (" +
            destino.coordenadaX + ", " +
            destino.coordenadaY + ")."
        );

        /*
        // Recorrer la ruta casilla por casilla.
        for (int i = 1; i < ruta.Count; i++)
        {
            if (unidad == null ||
                unidad.puntosMovimientoRestantes <= 0)
            {
                break;
            }

            HexTile siguiente = ruta[i];

            int coste = control.ObtenerCosteMovimiento(
                unidad,
                siguiente
            );

            if (coste == int.MaxValue ||
                coste > unidad.puntosMovimientoRestantes)
            {
                break;
            }

            control.movimientoEnCurso = true;

            yield return StartCoroutine(
                control.MoverUnidad(unidad, siguiente)
            );

            // Comprobar que realmente ha llegado a la casilla.
            if (unidad.coordenadaX != siguiente.coordenadaX ||
                unidad.coordenadaY != siguiente.coordenadaY)
            {
                break;
            }
        }*/

        yield return StartCoroutine(control.MoverRutaGOAP(unidad, ruta));

        Debug.Log(
            unidad.datosTropa.nombreTropa +
            " ha terminado su movimiento de patrulla."
        );

        finished = true;
    }
}
