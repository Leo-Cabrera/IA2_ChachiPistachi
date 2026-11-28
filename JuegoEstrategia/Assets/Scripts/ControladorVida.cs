
using UnityEngine;
using TMPro;

public class ControladorVida : MonoBehaviour
{
    public static ControladorVida Instancia;

    public TMP_Text textoVida;

    private SaludPersonaje personajeSeleccionado;

    void Awake()
    {
        Instancia = this;

        // Ocultar la vida desde el inicio.
        if (textoVida != null)
            textoVida.gameObject.SetActive(false);
    }

    void Start()
    {
        if (textoVida != null)
            textoVida.gameObject.SetActive(false);
    }

    public void SeleccionarPersonaje(SaludPersonaje personaje)
    {
        if (personaje == null)
        {
            DeseleccionarPersonaje();
            return;
        }

        if (textoVida == null)
        {
            Debug.LogError("No se ha asignado TextoVida en el ControladorVida.");
            return;
        }

        personajeSeleccionado = personaje;

        textoVida.gameObject.SetActive(true);

        ActualizarTexto();
    }

    public void DeseleccionarPersonaje()
    {
        personajeSeleccionado = null;

        if (textoVida != null)
            textoVida.gameObject.SetActive(false);
    }

    void ActualizarTexto()
    {
        if (textoVida == null || personajeSeleccionado == null)
            return;

        int vidaMaxima = Mathf.Max(
            1,
            personajeSeleccionado.vidaMaxima
        );

        int porcentaje = Mathf.RoundToInt(
            (float)personajeSeleccionado.vidaActual /
            vidaMaxima * 100f
        );

        textoVida.text =
            "Vida: " +
            personajeSeleccionado.vidaActual +
            "/" + vidaMaxima;
    }

    public void ActualizarSiSeleccionado(SaludPersonaje personaje)
    {
        if (personajeSeleccionado == personaje)
        {
            ActualizarTexto();
        }
    }
}
