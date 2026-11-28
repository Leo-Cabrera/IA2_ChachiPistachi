
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class GestorRefugios : MonoBehaviour
{
    public static GestorRefugios Instancia;

    [Header("Configuracion")]
    public HexGrid grid;
    public GameObject prefabIconoRefugio;

    [Range(0, 3)]
    public int numeroRefugios = 3;

    public int cantidadCuracion = 20;

    [Header("Distancia respecto a los Pokemon")]
    [Range(1f, 2f)]
    public float margenSeguridadVecinos = 1.1f;

    [Header("Evitar bordes del mapa y pantalla")]
    [Range(0.1f, 1.5f)]
    public float margenBordeMapa = 0.6f;

    [Range(0f, 0.25f)]
    public float margenPantalla = 0.08f;

    private List<HexTile> casillasRefugio = new List<HexTile>();

    private bool refugiosCreados = false;

    private Transform contenedorIconos;

    void Awake()
    {
        // Impedir que haya dos gestores activos.
        if (Instancia != null && Instancia != this)
        {
            Debug.LogWarning("GestorRefugios duplicado. Se elimina el segundo.");
            Destroy(gameObject);
            return;
        }

        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this)
            Instancia = null;
    }

    void Start()
    {
        if (Instancia != this)
            return;

        StartCoroutine(EsperarMapa());
    }

    IEnumerator EsperarMapa()
    {
        // Esperar a que se genere el tablero.
        yield return new WaitUntil(
            () => grid != null && grid.mapaCreado
        );

        // Esperar a que ControlUnidades haya colocado los Pokemon.
        yield return new WaitUntil(
            () => ControlUnidades.instance != null &&
                  ControlUnidades.instance.unidadesColocadas
        );

        CrearRefugios();
    }

    void CrearRefugios()
    {
        if (refugiosCreados)
            return;

        if (prefabIconoRefugio == null)
        {
            Debug.LogError("Falta asignar el Prefab del icono de refugio.");
            return;
        }

        refugiosCreados = true;

        // Nunca permitir más de tres refugios.
        int cantidadSolicitada = Mathf.Clamp(numeroRefugios, 0, 3);

        if (numeroRefugios > 3)
        {
            Debug.LogWarning("El número de refugios se ha limitado a 3.");
        }

        casillasRefugio.Clear();

        // Crear o encontrar el contenedor de iconos.
        contenedorIconos = transform.Find("IconosRefugio");

        if (contenedorIconos == null)
        {
            GameObject contenedor = new GameObject("IconosRefugio");
            contenedor.transform.SetParent(transform, false);
            contenedorIconos = contenedor.transform;
        }

        // Limpiar los iconos anteriores de este contenedor.
        for (int i = contenedorIconos.childCount - 1; i >= 0; i--)
        {
            Destroy(contenedorIconos.GetChild(i).gameObject);
        }

        HexTile[] todasLasCasillas = FindObjectsOfType<HexTile>();

        UnidadHex[] unidadesEscena = FindObjectsOfType<UnidadHex>();

        List<UnidadHex> unidades = ObtenerUnidades(unidadesEscena);

        // Calcular cuánto mide la distancia entre casillas vecinas.
        float distanciaCasillas = CalcularDistanciaMinima(todasLasCasillas);

        // Evitar también las casillas vecinas de cada Pokemon.
        float distanciaSeguridad = distanciaCasillas > 0f
            ? distanciaCasillas * margenSeguridadVecinos
            : 0.05f;

        // Calcular los límites del mapa.
        Bounds limitesMapa = ObtenerLimitesMapa(todasLasCasillas);

        // Obtener la cámara principal.
        Camera camara = Camera.main;

        if (camara == null)
        {
            Debug.LogWarning(
                "No se encuentra una cámara con el tag MainCamera. " +
                "Solo se comprobarán los bordes del mapa."
            );
        }

        List<HexTile> casillasDisponibles = new List<HexTile>();

        foreach (HexTile casilla in todasLasCasillas)
        {
            if (casilla == null || !casilla.esTransitable)
                continue;

            // Evitar los bordes del mapa y las zonas fuera de pantalla.
            if (!EsCasillaInteriorYVisible(
                casilla,
                limitesMapa,
                distanciaCasillas,
                camara))
            {
                continue;
            }

            // Evitar casillas que tengan monedas.
            if (casilla.monedaEnCasilla != null)
                continue;

            bool demasiadoCerca = false;

            foreach (UnidadHex unidad in unidades)
            {
                if (unidad == null)
                    continue;

                float distancia = Vector2.Distance(
                    casilla.transform.position,
                    unidad.transform.position
                );

                if (distancia <= distanciaSeguridad)
                {
                    demasiadoCerca = true;
                    break;
                }
            }

            if (!demasiadoCerca)
            {
                casillasDisponibles.Add(casilla);
            }
        }

        // No crear más refugios que casillas libres disponibles.
        int cantidadFinal = Mathf.Min(
            cantidadSolicitada,
            casillasDisponibles.Count
        );

        if (cantidadFinal < cantidadSolicitada)
        {
            Debug.LogWarning(
                "Solo hay espacio para " + cantidadFinal +
                " refugios alejados de los Pokemon."
            );
        }

        for (int i = 0; i < cantidadFinal; i++)
        {
            int indice = Random.Range(0, casillasDisponibles.Count);

            HexTile casillaElegida = casillasDisponibles[indice];

            casillasDisponibles.RemoveAt(indice);

            casillasRefugio.Add(casillaElegida);

            // Centrar el icono en el sprite visual de la casilla.
            SpriteRenderer spriteCasilla =
                casillaElegida.GetComponentInChildren<SpriteRenderer>();

            Vector3 posicion = spriteCasilla != null
                ? spriteCasilla.bounds.center
                : casillaElegida.transform.position;

            Instantiate(
                prefabIconoRefugio,
                posicion,
                Quaternion.identity,
                contenedorIconos
            );
        }

        Debug.Log(
            "TOTAL DE REFUGIOS CREADOS: " + casillasRefugio.Count
        );
    }

    List<UnidadHex> ObtenerUnidades(UnidadHex[] unidadesEscena)
    {
        List<UnidadHex> resultado = new List<UnidadHex>();

        // Recoger las unidades aliadas.
        if (ControlUnidades.instance != null)
        {
            foreach (UnidadHex unidad in ControlUnidades.instance.tropasJugador)
            {
                if (unidad != null && !resultado.Contains(unidad))
                    resultado.Add(unidad);
            }

            // Recoger las unidades enemigas.
            foreach (UnidadHex unidad in ControlUnidades.instance.tropasEnemigas)
            {
                if (unidad != null && !resultado.Contains(unidad))
                    resultado.Add(unidad);
            }
        }

        // Añadir cualquier otra unidad activa que haya en la escena.
        foreach (UnidadHex unidad in unidadesEscena)
        {
            if (unidad != null && !resultado.Contains(unidad))
                resultado.Add(unidad);
        }

        return resultado;
    }

    float CalcularDistanciaMinima(HexTile[] casillas)
    {
        float distanciaMinima = float.MaxValue;

        for (int i = 0; i < casillas.Length; i++)
        {
            if (casillas[i] == null)
                continue;

            for (int j = i + 1; j < casillas.Length; j++)
            {
                if (casillas[j] == null)
                    continue;

                float distancia = Vector2.Distance(
                    casillas[i].transform.position,
                    casillas[j].transform.position
                );

                if (distancia > 0.001f &&
                    distancia < distanciaMinima)
                {
                    distanciaMinima = distancia;
                }
            }
        }

        return distanciaMinima == float.MaxValue
            ? 0f
            : distanciaMinima;
    }


    // Calcular los límites exteriores del mapa.
    Bounds ObtenerLimitesMapa(HexTile[] casillas)
    {
        Bounds limites = new Bounds();
        bool primerElemento = true;

        foreach (HexTile casilla in casillas)
        {
            if (casilla == null)
                continue;

            Vector3 posicion = casilla.transform.position;

            if (primerElemento)
            {
                limites = new Bounds(posicion, Vector3.zero);
                primerElemento = false;
            }
            else
            {
                limites.Encapsulate(posicion);
            }
        }

        return limites;
    }


    // Comprobar que una casilla no esté en el borde del mapa
    // ni demasiado cerca del borde de la pantalla.
    bool EsCasillaInteriorYVisible(
        HexTile casilla,
        Bounds limitesMapa,
        float distanciaCasillas,
        Camera camara)
    {
        Vector3 posicion = casilla.transform.position;

        // Margen de seguridad respecto al borde del mapa.
        float margen = distanciaCasillas * margenBordeMapa;

        if (posicion.x <= limitesMapa.min.x + margen ||
            posicion.x >= limitesMapa.max.x - margen ||
            posicion.y <= limitesMapa.min.y + margen ||
            posicion.y >= limitesMapa.max.y - margen)
        {
            return false;
        }

        // Comprobar que la casilla está dentro de la pantalla.
        if (camara != null)
        {
            Vector3 posicionPantalla =
                camara.WorldToViewportPoint(posicion);

            if (posicionPantalla.z <= 0f)
                return false;

            if (posicionPantalla.x < margenPantalla ||
                posicionPantalla.x > 1f - margenPantalla ||
                posicionPantalla.y < margenPantalla ||
                posicionPantalla.y > 1f - margenPantalla)
            {
                return false;
            }
        }

        return true;
    }


    public void ComprobarLlegada(
        UnidadHex unidad,
        HexTile casillaDestino)
    {
        if (unidad == null || casillaDestino == null)
            return;

        if (!casillasRefugio.Contains(casillaDestino))
            return;

        SaludPersonaje salud = unidad.GetComponent<SaludPersonaje>();

        if (salud == null)
            salud = unidad.GetComponentInChildren<SaludPersonaje>();

        if (salud == null)
            salud = unidad.GetComponentInParent<SaludPersonaje>();

        if (salud == null)
        {
            Debug.LogWarning(
                unidad.name + " ha llegado a un refugio, pero no tiene SaludPersonaje."
            );
            return;
        }

        int vidaAnterior = salud.vidaActual;

        salud.RecuperarVida(cantidadCuracion);

        Debug.Log(
            unidad.name + " ha usado un refugio. Vida: " +
            vidaAnterior + " -> " + salud.vidaActual
        );
    }
}
