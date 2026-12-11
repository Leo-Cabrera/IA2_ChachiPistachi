using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Attack : GAction
{
    private bool ataqueRealizado;
    private Coroutine efecto;
    Transform visual;
    Vector3 baseLocal;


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
                EfectoAtaque(agent.objetivoUnidad.transform.position);
            }
            else
            {
                Debug.LogWarning("La IA no ha podido realizar el ataque.");
            }
        }

        finished = true;
    }

    private void EfectoAtaque(Vector3 posicionObjetivo)
    {
        visual = base.unidad.transform;
        baseLocal = visual.localPosition;
        if (efecto != null) StopCoroutine(efecto);
        efecto = StartCoroutine(Golpe(posicionObjetivo));
    }

    private IEnumerator Golpe(Vector3 objetivo)
    {
        float distancia = 0.35f;
        float ida = 0.08f;
        float pausa = 0.04f;
        float vuelta = 0.16f;

        Transform posicionOriginal = base.unidad.transform;

        Vector3 dir = objetivo - visual.position;
        dir.z = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.right;
        dir.Normalize();

        Vector3 destino = baseLocal + dir * distancia;

        // Ida: rápida, ease-out (sale disparado y frena)
        float t = 0f;
        while (t < ida)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / ida);
            k = 1f - (1f - k) * (1f - k);
            visual.localPosition = Vector3.Lerp(baseLocal, destino, k);
            yield return null;
        }

        visual.localPosition = destino;
        yield return new WaitForSeconds(pausa);

        // Vuelta: más lenta, ease-in-out
        t = 0f;
        while (t < vuelta)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / vuelta);
            k = k * k * (3f - 2f * k);
            visual.localPosition = Vector3.Lerp(destino, baseLocal, k);
            yield return null;
        }

        visual.localPosition = baseLocal;
        base.unidad.transform.position = posicionOriginal.position;
        efecto = null;
    }
}