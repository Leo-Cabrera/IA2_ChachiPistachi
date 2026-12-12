
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SaludPersonaje : MonoBehaviour
{
    [Header("Vida del personaje")]

    public int vidaInicial = 50;
    public int vidaMaxima = 100;
    public int vidaActual;

    public GameObject pocion;

    private AudioSource sonidoHeal;
    private AudioSource sonidoDeath;

    private ControlUnidades controlUnidades;

    void Awake()
    {
        vidaActual = Mathf.Clamp(
            vidaInicial,
            0,
            vidaMaxima
        );

        sonidoHeal = GameObject.Find("EfectoHeal").GetComponent<AudioSource>();
        sonidoDeath = GameObject.Find("EfectoDeath").GetComponent<AudioSource>();
        controlUnidades = GameObject.Find("ControlUnidades").GetComponent<ControlUnidades>();
    }

    // Detectar cuando hacemos clic en el personaje
    void OnMouseDown()
    {
        Debug.Log("CLIC DETECTADO EN EL PERSONAJE");

        if (ControladorVida.Instancia != null)
        {
            Debug.Log("CONTROLADOR ENCONTRADO");
            ControladorVida.Instancia.SeleccionarPersonaje(this);
        }
        else
        {
            Debug.LogError("NO SE ENCUENTRA EL CONTROLADOR");
        }
    }

    // Recuperar vida
    public void RecuperarVida(int cantidad)
    {
        sonidoHeal.Play();
        vidaActual = Mathf.Clamp(
            vidaActual + cantidad,
            0,
            vidaMaxima
        );

        if (ControladorVida.Instancia != null)
        {
            ControladorVida.Instancia.ActualizarSiSeleccionado(this);
        }
        EfectoCurar();
        Debug.Log("Vida actual: " + vidaActual);
    }

    public void RecibirAtaque(int value)
    {
        if (vidaActual <= 0 || value <= 0)
            return;

        vidaActual = Mathf.Max(0, vidaActual - value);

        if (ControladorVida.Instancia != null)
        {
            ControladorVida.Instancia.ActualizarSiSeleccionado(this);
        }
        EfectoRecibirAtaque();
        Debug.Log("Daño recibido: " + value);
        Debug.Log("Vida restante: " + vidaActual);

        if (vidaActual == 0)
        {
            Debug.Log(gameObject.name + " ha sido derrotado.");
            Blackboard blackBoard = Blackboard.Instancia;

            if (blackBoard != null)
            {
                blackBoard.SanearReclamos();

                GAgent agente = GetComponent<GAgent>();
                if (agente != null)
                {
                    blackBoard.LiberarObjetivo(agente.unidad);
                }
            }

            EfectoMuerte();
        }
    }
    public void EfectoRecibirAtaque()
    {
        StartCoroutine(Temblor(1f, 0.1f));
    }
    public IEnumerator Temblor(float duracion, float amplitud)
    {
        Transform visual = this.transform;
        Vector3 basePos = visual.localPosition;
        float t = 0f;
        
        while (t < duracion)
        {
            t += Time.deltaTime;
            visual.localPosition = basePos + (Vector3)(Random.insideUnitCircle * amplitud);
            yield return null;
        }

        visual.localPosition = basePos;
    }
    public void EfectoMuerte()
    {
        sonidoDeath.Play();
        StartCoroutine(TemblorMuerte(1f, 0.1f));
    }
    public IEnumerator TemblorMuerte(float duracion, float amplitud)
    {
        Transform visual = this.transform;
        Vector3 basePos = visual.localPosition;
        float t = 0f;

        while (t < duracion)
        {
            t += Time.deltaTime;
            visual.localPosition = basePos + (Vector3)(Random.insideUnitCircle * amplitud);
            yield return null;
        }

        visual.localPosition = basePos;
        UnidadHex unidad = GetComponent<UnidadHex>();

        if (controlUnidades != null && unidad != null)
        {
            if (unidad.esJugador)
                controlUnidades.tropasJugador.Remove(unidad);
            else
                controlUnidades.tropasEnemigas.Remove(unidad);
        }

        controlUnidades.condicionFinPartida();

        Destroy(this.gameObject);
    }

    public void EfectoCurar()
    {

        Debug.Log("Efecto de curación activado.");
        GameObject item = Instantiate(pocion, this.transform.position, this.transform.rotation);
        Destroy(item, 0.75f);
    }
}
