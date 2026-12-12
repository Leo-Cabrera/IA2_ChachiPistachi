using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Farming : GAction
{

    public override bool PrePerform()
    {
        if(base.unidad == null || agent == null) return false;

        if(agent.destinoActual == null || !agent.beliefs.HasState("puedeMoverse")) return false;

        if (!Blackboard.Instancia.ReclamarMoneda(unidad, agent.destinoActual))
        {
            agent.destinoActual = null;      // otro se lo ha quedado: replanifica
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

    // El planificador solo podrá utilizar Farming
    // cuando exista una moneda con una ruta válida.
    public override bool IsAchievable()
    {
        if (unidad == null || unidad.puntosMovimientoRestantes <= 0) return false;
        if (agent.destinoActual == null) return false;

        ControlUnidades control = ControlUnidades.instance;
        if (control == null || control.evaluador == null) return false;

        List<HexTile> ruta = control.evaluador.RutaHaciaTile(unidad, agent.destinoActual);
        if (ruta == null || ruta.Count <= 1) return false;

        int primerCoste = control.ObtenerCosteMovimiento(unidad, ruta[1]);
        return primerCoste != int.MaxValue
            && primerCoste <= unidad.puntosMovimientoRestantes;
    }


    /*public override float GetCost()
    {
        if (agent.destinoActual == null) return float.MaxValue;
        if (agent.destinoActual.monedaEnCasilla == null) return float.MaxValue;

        int valorMoneda = agent.destinoActual.monedaEnCasilla.GetComponent<Moneda>().valor;

        int quieto = Mathf.Clamp(unidad.datosTropa.nivel, 0, 2) + 1;

        List<HexTile> ruta = base.agent.control.evaluador.RutaHaciaTile(unidad, agent.destinoActual);
        if (ruta == null || ruta.Count <= 1) return float.MaxValue;

        int costeTotal = 0;
        for (int i = 1; i < ruta.Count; i++)
        {
            int c = base.agent.control.ObtenerCosteMovimiento(unidad, ruta[i]);
            if (c == int.MaxValue) return float.MaxValue;
            costeTotal += c;
        }

        int turnos = Mathf.CeilToInt(costeTotal / (float)unidad.puntosMovimientoMaximos);
        return 10f - valorMoneda + turnos * quieto;
    }*/

    public override float GetCost()
    {
        //si falta destino o moneda
        if (agent.destinoActual == null || agent.destinoActual.monedaEnCasilla == null)
        {
            return float.MaxValue;  //le da al plan un coste muy alto para que no se ejecute
        }

        EvaluadorTactico evaluador = agent.control.evaluador;
        List<HexTile> ruta = evaluador.RutaHaciaTile(unidad, agent.destinoActual);
        Moneda moneda = agent.destinoActual.monedaEnCasilla.GetComponent<Moneda>();
        int ventaja = evaluador.VentajaRutaMoneda(unidad, ruta, moneda);

        //si ocurre, damos a Farming un coste muy alto para que cuando StayStill este disponible, gane la comparacion
        if (ventaja <= 0)
            return float.MaxValue;

        int quieto = Mathf.Clamp(unidad.datosTropa.nivel, 0, 2) + 1;
        
        //usamos el coste de quedanors quietos y lo reducimos segun la ventaja de recoger la moneda
        return (10f - quieto) - ventaja;  
    }


    public override void IniciateAction()
    {
        finished = false;

        if (base.unidad == null)
        {
            finished = true;
            return;
        }

        Debug.Log(
            base.unidad.datosTropa.nombreTropa +
            " comienza a buscar monedas."
        );

        StartCoroutine(FarmingCoroutine());
    }


    private IEnumerator FarmingCoroutine()
    {
        UnidadHex unidad = base.unidad;

        if (unidad == null)
        {
            finished = true;
            yield break;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null ||
            control.evaluador == null ||
            control.grid == null ||
            control.gestorMonedas == null)
        {
            Debug.LogError(
                "[Farming] Faltan referencias en ControlUnidades."
            );
            finished = true;
            yield break;
        }

        HexTile casillaActual = control.grid.ObtenerCasilla(
            unidad.coordenadaX,
            unidad.coordenadaY
        );

        // Comprobamos si ya estamos sobre una moneda.
        if (casillaActual != null &&
            casillaActual.monedaEnCasilla != null)
        {
            control.gestorMonedas.RecogerMoneda(
                casillaActual,
                unidad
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

            agent.rutaCache = control.evaluador.RutaHaciaTile(unidad, agent.destinoActual);
            agent.rutaCacheValida = true;
        }

        List<HexTile> ruta = agent.rutaCache;

        if (ruta == null ||
            ruta.Count <= 1 ||
            agent.destinoActual == null)
        {
            Debug.Log(
                "[Farming] No encuentra una ruta válida."
            );
            finished = true;
            yield break;
        }

        Debug.Log(
            "[Farming] " +
            unidad.datosTropa.nombreTropa +
            " se dirige a la moneda de (" +
            agent.destinoActual.coordenadaX + "," +
            agent.destinoActual.coordenadaY + ")."
        );

        /*
        for (int i = 1; i < ruta.Count; i++)
        {
            if (unidad.puntosMovimientoRestantes <= 0)
                break;

            HexTile siguiente = ruta[i];

            if (siguiente == null)
                break;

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

            if (unidad.coordenadaX != siguiente.coordenadaX ||
                unidad.coordenadaY != siguiente.coordenadaY)
            {
                break;
            }

            // MoverUnidad ya recoge la moneda automáticamente.
            if (siguiente == agent.destinoActual &&
                siguiente.monedaEnCasilla == null)
            {

                Debug.Log(base.unidad.datosTropa.nombreTropa + " Ha ido a por una moneda");

                break;
            }
        }*/

        yield return StartCoroutine(control.MoverRutaGOAP(unidad, ruta));

        yield return new WaitForSeconds(base.duration);

        finished = true;
    }
}