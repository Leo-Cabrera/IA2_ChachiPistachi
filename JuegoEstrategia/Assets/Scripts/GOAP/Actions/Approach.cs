using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Approach : GAction
{
    public override float cost => 0.5f;

    public override bool PrePerform()
    {
        if (unidad == null || agent == null)
            return false;

        if (agent.objetivoUnidad == null)
            return false;

        if (!agent.beliefs.HasState("puedeMoverse")) return false;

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
        return coste <= unidad.puntosMovimientoRestantes;
    }


    public override void IniciateAction()
    {
        finished = false;
        StartCoroutine(ApproachCoroutine());
    }

    private IEnumerator ApproachCoroutine()
    {
        if (base.unidad == null)
        {
            finished = true;
            yield break;
        }

        if (ActualizarPreparadoAtacar())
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

            agent.rutaCache = control.evaluador.RutaHaciaUnidad(unidad, agent.objetivoUnidad);
            agent.rutaCacheValida = true;
        }
        List<HexTile> ruta = agent.rutaCache;

        if (ruta == null || ruta.Count <= 1)
        {
            Debug.Log(base.unidad.datosTropa.nombreTropa +
                " no puede aproximarse más este turno.");

            ActualizarPreparadoAtacar();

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

            yield return StartCoroutine(control.MoverUnidad(base.unidad, ruta[i]));
            

            if (ActualizarPreparadoAtacar())
                break;
        }

        ActualizarPreparadoAtacar();

        agent.RefreshBeliefs();

        Debug.Log( base.unidad.datosTropa.nombreTropa + " ha terminado su aproximación." );

        finished = true;
    }


    private bool EstaJuntoAEnemigo()
    {
        ControlUnidades control = ControlUnidades.instance;

        if (control == null ||
            control.grid == null ||
            control.evaluador == null)
        {
            return false;
        }

        HexTile casillaActual = control.grid.ObtenerCasilla(
            base.unidad.coordenadaX,
            base.unidad.coordenadaY
        );

        if (casillaActual == null)
            return false;

        if (agent.objetivoUnidad == null) return false;

        int distancia = control.evaluador.DistanciaHex(
                casillaActual,
                agent.objetivoUnidad
            );

        if (distancia == 1)  return true;

        //foreach (UnidadHex jugador in control.tropasJugador)
        //{
        //    if (jugador == null)
        //        continue;

        //    int distancia = control.evaluador.DistanciaHex(
        //        casillaActual,
        //        jugador
        //    );

        //    if (distancia == 1)
        //        return true;
        //}

        return false;
    }


    private bool ActualizarPreparadoAtacar()
    {
        bool estaJuntoAEnemigo = EstaJuntoAEnemigo();

        if (estaJuntoAEnemigo)
        {
            agent.beliefs.SetState("preparadoAtacar", 1);

            return true;
        }

        agent.beliefs.RemoveState("preparadoAtacar");

        return false;
    }
}