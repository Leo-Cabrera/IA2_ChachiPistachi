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
    }

    void Start()
    {
        // Ocultar el texto al iniciar el juego
        textoVida.gameObject.SetActive(false);
    }

    // Seleccionar personaje
    public void SeleccionarPersonaje(SaludPersonaje personaje)
    {
        personajeSeleccionado = personaje;

        // Mostrar el texto
        textoVida.gameObject.SetActive(true);

        ActualizarTexto();
    }

    // Actualizar porcentaje de vida
    void ActualizarTexto()
    {
        if (personajeSeleccionado != null)
        {
            textoVida.text = " <3 " +
                personajeSeleccionado.vidaActual + "%";
        }
    }

    // Actualizar cuando recupera vida
    public void ActualizarSiSeleccionado(SaludPersonaje personaje)
    {
        if (personajeSeleccionado == personaje)
        {
            ActualizarTexto();
        }
    }
}
