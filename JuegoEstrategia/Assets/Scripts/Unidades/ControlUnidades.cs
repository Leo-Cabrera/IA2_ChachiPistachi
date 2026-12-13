
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Linq;

public class ControlUnidades : MonoBehaviour
{
    public static ControlUnidades instance;

    public EvaluadorTactico evaluador;

    [Header("Referencias")]
    public HexGrid grid;

    public List<UnidadHex> tropasJugador = new List<UnidadHex>();
    public List<UnidadHex> tropasEnemigas = new List<UnidadHex>();

    [Header("Indicadores de movimiento")]
    public GameObject prefabPuntoMovimiento;

    private List<GameObject> puntosMovimiento = new List<GameObject>();

    private Dictionary<HexTile, float> casillasAlcanzables;
    private UnidadHex unidadActual;

    [HideInInspector] public bool movimientoEnCurso = false;

    private bool unidadSeleccionada = false;
    private bool unidadesAliadasReiniciadas = false;
    private bool unidadesEnemigasReiniciadas = false;

    [Header("Interfaz")]
    public TMPro.TextMeshProUGUI textoPuntosMovimiento;

    public GestorMonedas gestorMonedas;

    private HashSet<GAgent> agentesPendientes = new HashSet<GAgent>();

    [HideInInspector] public bool esTurnoJugador = true;
    [HideInInspector] public bool unidadesColocadas = false;
    [HideInInspector] public bool turnoEnemigoEnCurso = false;

    public IAGlobal ia;  //referencia a la IA global

    [Header("Combate")]
    public GameObject btnAtacar;
    public GameObject imgAtacar;
    public GameObject btnCurar;
    public GameObject imgCurar;

    private UnidadHex objetivoSeleccionado;
    private UnidadHex objetivoCura;
    private UnidadHex curanderoActual;

    [HideInInspector] public int turnoActual = 0;

    private Coroutine efectoAtaque;

    [HideInInspector] public bool testigoEnemigos;

    [Header("Sonidos")]
    public AudioSource sonidoMov;
    public AudioSource sonidoEv;
    public AudioSource sonidoAtk;
    public AudioSource sonidoDaño;
    public AudioSource sonidoDerrota;
    public AudioSource sonidoVictoria;

    public GameObject pantallaDerrota;
    public GameObject pantallaVictoria;

    public GameObject musicaManager;

