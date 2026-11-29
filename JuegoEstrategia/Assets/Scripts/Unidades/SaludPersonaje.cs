
using UnityEngine;

public class SaludPersonaje : MonoBehaviour
{
    [Header("Vida del personaje")]

    public int vidaInicial = 50;
    public int vidaMaxima = 100;
    public int vidaActual;

    void Awake()
    {
        vidaActual = Mathf.Clamp(
            vidaInicial,
            0,
            vidaMaxima
        );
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
        vidaActual = Mathf.Clamp(
            vidaActual + cantidad,
            0,
            vidaMaxima
        );

        if (ControladorVida.Instancia != null)
        {
            ControladorVida.Instancia.ActualizarSiSeleccionado(this);
        }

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

        Debug.Log("Daño recibido: " + value);
        Debug.Log("Vida restante: " + vidaActual);

        if (vidaActual == 0)
        {
            Debug.Log(gameObject.name + " ha sido derrotado.");
        }
    }
}
