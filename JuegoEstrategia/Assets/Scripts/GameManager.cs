
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;


[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public AudioSource buttonSound;
    public static GameManager instance;

    private bool turnoJugador = true;

    public bool partidaIniciada = true;  //porque tendra que iniciarse una vez terminemos con la tienda

    public GameObject btnSigTurno;
    public GameObject txtSigTurno;

    [SerializeField] private GameObject btnEvolucionar;

    public GameObject textoPensando;
    public GameObject textoMovRestantes;

    [Header("Contadores de monedas")]
    [SerializeField] private TextMeshProUGUI textoMonedas;
    [SerializeField] private TextMeshProUGUI textoMonedasJugador;
    [SerializeField] private TextMeshProUGUI textoMonedasIA;

    public Temporizador temporizador;

    [HideInInspector] public bool empezarAccionEnemiga = false;

    private GestorMonedas gestorMonedas;

    private bool interfazOculta = false;
    public CanvasGroup ui;
    public CanvasGroup textoOcultarUI;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("Hay más de un GameManager en la escena.");
            Destroy(gameObject);
            return;
        }

        instance = this;

        Debug.Log("GameManager inicializado correctamente.");
        textoOcultarUI.alpha = 0f;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Start()
    {
        BuscarGestorMonedas();
        ActualizarInterfaz();
        ActualizarContadoresMonedas();
    }

    private void OnEnable()
    {
        if (gestorMonedas != null)
            gestorMonedas.OnMonedasActualizadas += ActualizarContadoresMonedas;
    }

    private void OnDisable()
    {
        if (gestorMonedas != null)
            gestorMonedas.OnMonedasActualizadas -= ActualizarContadoresMonedas;
    }

    private void BuscarGestorMonedas()
    {
        if (ControlUnidades.instance == null)
            return;

        gestorMonedas = ControlUnidades.instance.gestorMonedas;

        if (gestorMonedas != null)
        {
            gestorMonedas.OnMonedasActualizadas -= ActualizarContadoresMonedas;
            gestorMonedas.OnMonedasActualizadas += ActualizarContadoresMonedas;
        }
    }

    private void Update()
    {
        if (empezarAccionEnemiga)
        {
            empezarAccionEnemiga = false;

            if (ControlUnidades.instance != null)
                ControlUnidades.instance.IniciarTurnoEnemigo();
        }
        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
        {
            if (interfazOculta)
            {
                interfazOculta = false;
                ui.alpha = 1f;
                ui.interactable = true;
                ui.blocksRaycasts = true;
                textoOcultarUI.alpha = 0f;

            }
            else
            {
                interfazOculta = true;
                ui.alpha = 0f;
                ui.interactable = false;
                ui.blocksRaycasts = false;
                textoOcultarUI.alpha = 0.7f;
            }
        }
    }

    private void LateUpdate()
    {
        if (gestorMonedas == null)
            BuscarGestorMonedas();

        ActualizarContadoresMonedas();
    }

    private void ActualizarContadoresMonedas()
    {
        if (gestorMonedas == null)
            return;

        int saldoJugador = gestorMonedas.ObtenerMonedas(true);
        int saldoIA = gestorMonedas.ObtenerMonedas(false);

        // Si hay dos textos asignados, mostramos ambos saldos.
        if (textoMonedasJugador != null)
            textoMonedasJugador.text = "Tus : " + saldoJugador;

        if (textoMonedasIA != null)
            textoMonedasIA.text = "IA: " + saldoIA;

        // Compatibilidad con la interfaz antigua de un solo texto.
        if (textoMonedas != null)
        {
            if (textoMonedasJugador == null &&
                textoMonedasIA == null)
            {
                int saldoActual = turnoJugador
                    ? saldoJugador
                    : saldoIA;

                textoMonedas.text = turnoJugador
                    ? "Tus: " + saldoActual
                    : "IA: " + saldoActual;
            }
        }
    }

    public void IniciarPartida()  //para cambiar de de la tienda a la partida/mapa
    {
        partidaIniciada = true;
        ActualizarInterfaz();
    }

    public void CambiarTurno()
    {
        buttonSound.Play();

        if (!partidaIniciada)  //si todavia no hemos iniciado la partida
        {
            return;  //salimos porque no necesitamos cambiar de turno
        }

        ControlUnidades control = ControlUnidades.instance;

        if (turnoJugador &&
            control != null &&
            control.movimientoEnCurso)
        {
            return;
        }

        // El jugador termina su turno:
        // recompensamos únicamente a las tropas que no han realizado
        // ninguna otra acción durante este turno.
        if (turnoJugador &&
            control != null &&
            gestorMonedas != null)
        {
            gestorMonedas.RecompensarTropasQuietas(
                control.tropasJugador,
                true
            );

            control.PrepararSiguienteTurnoJugador();
        }

        // La IA acaba de terminar su turno.
        // Mantenemos exactamente su sistema de recompensa actual.
        if (!turnoJugador &&
            control != null &&
            gestorMonedas != null)
        {
            gestorMonedas.RecompensarTropasQuietas(
                control.tropasEnemigas,
                false
            );
        }

        turnoJugador = !turnoJugador;

        ActualizarInterfaz();
        ActualizarContadoresMonedas();

        if (!turnoJugador && temporizador != null)
            temporizador.IniciarTemporizador();
    }


    private void ActualizarInterfaz()
    {
        //añadimos partidainiciada porque solo queremos que se vean fuera de la tienda
        if (btnSigTurno != null)
        {
            if (!partidaIniciada || !turnoJugador) {
                btnSigTurno.GetComponent<Button>().interactable = false;
                txtSigTurno.SetActive(false);
            }
            else {
                btnSigTurno.GetComponent<Button>().interactable = true;
                txtSigTurno.SetActive(true);
            }
        }
            //btnSigTurno.SetActive(partidaIniciada && turnoJugador);

        if (btnEvolucionar != null)
            btnEvolucionar.SetActive(partidaIniciada && turnoJugador);

        if (textoPensando != null)
            textoPensando.SetActive(partidaIniciada && !turnoJugador);

        if (textoMovRestantes != null)
            textoMovRestantes.SetActive(partidaIniciada && turnoJugador);
    }

    public bool TurnoJugador()
    {
        return turnoJugador;
    }
}