    public const int CosteEvolucion = 5;
    public float distanciaMinimaEnemigos = 3f;
    public float separacionEquipo = 2f;


    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        StartCoroutine(EsperarMapa());
    }

    
    private void Update()
    {
        // Comprobar que existe el GameManager.
        if (GameManager.instance == null || 
            !GameManager.instance.partidaIniciada)
            return;
        

        if (!GameManager.instance.TurnoJugador())
        {
            if (!unidadesAliadasReiniciadas)
                ReiniciarUnidadesAliadas();
        }
        else
        {
            if (!unidadesEnemigasReiniciadas)
                ReiniciarUnidadesEnemigas();
        }

        if (movimientoEnCurso)
            return;

        if (!GameManager.instance.TurnoJugador())
            return;

        if (Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame)
            return;
        
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        // condicionFinPartida();

        ActualizarTextoPuntos();

        Vector2 posicionMouse = Camera.main.ScreenToWorldPoint(
            Mouse.current.position.ReadValue()
        );

        Collider2D[] impactos =
            Physics2D.OverlapPointAll(posicionMouse);

        // Buscamos primero si hemos pulsado una unidad.
        UnidadHex unidadPulsada = null;

        foreach (Collider2D impacto in impactos)
        {
            UnidadHex unidad =
                impacto.GetComponentInParent<UnidadHex>();

            if (unidad != null)
            {
                unidadPulsada = unidad;
                break;
            }
        }

        // Si hemos pulsado una unidad aliada.
        if (unidadPulsada != null && unidadPulsada.esJugador)
        {
            if (objetivoSeleccionado != null)
            {
                objetivoSeleccionado.GetComponent<GlowUnidad>()
                    ?.SetGlow(false);

                objetivoSeleccionado = null;
            }

            if (unidadActual != null && unidadActual != unidadPulsada)
            {
                unidadActual.GetComponent<GlowUnidad>()
                    ?.SetGlow(false);
            }

            OcultarBotonAtacar();

            unidadActual = unidadPulsada;
            unidadSeleccionada = true;

            SaludPersonaje salud =
                unidadPulsada.GetComponent<SaludPersonaje>();

            curanderoActual = BuscarHappinyAdyacente(unidadActual);
            if(curanderoActual != null)
            {
                if(PuedeCurarObjetivo(curanderoActual, unidadActual))
                {
                    if (btnCurar != null)
                    {
                        objetivoCura = unidadActual;
                        btnCurar.GetComponent<Button>().interactable = true;
                        btnCurar.GetComponent<Image>().raycastTarget = true;
                        //btnCurar.SetActive(true);
                        imgCurar.SetActive(true);
                    }
                    else OcultarBotonCurar();
                }
            }
            
            

            if (salud != null && ControladorVida.Instancia != null)
            {
                ControladorVida.Instancia.SeleccionarPersonaje(salud);
            }

            if (!unidadPulsada.yaSeHaMovido &&
                unidadPulsada.puntosMovimientoRestantes > 0)
            {
                MostrarCasillasMovimiento(unidadPulsada);
            }
            else
            {
                LimpiarPuntosMovimiento();

                unidadPulsada.GetComponent<GlowUnidad>()
                    ?.SetGlow(true);

                casillasAlcanzables = null;
                ActualizarTextoPuntos();
            }

            return;
        }

        // Si hemos pulsado un enemigo.
        if (unidadPulsada != null && !unidadPulsada.esJugador)
        {
            if (objetivoSeleccionado != null &&
                objetivoSeleccionado != unidadPulsada)
            {
                objetivoSeleccionado.GetComponent<GlowUnidad>()
                    ?.SetGlow(false);
            }
            OcultarBotonCurar();
            objetivoSeleccionado = unidadPulsada;

            objetivoSeleccionado.GetComponent<GlowUnidad>()
                ?.SetGlow(true);

            SaludPersonaje salud =
                objetivoSeleccionado.GetComponent<SaludPersonaje>();

            if (salud != null && ControladorVida.Instancia != null)
            {
                ControladorVida.Instancia.SeleccionarPersonaje(salud);
            }

            if (unidadActual != null &&
                PuedeAtacarObjetivo(unidadActual, objetivoSeleccionado))
            {
                if (btnAtacar != null)
                {
                    btnAtacar.GetComponent<Button>().interactable = true;
                    btnAtacar.GetComponent<Image>().raycastTarget = true;
                    //btnAtacar.SetActive(true);
                    imgAtacar.SetActive(true);
                }
            }
            else
            {
                if (btnAtacar != null)
                {
                    btnAtacar.GetComponent<Button>().interactable = false;
                    btnAtacar.GetComponent<Image>().raycastTarget = false;
                    //btnAtacar.SetActive(false);
                    imgAtacar.SetActive(false);
                }

            }

            

            return;
        }

        // Si hemos pulsado una casilla alcanzable, movemos la unidad.
        if (unidadSeleccionada && unidadActual != null && !unidadActual.yaHaAtacadoEsteTurno)
        {
            foreach (Collider2D impacto in impactos)
            {
                HexTile casilla =
                    impacto.GetComponentInParent<HexTile>();

                if (casilla != null &&
                    casillasAlcanzables != null &&
                    casillasAlcanzables.ContainsKey(casilla))
                {
                    movimientoEnCurso = true;

                    unidadActual.yaSeHaMovido = true;
                    unidadesAliadasReiniciadas = false;

                    unidadActual.GetComponent<GlowUnidad>()
                        ?.SetGlow(false);

                    StartCoroutine(
                        MoverUnidad(unidadActual, casilla)
                    );

                    unidadSeleccionada = false;
                    LimpiarPuntosMovimiento();

                    return;
                }
            }
        }

        // Si hemos pulsado cualquier otra cosa, deseleccionamos.
        if (objetivoSeleccionado != null)
        {
            objetivoSeleccionado.GetComponent<GlowUnidad>()
                ?.SetGlow(false);

            objetivoSeleccionado = null;
        }

        if (unidadActual != null)
        {
            unidadActual.GetComponent<GlowUnidad>()
                ?.SetGlow(false);
        }

        unidadActual = null;
        unidadSeleccionada = false;

        OcultarBotonAtacar();
        OcultarBotonCurar();
        LimpiarPuntosMovimiento();

        if (ControladorVida.Instancia != null)
            ControladorVida.Instancia.DeseleccionarPersonaje();
    }

    /*
    public void Evolucionar()
    {
        //solo podemos evolucionar una tropa propia seleccionada, que no se este moviendo durante nuestro turno, no durante el de la IA
        if (!GameManager.instance.TurnoJugador() || movimientoEnCurso ||
            !unidadSeleccionada || unidadActual == null || !unidadActual.esJugador ||
            unidadActual.yaSeHaMovido || unidadActual.seHaDesplazadoEsteTurno ||
            unidadActual.yaHaAtacadoEsteTurno)
        {
            return;
        }

        sonidoEv.Play();

        DatosTropa datos = unidadActual.datosTropa; //guardamos la referencia de los datos de la tropa

        //guardamos la referencia del componente CambiarSprites, la necesitaremos para poder cambiar el render
        CambiarSprites sprites = unidadActual.GetComponent<CambiarSprites>();

        //Si falta alg�n componente necesario o la unidad ya est� en nivel 2, el m�todo termina sin gastar monedas
        if (datos == null || sprites == null || gestorMonedas == null ||
            datos.nivel < 0 || datos.nivel >= 2)
        {
            return;
        }

        //vamos a comprobar que haya una siguiente forma, si el pokemon es de nivel 0 con su sprite inicial,
        //el siguiente que se vera sera sprite2, sino, no es nivel 0 pues el siguiente sera sprite3. 
        Sprite siguiente = datos.nivel == 0 ? sprites.sprite2 : sprites.sprite3;

        //para comprobar que siguiente apunta a un sprite asignado, si no hay sprite es null y no cobramos
        if (siguiente == null)
        {
            Debug.LogWarning("Falta el sprite de la siguiente evoluci�n.");
            return;
        }

        //si no tenemos monedas suficientes para pagar la evolucion (5 monedas)
        if (!gestorMonedas.GastarMonedas(unidadActual.esJugador, 5))
        {
            Debug.Log("No hay monedas suficientes para evolucionar.");
            return;
        }

        datos.nivel++;  // Sumamos un nivel a la tropa
        MovimientoHex movimiento = GetComponent<MovimientoHex>();
        unidadActual.puntosMovimientoMaximos = movimiento.pesosTerreno.ObtenerPresupuesto(datos);
        sprites.ActualizarSpriteSegunNivel();  // Actualizamos el sprite
        unidadActual.haEvolucionado = true;  //se cambia a true porque inicialmente estaba en false
        unidadActual.RegistrarAccionGOAP(false);

        //la evoluci�n consume la acci�n de esta tropa, asi que no gana monedas aunque este en el mismo lugar y tampoco se mueve
        unidadActual.yaSeHaMovido = true;
        unidadActual.puntosMovimientoRestantes = 0;

        unidadSeleccionada = false;  //ya no se podra seleccionar
        LimpiarPuntosMovimiento();  //quitamos los marcadores de las casillas a las que podiamos ir
        unidadActual.GetComponent<GlowUnidad>()?.SetGlow(false);  //apagamos el brillo de seleccion
        ActualizarColorUnidad(unidadActual);  //ense�amos la tropa en gris
        ActualizarTextoPuntos();  //actualizamos los puntos en los que podemos movernos que ahora seran 0

        //en el pr�ximo turno, recuperar� movimiento seg�n su nuevo nivel
        unidadesAliadasReiniciadas = false;
    }*/


    public void Evolucionar()
    {
        if (!unidadSeleccionada || unidadActual == null || !unidadActual.esJugador)
            return;

        if (!IntentarEvolucionar(unidadActual))
            return;

        unidadSeleccionada = false;
        LimpiarPuntosMovimiento();
        unidadActual.GetComponent<GlowUnidad>()?.SetGlow(false);
        OcultarBotonAtacar();
        ActualizarTextoPuntos();
        unidadesAliadasReiniciadas = false;
    }

    public bool PuedeEvolucionar(UnidadHex unidad)
    {
        if (unidad == null || movimientoEnCurso || gestorMonedas == null ||
            unidad.yaSeHaMovido || unidad.seHaDesplazadoEsteTurno ||
            unidad.yaHaAtacadoEsteTurno)
        {
            return false;
        }

        if (unidad.esJugador)
        {
            if (GameManager.instance == null || !GameManager.instance.TurnoJugador())
                return false;
        }
        else if (!turnoEnemigoEnCurso)
        {
            return false;
        }

        DatosTropa datos = unidad.datosTropa;
        CambiarSprites sprites = unidad.GetComponent<CambiarSprites>();
        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (datos == null || datos.nivel < 0 || datos.nivel >= 2 ||
            sprites == null || movimiento == null || movimiento.pesosTerreno == null)
        {
            return false;
        }

        Sprite siguiente = datos.nivel == 0 ? sprites.sprite2 : sprites.sprite3;

        return siguiente != null &&
               gestorMonedas.ObtenerMonedas(unidad.esJugador) >= CosteEvolucion;
    }

    public bool IntentarEvolucionar(UnidadHex unidad)
    {
        if (!PuedeEvolucionar(unidad))
            return false;

        if (!gestorMonedas.GastarMonedas(unidad.esJugador, CosteEvolucion))
            return false;

        DatosTropa datos = unidad.datosTropa;
        datos.nivel++;

        MovimientoHex movimiento = GetComponent<MovimientoHex>();
        unidad.puntosMovimientoMaximos = movimiento.pesosTerreno.ObtenerPresupuesto(datos);
        unidad.GetComponent<CambiarSprites>().ActualizarSpriteSegunNivel();

        unidad.haEvolucionado = true;
        unidad.yaSeHaMovido = true;
        unidad.puntosMovimientoRestantes = 0;
        unidad.RegistrarAccionGOAP(false);

        ActualizarColorUnidad(unidad);

        if (sonidoEv != null)
            sonidoEv.Play();

        Debug.Log($"[EVOLUCIÓN] {datos.nombreTropa} ({(unidad.esJugador ? "Jugador" : "IA")}) " +
                  $"sube al nivel {datos.nivel} por {CosteEvolucion} monedas.");

        return true;
    }

    private IEnumerator EsperarMapa()
    {
        yield return new WaitUntil(
            () => grid != null && grid.mapaCreado && 
                  GameManager.instance.partidaIniciada
                  //comprobamos que inicia la partida (ya hemos comprado) antes de continuar con el metodo
        );

        foreach (UnidadHex unidad in tropasJugador)
            ColocarUnidad(unidad);

        foreach (UnidadHex unidad in tropasEnemigas)
            ColocarUnidad(unidad);

        ReiniciarUnidadesAliadas();
        ReiniciarUnidadesEnemigas();

        GetComponent<MapaInfluencia>()
            ?.CalcularMapaInfluencia();
        unidadesColocadas = true;
    }

    private bool EstaDentroDeZonaSegura(HexTile casilla)
    {
        Vector3 posicion = Camera.main.WorldToViewportPoint(casilla.transform.position);

        float margen = 0.15f;

        return posicion.x >= margen && posicion.x <= 1f - margen && posicion.y >= margen && posicion.y <= 1f - margen;
    }


    private bool EstaLejosDelJugador(UnidadHex unidad, HexTile casilla)
    {
        if (unidad.esJugador)
            return true;

        foreach (UnidadHex aliada in tropasJugador)
        {
            if (aliada != null &&
                Vector2.Distance(aliada.transform.position, casilla.transform.position) < distanciaMinimaEnemigos)
                return false;
        }

        return true;
    }


    private bool EstaSeparadaDeSuEquipo(UnidadHex unidad, HexTile casilla)
    {
        List<UnidadHex> equipo = unidad.esJugador ? tropasJugador : tropasEnemigas;

        foreach (UnidadHex companera in equipo)
        {
            // Solo miramos las que ya se han colocado (las anteriores en la lista).
            if (companera == unidad)
                break;

            if (companera != null &&
                Vector2.Distance(companera.transform.position, casilla.transform.position) < separacionEquipo)
                return false;
        }

        return true;
    }

    private void ColocarUnidad(UnidadHex unidad)
    {
        if (unidad == null)
        {
            Debug.LogError("No se ha asignado una unidad.");
            return;
        }

        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (movimiento == null)
        {
            Debug.LogError("No se ha encontrado MovimientoHex.");
            return;
        }

        HexTile[,] todasLasCasillas = grid.ObtenerTodasLasCasillas();
        int ancho = todasLasCasillas.GetLength(0);
        int alto = todasLasCasillas.GetLength(1);

        for (int i = 0; i < alto; i++)
        {
            // Jugador desde abajo, enemigos desde arriba.
            int y = unidad.esJugador ? i : alto - 1 - i;

            for (int x = 0; x < ancho; x++)
            {
                HexTile candidata = todasLasCasillas[x, y];

                if (candidata == null || !candidata.esTransitable || candidata.monedaEnCasilla != null ||
                !EstaDentroDeZonaSegura(candidata) ||
                !EstaLejosDelJugador(unidad, candidata) ||
                !EstaSeparadaDeSuEquipo(unidad, candidata) ||   
                movimiento.EstaOcupada(candidata, unidad) ||
                !TieneMovimientoDisponible(unidad, candidata))
                continue;

                unidad.coordenadaX = candidata.coordenadaX;
                unidad.coordenadaY = candidata.coordenadaY;
                unidad.transform.position = candidata.transform.position;
                return;
            }
        }

        Debug.LogError("No se ha encontrado posición inicial para " + unidad.name);
    }

    private bool TieneMovimientoDisponible(UnidadHex unidad, HexTile casilla)
    { 
        if (unidad == null || casilla == null)
            return false;

        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (movimiento == null || movimiento.pesosTerreno == null)
            return false;

        int limiteCasilla = movimiento.pesosTerreno.ObtenerLimiteTerreno(
            unidad.datosTropa,
            casilla.tipoTerreno
        );

        if (limiteCasilla <= 0)
            return false;

        List<HexTile> vecinas = movimiento.ObtenerVecinas(casilla);

        foreach (HexTile vecina in vecinas)
        {
            if (vecina == null || !vecina.esTransitable)
                continue;

            if (movimiento.EstaOcupada(vecina, unidad))
                continue;

            int limite = movimiento.pesosTerreno.ObtenerLimiteTerreno(
                unidad.datosTropa,
                vecina.tipoTerreno
            );

            if (limite <= 0)
                continue;

            return true;
        }

        return false;
    }

    private void MostrarCasillasMovimiento(UnidadHex unidad)
    {
        LimpiarPuntosMovimiento();

        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (unidadActual != null)
        {
            unidadActual.GetComponent<GlowUnidad>()
                ?.SetGlow(false);
        }

        unidadActual = unidad;

        unidadActual.GetComponent<GlowUnidad>()
            ?.SetGlow(true);

        ActualizarTextoPuntos();

        casillasAlcanzables =
            movimiento.CalcularCasillasAlcanzables(
                unidad,
                unidad.puntosMovimientoRestantes
            );

        foreach (var elemento in casillasAlcanzables)
        {
            HexTile casilla = elemento.Key;

            if (casilla.coordenadaX == unidad.coordenadaX &&
                casilla.coordenadaY == unidad.coordenadaY)
                continue;

            GameObject punto = Instantiate(
                prefabPuntoMovimiento,
                casilla.transform.position,
                Quaternion.identity
            );

            puntosMovimiento.Add(punto);
        }
    }

    private void LimpiarPuntosMovimiento()
    {
        foreach (GameObject punto in puntosMovimiento)
            Destroy(punto);

        puntosMovimiento.Clear();
    }

    // NUEVO: calcula el coste entero de entrar en una casilla.
    // Como UnidadHex utiliza puntos de movimiento enteros,
    // redondeamos hacia arriba los costes decimales.
    public int ObtenerCosteMovimiento(
        UnidadHex unidad,
        HexTile destino)
    {
        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (movimiento == null ||
            movimiento.pesosTerreno == null ||
            unidad == null ||
            destino == null)
            return int.MaxValue;

        float coste = movimiento.pesosTerreno.ObtenerCoste(
            unidad.datosTropa,
            destino.tipoTerreno
        );

        if (coste <= 0)
            return int.MaxValue;

        return Mathf.Max(1, Mathf.CeilToInt(coste));
    }

    public IEnumerator MoverRutaGOAP(UnidadHex unidad, List<HexTile> ruta)
    {
        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (movimiento == null || unidad == null || ruta == null ||
            ruta.Count <= 1 || unidad.puntosMovimientoRestantes <= 0)
        {
            yield break;
        }

        if (movimiento.UsaLimitesPorTerreno(unidad.datosTropa))
        {
            Dictionary<HexTile, float> alcanzables =
                movimiento.CalcularCasillasAlcanzables(
                    unidad, unidad.puntosMovimientoRestantes);

            for (int i = ruta.Count - 1; i >= 1; i--)
            {
                HexTile destino = ruta[i];

                if (destino == null || !alcanzables.ContainsKey(destino))
                    continue;

                movimientoEnCurso = true;
                yield return StartCoroutine(MoverUnidad(unidad, destino));
                break;
            }
        }
        else
        {
            for (int i = 1; i < ruta.Count; i++)
            {
                HexTile destino = ruta[i];
                int coste = ObtenerCosteMovimiento(unidad, destino);

                if (coste == int.MaxValue || coste > unidad.puntosMovimientoRestantes)
                    break;

                movimientoEnCurso = true;
                yield return StartCoroutine(MoverUnidad(unidad, destino));
            }
        }
    }

   public IEnumerator MoverUnidad(UnidadHex unidad, HexTile destino)
   {
        if (unidad == null || destino == null)
        {
            movimientoEnCurso = false;
            yield break;
        }

        if (unidad.datosTropa.tipoTropa == TipoTropa.Oshawott || unidad.datosTropa.tipoTropa == TipoTropa.Fennekin || unidad.datosTropa.tipoTropa == TipoTropa.Turtwig)
        {
            yield return StartCoroutine(MoverUnidadPorRuta(unidad, destino));
            yield break;
        }

        // NUEVO: calculamos el coste antes de mover.
        int costeMovimiento = ObtenerCosteMovimiento(
            unidad,
            destino
        );

        if (costeMovimiento == int.MaxValue ||
            costeMovimiento > unidad.puntosMovimientoRestantes)
        {
            movimientoEnCurso = false;
            yield break;
        }

        Vector3 posicionInicial = unidad.transform.position;
        Vector3 posicionFinal = destino.transform.position;

        float duracion = 0.3f;
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;

            float progreso = tiempo / duracion;

            unidad.transform.position = Vector3.Lerp(
                posicionInicial,
                posicionFinal,
                progreso
            );

            yield return null;
        }

        unidad.transform.position = posicionFinal;

        //INICIO SONIDO
        sonidoMov.Play();
        //FIN SONIDO

        //comparamos la casilla de origen con la de destino
        if (unidad.coordenadaX != destino.coordenadaX ||
            unidad.coordenadaY != destino.coordenadaY)
        {
            unidad.seHaDesplazadoEsteTurno = true;
        }

        unidad.coordenadaX = destino.coordenadaX;
        unidad.coordenadaY = destino.coordenadaY;

        Debug.Log("PRUEBA 1: El movimiento ha terminado. Unidad: " + unidad.name);

        // Comprobar si existe el gestor de refugios.
        if (GestorRefugios.Instancia != null)
        {
            Debug.Log("PRUEBA 2: Se ha encontrado el GestorRefugios.");

            GestorRefugios.Instancia.ComprobarLlegada(
                unidad,
                destino
            );
        }
        else
        {
            Debug.LogError("PRUEBA 2: NO se encuentra GestorRefugios.Instancia.");
        }

        if (unidad.esJugador)
        {
            unidad.RegistrarAccionGOAP(false);
        }

        // NUEVO: descontamos el coste real del terreno.
        unidad.puntosMovimientoRestantes -= costeMovimiento;

        unidad.puntosMovimientoRestantes = Mathf.Max(
            0,
            unidad.puntosMovimientoRestantes
        );

        if (unidad.puntosMovimientoRestantes <= 0)
            ActualizarColorUnidad(unidad);

        GetComponent<MapaInfluencia>()
            ?.CalcularMapaInfluencia();

        // Se conserva la recogida de monedas existente.
        if (gestorMonedas != null)
            gestorMonedas.RecogerMoneda(destino, unidad);

        ActualizarTextoPuntos();

        movimientoEnCurso = false;
    }

    private IEnumerator MoverUnidadPorRuta(UnidadHex unidad, HexTile destino)
    {
        MovimientoHex movimiento = GetComponent<MovimientoHex>();
        movimiento.CalcularCasillasAlcanzables(unidad, unidad.puntosMovimientoRestantes);
        List<HexTile> ruta = movimiento.ObtenerRutaMovimiento(destino);

        if (ruta == null || ruta.Count <= 1)
        {
            movimientoEnCurso = false;
            yield break;
        }

        for (int i = 1; i < ruta.Count; i++)
        {
            sonidoMov.Play();
            HexTile casilla = ruta[i];

            Vector3 inicio = unidad.transform.position;
            Vector3 final = casilla.transform.position;

            float duracion = 0.3f;
            float tiempo = 0f;

            while (tiempo < duracion)
            {
                tiempo += Time.deltaTime;
                unidad.transform.position = Vector3.Lerp(inicio, final, tiempo / duracion);
                yield return null;
            }

            unidad.transform.position = final;
            unidad.coordenadaX = casilla.coordenadaX;
            unidad.coordenadaY = casilla.coordenadaY;

            if (gestorMonedas != null)
                gestorMonedas.RecogerMoneda(casilla, unidad);
        }

        if (GestorRefugios.Instancia != null)
        {
            GestorRefugios.Instancia.ComprobarLlegada(unidad, destino);
        }

        unidad.seHaDesplazadoEsteTurno = true;
        unidad.puntosMovimientoRestantes = 0;

        if (unidad.esJugador)
            unidad.RegistrarAccionGOAP(false);

        ActualizarColorUnidad(unidad);
        GetComponent<MapaInfluencia>()?.CalcularMapaInfluencia();
        ActualizarTextoPuntos();

        movimientoEnCurso = false;
    }

    private void ActualizarTextoPuntos()
    {
        if (unidadActual != null &&
            textoPuntosMovimiento != null)
        {
            textoPuntosMovimiento.text =
                "Movimiento: " +
                unidadActual.puntosMovimientoRestantes;
        }
    }
    public void IniciarTurnoEnemigo()
    {
        StartCoroutine(RutinaTurnoEnemigo());
    }

    private IEnumerator RutinaTurnoEnemigo()
    {
        if (turnoEnemigoEnCurso)
            yield break;
        turnoActual++;
        OcultarBotonAtacar();
        OcultarBotonCurar();

        //refrescar blackboard
        Blackboard.Instancia.LimpiarTurno();
        //Blackboard.Instancia.TodosTerminaron(tropasEnemigas);
        Blackboard.Instancia.ActualizarPercepcion(
            tropasEnemigas,
            tropasJugador,
            grid,
            evaluador,
            turnoActual
        );
        //


        unidadSeleccionada = false;

        if (ControladorVida.Instancia != null)
        {
            ControladorVida.Instancia.DeseleccionarPersonaje();
        }

        if (unidadActual != null)
        {
            unidadActual.GetComponent<GlowUnidad>()
                ?.SetGlow(false);
        }

        LimpiarPuntosMovimiento();

        turnoEnemigoEnCurso = true;

        ReiniciarUnidadesEnemigas();

        if (tropasEnemigas.Count == 0 ||
            tropasJugador.Count == 0)
        {
            TerminarTurnoEnemigo();
            yield break;
        }

        esTurnoJugador = false;

        if (ia != null)  //mientras este la referencia asignada 
        {
            ia.ElegirEstado(); 
        }

        // NUEVO: limpiamos posibles agentes pendientes de un turno anterior.
        agentesPendientes.Clear();

        foreach (UnidadHex enemigo in tropasEnemigas)
        {
            if (enemigo == null)
                continue;

            GAgent agente = enemigo.GetComponent<GAgent>();

            if (agente == null)
            {
                Debug.LogWarning(
                    enemigo.name + " no tiene un GAgent."
                );

                continue;
            }

            agentesPendientes.Add(agente);
            //agente.OnTurnFinished += OnAgenteTurnFinished;
        }

        if (agentesPendientes.Count == 0)
        {
            TerminarTurnoEnemigo();
            yield break;
            
        }

        List<GAgent> ordenTurno = new List<GAgent>(agentesPendientes);

        if (ia != null && gestorMonedas != null &&
            gestorMonedas.ObtenerMonedas(false) >= CosteEvolucion)
        {
            ordenTurno = ordenTurno
                .OrderByDescending(agente => ia.PuntuarEvolucion(agente.GetComponent<UnidadHex>()))
                .ToList();
        }

        // Recorremos una copia para evitar errores si un agente
        // termina su turno y se elimina del HashSet original.
        //foreach (GAgent agente in new List<GAgent>(agentesPendientes))
        foreach (GAgent agente in ordenTurno)
        {
            if (agente == null) continue;

            bool terminado = false;
            System.Action<GAgent> handler = a => { if (a == agente) terminado = true; };

            agente.OnTurnFinished += handler;
            agente.StartTurn();

            float espera = 0f;
            while (!terminado && espera < 15f)
            {
                espera += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(1.5f);

            if (!terminado)
                Debug.LogError("[TURNO] " + agente.name + " no cerró su turno.");;
        }
        TerminarTurnoEnemigo();
    }

    private void OnAgenteTurnFinished(GAgent agente)
    {
        if (agente == null)
            return;

        agente.OnTurnFinished -= OnAgenteTurnFinished;

        agentesPendientes.Remove(agente);

        if (agentesPendientes.Count == 0)
            TerminarTurnoEnemigo();
    }

    
    private void TerminarTurnoEnemigo()
    {
        if (!turnoEnemigoEnCurso)
            return;

        turnoEnemigoEnCurso = false;
        esTurnoJugador = true;
        Blackboard.Instancia.SanearReclamos();
        GameManager.instance.CambiarTurno();
    }


    private void ReiniciarUnidadesAliadas()
    {
        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        foreach (UnidadHex unidad in tropasJugador)
        {
            if (unidad == null)
                continue;

            int presupuesto =
                movimiento.pesosTerreno.ObtenerPresupuesto(
                    unidad.datosTropa
                );

            unidad.puntosMovimientoMaximos = presupuesto;
            unidad.puntosMovimientoRestantes = presupuesto;
            unidad.yaSeHaMovido = false;
            unidad.seHaDesplazadoEsteTurno = false;

            // Reiniciar el registro de recompensas del jugador.
            unidad.ReiniciarRegistroAccionesGOAP();

            ActualizarColorUnidad(unidad);
        }

        unidadesAliadasReiniciadas = true;

        ActualizarTextoPuntos();
    }

    private void ReiniciarUnidadesEnemigas()
    {
        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        foreach (UnidadHex unidad in tropasEnemigas)
        {
            if (unidad == null)
                continue;

            int presupuesto =
                movimiento.pesosTerreno.ObtenerPresupuesto(
                    unidad.datosTropa
                );

            unidad.puntosMovimientoMaximos = presupuesto;
            unidad.puntosMovimientoRestantes = presupuesto;
            unidad.yaSeHaMovido = false;
            unidad.seHaDesplazadoEsteTurno = false;
            unidad.yaHaAtacadoEsteTurno = false;

            ActualizarColorUnidad(unidad);
        }

        unidadesEnemigasReiniciadas = true;
    }

    private void ActualizarColorUnidad(UnidadHex unidad)
    {
        SpriteRenderer sr =
            unidad.GetComponentInChildren<SpriteRenderer>();

        if (sr == null)
            return;

        sr.color = unidad.yaSeHaMovido
            ? Color.gray
            : Color.white;
    }

    public void PrepararSiguienteTurnoJugador()
    {
        // Fuerza el reinicio de las tropas aliadas cuando termine
        // el turno del jugador y comience el de la IA.
        unidadesAliadasReiniciadas = false;
    }

    public bool EjecutarAtaque(UnidadHex atacante, UnidadHex objetivo)
    {
        if (atacante == null || objetivo == null)
            return false;

        if (atacante.esJugador == objetivo.esJugador)
            return false;

        if (atacante.yaHaAtacadoEsteTurno ||
            (atacante.yaSeHaMovido && !atacante.seHaDesplazadoEsteTurno))
        {
            return false;
        }

        SaludPersonaje saludObjetivo = objetivo.GetComponent<SaludPersonaje>();

        if (saludObjetivo == null || saludObjetivo.vidaActual <= 0)
            return false;

        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (movimiento == null || grid == null)
            return false;

        HexTile casillaAtacante = grid.ObtenerCasilla(atacante.coordenadaX, atacante.coordenadaY );

        HexTile casillaObjetivo = grid.ObtenerCasilla( objetivo.coordenadaX, objetivo.coordenadaY);

        if (casillaAtacante == null || casillaObjetivo == null)
            return false;

        List<HexTile> vecinas = movimiento.ObtenerVecinas(casillaAtacante);

        if (!vecinas.Contains(casillaObjetivo))
        {
            Debug.Log("El enemigo está fuera del alcance.");
            return false;
        }

        int dañoFinal = CalcularDañoAtaque(atacante, objetivo);

        if (dañoFinal <= 0)
        {
            Debug.Log("Esta unidad no puede atacar.");
            return false;
        }

        saludObjetivo.RecibirAtaque(dañoFinal);
        atacante.yaHaAtacadoEsteTurno = true;

        if (atacante.esJugador) {
            sonidoAtk.Play();
        } else {
            sonidoDaño.Play();
        }

        Debug.Log("Daño realizado: " + dañoFinal);

        atacante.yaHaAtacadoEsteTurno = true;

        Debug.Log(atacante.datosTropa.nombreTropa + " ha atacado a " + objetivo.datosTropa.nombreTropa);
        EfectoAtaque(objetivo.transform.position, atacante);
        return true;
    }

    //lo vamos a usar para ver si la ia tiene ventaja de tipo frente al rival
    public bool TieneVentajaTipo(TipoTropa atacante, TipoTropa objetivo)
    {
        switch (atacante)  //por ejemplo el atacante es turtwig
        {
            case TipoTropa.Fennekin:  //saqui no entra porque atacante no es fennekin
                return objetivo == TipoTropa.Turtwig;

            case TipoTropa.Turtwig:  //entra aqui
                return objetivo == TipoTropa.Oshawott;  //si el objetivo es osahowtt devuelve true porque tiene ventaja, sino false

            case TipoTropa.Oshawott:
                return objetivo == TipoTropa.Fennekin;

            default:
                return false;  //si fuese timburr porque ninguno entra en su tipo 
        }
    }

    public int CalcularDañoAtaque(UnidadHex atacante, UnidadHex objetivo)
    {
        int nivel = atacante.datosTropa.nivel;
        int dañoBase = atacante.dañoAtaque;



        // Daño fijo según el nivel.
        int dañoNormal = dañoBase + (nivel * 5);
        int dañoVentaja = 15 + (nivel * 5);
        int dañoDesventaja = 5 + (nivel * 5);

        /*comentamos todo esto porque para que sea mas sencillo hemos creado el metodo de ver si el tipo da o no ventaja
        bool tieneVentaja = false;
        bool tieneDesventaja = false;

        switch (atacante.datosTropa.tipoTropa)
        {
            case TipoTropa.Timbur:
                return Mathf.RoundToInt(dañoNormal * 1.4f);

            case TipoTropa.Fennekin:
                if (objetivo.datosTropa.tipoTropa == TipoTropa.Turtwig)
                    tieneVentaja = true;
                else if (objetivo.datosTropa.tipoTropa == TipoTropa.Oshawott)
                    tieneDesventaja = true;
                break;

            case TipoTropa.Turtwig:
                if (objetivo.datosTropa.tipoTropa == TipoTropa.Oshawott)
                    tieneVentaja = true;
                else if (objetivo.datosTropa.tipoTropa == TipoTropa.Fennekin)
                    tieneDesventaja = true;
                break;

            case TipoTropa.Oshawott:
                if (objetivo.datosTropa.tipoTropa == TipoTropa.Fennekin)
                    tieneVentaja = true;
                else if (objetivo.datosTropa.tipoTropa == TipoTropa.Turtwig)
                    tieneDesventaja = true;
                break;
            case TipoTropa.Happiny:
                return dañoNormal;
        }

        if (tieneVentaja)
            return dañoVentaja;

        if (tieneDesventaja)
            return dañoDesventaja;

        return dañoNormal;*/


        //nos guardamos los datos de atacante y objetivo
        TipoTropa tipoAtacante = atacante.datosTropa.tipoTropa;
        TipoTropa tipoObjetivo = objetivo.datosTropa.tipoTropa;

        if (tipoAtacante == TipoTropa.Timbur)  //si es timburr como no tiene ventaja y ataca a todo igual hacemos el calculo de fuerza
            return Mathf.RoundToInt(dañoNormal * 1.4f);

        if (TieneVentajaTipo(tipoAtacante, tipoObjetivo))  //si la ia tiene ventaja sobre el rival atacamos con el daño amplificado
            return dañoVentaja;

        if (TieneVentajaTipo(tipoObjetivo, tipoAtacante)) //si el rival tiene ventaja sobre nosotros aplicamos menor daño
            return dañoDesventaja;

        return dañoNormal;  //si ambas devuelven false, pues aplicariamos daño normal sin mejorar ni nada
    }


    private void OcultarBotonAtacar()
    {
        if (btnAtacar != null)
        {
            btnAtacar.GetComponent<Button>().interactable = false;
            btnAtacar.GetComponent<Image>().raycastTarget = false;
            //btnAtacar.SetActive(false);
            imgAtacar.SetActive(false);
        }

        objetivoSeleccionado = null;
    }
    private void OcultarBotonCurar()
    {
        if (btnCurar != null)
        {
            btnCurar.GetComponent<Button>().interactable = false;
            btnCurar.GetComponent<Image>().raycastTarget = false;
            //btnCurar.SetActive(false);
            imgCurar.SetActive(false);
        }

        objetivoSeleccionado = null;
    }

    public void AtacarObjetivoSeleccionado()
    {
        Debug.Log("BOTÓN ATACAR PULSADO");

        if (unidadActual == null)
        {
            Debug.LogError("No hay atacante seleccionado.");
            return;
        }

        if (objetivoSeleccionado == null)
        {
            Debug.LogError("No hay objetivo seleccionado.");
            return;
        }

        Debug.Log("Atacante: " + unidadActual.name);
        Debug.Log("Objetivo: " + objetivoSeleccionado.name);

        if (!PuedeAtacarObjetivo(unidadActual, objetivoSeleccionado))
        {
            Debug.LogWarning("No se puede atacar a este objetivo.");
            return;
        }

        bool ataqueRealizado = EjecutarAtaque(
            unidadActual,
            objetivoSeleccionado
        );

        if (!ataqueRealizado)
        {
            Debug.LogError("EjecutarAtaque ha devuelto false.");
            return;
        }

        Debug.Log("¡ATAQUE REALIZADO CORRECTAMENTE!");

        objetivoSeleccionado.GetComponent<GlowUnidad>()
            ?.SetGlow(false);

        OcultarBotonAtacar();

        unidadActual.yaSeHaMovido = true;
        unidadActual.puntosMovimientoRestantes = 0;
        unidadSeleccionada = false;
        LimpiarPuntosMovimiento();
        ActualizarColorUnidad(unidadActual);
        ActualizarTextoPuntos();

        if (ControladorVida.Instancia != null)
            ControladorVida.Instancia.DeseleccionarPersonaje();
    }

    //lo cambio a public para que gagent tambien pueda usar este metodo
    public bool PuedeAtacarObjetivo( UnidadHex atacante, UnidadHex objetivo)
    {
        if (atacante == null || objetivo == null)
            return false;

        if (atacante.esJugador == objetivo.esJugador)
            return false;

        if (atacante.yaHaAtacadoEsteTurno ||
            (atacante.yaSeHaMovido && !atacante.seHaDesplazadoEsteTurno))
        {
            return false;
        }

        if (atacante.datosTropa == null ||
            objetivo.datosTropa == null)
            return false;

        if (atacante.datosTropa.tipoTropa == TipoTropa.Happiny)
            return false;

        SaludPersonaje salud =
            objetivo.GetComponent<SaludPersonaje>();

        if (salud == null || salud.vidaActual <= 0)
            return false;

        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (movimiento == null || grid == null)
            return false;

        HexTile casillaAtacante = grid.ObtenerCasilla(
            atacante.coordenadaX,
            atacante.coordenadaY
        );

        HexTile casillaObjetivo = grid.ObtenerCasilla(
            objetivo.coordenadaX,
            objetivo.coordenadaY
        );

        if (casillaAtacante == null || casillaObjetivo == null)
            return false;

        return movimiento.ObtenerVecinas(casillaAtacante)
            .Contains(casillaObjetivo);
    }
    private void EfectoAtaque(Vector3 posicionObjetivo, UnidadHex posicionAtacante)
    {
        
        if (efectoAtaque != null) StopCoroutine(efectoAtaque);
        efectoAtaque = StartCoroutine(Golpe(posicionObjetivo, posicionAtacante));
    }

    private IEnumerator Golpe(Vector3 objetivo, UnidadHex atacante)
    {
        Transform visual = atacante.transform;
        Vector3 baseLocal = visual.localPosition;
        float distancia = 0.35f;
        float ida = 0.08f;
        float pausa = 0.04f;
        float vuelta = 0.16f;

        Transform posicionOriginal = visual;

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
        atacante.transform.position = posicionOriginal.position;

        efectoAtaque = null;
    }

    public void condicionFinPartida() {
        Debug.Log("Ejecutando condicionFinPartida");
        if (tropasJugador.Count == 0) {
            musicaManager.SetActive(false);
            pantallaDerrota.SetActive(true);
            sonidoDerrota.Play();
        }
        if (tropasEnemigas.Count == 0) {
            musicaManager.SetActive(false);
            pantallaVictoria.SetActive(true);
            sonidoVictoria.Play();
        }
    }
    public void CurarObjetivoSeleccionado()
    {
        Debug.Log("BOTÓN CURAR PULSADO");

        if (curanderoActual == null)
        {
            Debug.LogError("No hay curandero seleccionado.");
            return;
        }

        if (objetivoCura == null)
        {
            Debug.LogError("No hay objetivo seleccionado.");
            return;
        }

        Debug.Log("Curandero: " + curanderoActual.name);
        Debug.Log("Objetivo: " + objetivoCura.name);

        if (!PuedeCurarObjetivo(curanderoActual, objetivoCura))
        {
            Debug.LogWarning("No se puede curar a este objetivo.");
            return;
        }

        bool curaRealizada = EjecutarCuracion(
            curanderoActual,
            objetivoCura
        );

        if (!curaRealizada)
        {
            Debug.LogError("EjecutarCuracion ha devuelto false.");
            return;
        }

        Debug.Log("¡CURACIÓN REALIZADA CORRECTAMENTE!");

        objetivoCura.GetComponent<GlowUnidad>()
            ?.SetGlow(false);

        OcultarBotonCurar();

        curanderoActual.yaSeHaMovido = true;
        curanderoActual.puntosMovimientoRestantes = 0;
        unidadSeleccionada = false;
        objetivoCura = null;
        LimpiarPuntosMovimiento();
        ActualizarColorUnidad(curanderoActual);

        curanderoActual = null;
        ActualizarTextoPuntos();

        if (ControladorVida.Instancia != null)
            ControladorVida.Instancia.DeseleccionarPersonaje();
    }

    private bool PuedeCurarObjetivo(UnidadHex curandero, UnidadHex objetivo)
    {
        if (curandero == null || objetivo == null)
        {
            Debug.Log("Curandero u objetivo es null.");
            return false;
        }
            

        if (curandero.yaHaAtacadoEsteTurno)
        {
            Debug.Log("Curandero ya ha atacado este turno.");
            return false;
        }
            

        if (curandero.datosTropa == null ||
            objetivo.datosTropa == null)
        {
            Debug.Log("Curandero u objetivo no tienen datos de tropa.");
            return false;
        }
            

        if (curandero.datosTropa.tipoTropa != TipoTropa.Happiny)
        {
            Debug.Log("Curandero no es de tipo Happiny.");
            return false;
        }
            

        SaludPersonaje salud =
            objetivo.GetComponent<SaludPersonaje>();

        if (salud == null || salud.vidaActual <= 0)
        {
            Debug.Log("Objetivo no tiene salud o está muerto.");
            return false;
        }
            

        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (movimiento == null || grid == null)
        {
            Debug.Log("MovimientoHex o grid es null.");
            return false;
        }
            

        HexTile casillaCurandero = grid.ObtenerCasilla(
            curandero.coordenadaX,
            curandero.coordenadaY
        );

        HexTile casillaObjetivo = grid.ObtenerCasilla(
            objetivo.coordenadaX,
            objetivo.coordenadaY
        );

        if (casillaCurandero == null || casillaObjetivo == null)
        {
            Debug.Log("Casilla del curandero u objetivo es null.");
            return false;
        }
            

        return movimiento.ObtenerVecinas(casillaCurandero)
            .Contains(casillaObjetivo) || objetivo.datosTropa.tipoTropa == TipoTropa.Happiny;
    }
    public bool EjecutarCuracion(UnidadHex curandero, UnidadHex objetivo)
    {
        if (curandero == null || objetivo == null)
            return false;

        if (curandero.yaHaAtacadoEsteTurno)
            return false;

        SaludPersonaje saludObjetivo = objetivo.GetComponent<SaludPersonaje>();

        if (saludObjetivo == null || saludObjetivo.vidaMaxima <= saludObjetivo.vidaActual)
            return false;

        MovimientoHex movimiento = GetComponent<MovimientoHex>();

        if (movimiento == null || grid == null)
            return false;

        HexTile casillaCurandero = grid.ObtenerCasilla(curandero.coordenadaX, curandero.coordenadaY);

        HexTile casillaObjetivo = grid.ObtenerCasilla(objetivo.coordenadaX, objetivo.coordenadaY);

        if (casillaCurandero == null || casillaObjetivo == null)
            return false;

        List<HexTile> vecinas = movimiento.ObtenerVecinas(casillaCurandero);

        if (!vecinas.Contains(casillaObjetivo) && objetivo.datosTropa.tipoTropa != TipoTropa.Happiny)
        {
            Debug.Log("El aliado está fuera del alcance.");
            return false;
        }

        int curacionFinal = CalcularDañoAtaque(curandero, objetivo);

        if (curacionFinal <= 0)
        {
            Debug.Log("Esta unidad no puede curar.");
            return false;
        }

        saludObjetivo.RecuperarVida(curacionFinal);
        curandero.yaHaAtacadoEsteTurno = true;


        Debug.Log("Curación realizada: " + curacionFinal);

        Debug.Log(curandero.datosTropa.nombreTropa + " ha curado a " + objetivo.datosTropa.nombreTropa);
        EfectoAtaque(objetivo.transform.position, curandero);
        return true;
    }
    private UnidadHex BuscarHappinyAdyacente(UnidadHex paciente)
    {
        if (paciente == null || grid == null) return null;

        if(paciente.datosTropa.tipoTropa == TipoTropa.Happiny) return paciente;
        HexTile casillaPaciente = grid.ObtenerCasilla(
            paciente.coordenadaX, paciente.coordenadaY);

        if (casillaPaciente == null) return null;

        foreach (UnidadHex u in tropasJugador)   // la lista de aliados del jugador
        {
            if (u == null || u == paciente) continue;
            if (u.datosTropa == null ||
                u.datosTropa.tipoTropa != TipoTropa.Happiny) continue;
            if (u.yaHaAtacadoEsteTurno) continue;

            if (evaluador.DistanciaHex(casillaPaciente, u) == 1)
                return u;
        }

        return null;
    }


}
