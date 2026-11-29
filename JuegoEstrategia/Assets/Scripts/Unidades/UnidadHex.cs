
using UnityEngine;

public class UnidadHex : MonoBehaviour
{
    [Header("Equipo")]
    public bool esJugador;

    [Header("Posicion en el mapa")]
    public int coordenadaX;
    public int coordenadaY;

    [Header("Movimiento")]
    public int puntosMovimientoRestantes = 0;
    public int puntosMovimientoMaximos = 0;
    public bool yaSeHaMovido = false;

    [Header("Combate")]
    public bool yaHaAtacadoEsteTurno = false;
    public int dañoAtaque = 10;


    public bool seHaDesplazadoEsteTurno = false;
    public bool haEvolucionado = false;

    [Header("Registro de acciones GOAP")]
    public bool haElegidoStayStillEsteTurno = false;
    public bool haEjecutadoOtraAccionEsteTurno = false;
    public bool haRecibidoRecompensaStayStillEsteTurno = false;

    [Header("Datos de la tropa")]
    public DatosTropa datosTropa;

    public SaludPersonaje saludPersonaje;

    public void ReiniciarRegistroAccionesGOAP()
    {
        haElegidoStayStillEsteTurno = false;
        haEjecutadoOtraAccionEsteTurno = false;
        haRecibidoRecompensaStayStillEsteTurno = false;
        yaHaAtacadoEsteTurno = false;
    }

    public void RegistrarAccionGOAP(bool esStayStill)
    {
        if (esStayStill)
        {
            if (!haEjecutadoOtraAccionEsteTurno)
                haElegidoStayStillEsteTurno = true;
        }
        else
        {
            haEjecutadoOtraAccionEsteTurno = true;
            haElegidoStayStillEsteTurno = false;
        }
    }

    public bool PuedeRecibirRecompensaStayStill()
    {
        return haElegidoStayStillEsteTurno &&
               !haEjecutadoOtraAccionEsteTurno &&
               !haRecibidoRecompensaStayStillEsteTurno;
    }

    public bool PuedeRecibirRecompensaPorQuedarseQuietoJugador()
    {
        return !yaSeHaMovido &&
               !seHaDesplazadoEsteTurno &&
               !haEjecutadoOtraAccionEsteTurno &&
               !haRecibidoRecompensaStayStillEsteTurno;
    }

    
}
