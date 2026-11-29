using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class GestorWaypoints : MonoBehaviour
{
    public static GestorWaypoints Instancia;

    [Header("Configuracion")]
    public HexGrid grid;

    [Range(1, 20)]
    public int numeroWaypoints = 6;

    [Header("Distancias")]
    public float margenBordeMapa = 0.6f;
    public float margenPantalla = 0.08f;
    public float distanciaMinimaEntreWaypoints = 2.5f;

    // Casillas elegidas como waypoints.
    private List<HexTile> waypoints = new List<HexTile>();

    // Cada Pokemon conserva su destino hasta alcanzarlo.
    private Dictionary<UnidadHex, HexTile> destinosAsignados =
        new Dictionary<UnidadHex, HexTile>();

    // Guardamos el ultimo waypoint visitado por cada Pokemon.
    private Dictionary<UnidadHex, HexTile> ultimosWaypoints =
        new Dictionary<UnidadHex, HexTile>();

    private bool waypointsCreados = false;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Debug.LogWarning("Hay otro GestorWaypoints. Se elimina el duplicado.");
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

        // Esperar a que ControlUnidades coloque los Pokemon.
        yield return new WaitUntil(
            () => ControlUnidades.instance != null &&
                  ControlUnidades.instance.unidadesColocadas
        );

        CrearWaypoints();
    }

    void CrearWaypoints()
    {
        if (waypointsCreados)
            return;

        waypointsCreados = true;

        HexTile[] todasLasCasillas = FindObjectsOfType<HexTile>();
        UnidadHex[] unidades = FindObjectsOfType<UnidadHex>();

        Bounds limites = ObtenerLimitesMapa(todasLasCasillas);
        float distanciaCasillas = CalcularDistanciaMinima(todasLasCasillas);

        Camera camara = Camera.main;

        List<HexTile> candidatas = new List<HexTile>();

        foreach (HexTile casilla in todasLasCasillas)
        {
            if (casilla == null || !casilla.esTransitable)
                continue;

            // Evitar casillas con monedas.
            if (casilla.monedaEnCasilla != null)
                continue;

            // Evitar casillas ocupadas por Pokemon.
            bool ocupada = false;

            foreach (UnidadHex unidad in unidades)
            {
                if (unidad == null)
                    continue;

                if (unidad.coordenadaX == casilla.coordenadaX &&
                    unidad.coordenadaY == casilla.coordenadaY)
                {
                    ocupada = true;
                    break;
                }
            }

            if (ocupada)
                continue;

            // Evitar los bordes del mapa.
            if (distanciaCasillas > 0f)
            {
                float margen = distanciaCasillas * margenBordeMapa;

                Vector3 posicion = casilla.transform.position;

                if (posicion.x <= limites.min.x + margen ||
                    posicion.x >= limites.max.x - margen ||
                    posicion.y <= limites.min.y + margen ||
                    posicion.y >= limites.max.y - margen)
                {
                    continue;
                }
            }

            // Evitar casillas fuera o demasiado cerca
            // del borde de la pantalla.
            if (camara != null)
            {
                Vector3 pantalla = camara.WorldToViewportPoint(
                    casilla.transform.position
                );

                if (pantalla.z <= 0f ||
                    pantalla.x < margenPantalla ||
                    pantalla.x > 1f - margenPantalla ||
                    pantalla.y < margenPantalla ||
                    pantalla.y > 1f - margenPantalla)
                {
                    continue;
                }
            }

            candidatas.Add(casilla);
        }

        // Mezclar las candidatas aleatoriamente.
        for (int i = candidatas.Count - 1; i > 0; i--)
        {
            int aleatorio = Random.Range(0, i + 1);

            HexTile temporal = candidatas[i];
            candidatas[i] = candidatas[aleatorio];
            candidatas[aleatorio] = temporal;
        }

        // Elegir primero waypoints suficientemente separados.
        float distanciaMinima = distanciaCasillas *
                                distanciaMinimaEntreWaypoints;

        foreach (HexTile candidata in candidatas)
        {
            if (waypoints.Count >= numeroWaypoints)
                break;

            bool demasiadoCerca = false;

            foreach (HexTile elegido in waypoints)
            {
                float distancia = Vector2.Distance(
                    candidata.transform.position,
                    elegido.transform.position
                );

                if (distancia < distanciaMinima)
                {
                    demasiadoCerca = true;
                    break;
                }
            }

            if (!demasiadoCerca)
                waypoints.Add(candidata);
        }

        // Si faltan puntos, completar con las candidatas restantes,
        // manteniendo siempre casillas diferentes.
        foreach (HexTile candidata in candidatas)
        {
            if (waypoints.Count >= numeroWaypoints)
                break;

            if (!waypoints.Contains(candidata))
                waypoints.Add(candidata);
        }

        Debug.Log("WAYPOINTS CREADOS: " + waypoints.Count);

        foreach (HexTile waypoint in waypoints)
        {
            Debug.Log(
                "Waypoint en (" +
                waypoint.coordenadaX + ", " +
                waypoint.coordenadaY + ")"
            );
        }

        if (waypoints.Count < numeroWaypoints)
        {
            Debug.LogWarning(
                "No hay suficientes casillas validas para crear todos los waypoints."
            );
        }
    }

    // Obtener un destino para un Pokemon.
    public HexTile ObtenerDestinoPatrulla(UnidadHex unidad)
    {
        if (!waypointsCreados || unidad == null)
            return null;

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
            return null;

        // Comprobar si ya tiene un destino asignado.
        if (destinosAsignados.ContainsKey(unidad))
        {
            HexTile destinoAnterior = destinosAsignados[unidad];

            // Si ya ha llegado, registrar el waypoint visitado.
            if (unidad.coordenadaX == destinoAnterior.coordenadaX &&
                unidad.coordenadaY == destinoAnterior.coordenadaY)
            {
                ultimosWaypoints[unidad] = destinoAnterior;
                destinosAsignados.Remove(unidad);
            }
            else
            {
                // Comprobar que sigue existiendo una ruta valida.
                List<HexTile> rutaAnterior =
                    control.evaluador.RutaHaciaTile(
                        unidad,
                        destinoAnterior
                    );

                if (rutaAnterior != null && rutaAnterior.Count > 1)
                    return destinoAnterior;

                // Si ya no se puede llegar, liberamos el destino.
                destinosAsignados.Remove(unidad);
            }
        }

        List<HexTile> destinosDisponibles = new List<HexTile>();

        foreach (HexTile waypoint in waypoints)
        {
            if (waypoint == null)
                continue;

            // Evitar repetir el ultimo waypoint alcanzado.
            if (ultimosWaypoints.ContainsKey(unidad) &&
                ultimosWaypoints[unidad] == waypoint)
            {
                continue;
            }

            // Evitar que dos Pokemon tengan el mismo destino reservado.
            if (destinosAsignados.ContainsValue(waypoint))
                continue;

            // Comprobar que exista una ruta hasta ese punto.
            List<HexTile> ruta =
                control.evaluador.RutaHaciaTile(unidad, waypoint);

            if (ruta == null || ruta.Count <= 1)
                continue;

            destinosDisponibles.Add(waypoint);
        }

        if (destinosDisponibles.Count == 0)
        {
            Debug.Log(
                unidad.name + " no tiene ningun waypoint disponible."
            );
            return null;
        }

        int indice = Random.Range(0, destinosDisponibles.Count);

        HexTile nuevoDestino = destinosDisponibles[indice];

        destinosAsignados[unidad] = nuevoDestino;

        Debug.Log(
            unidad.name + " tiene un nuevo waypoint en (" +
            nuevoDestino.coordenadaX + ", " +
            nuevoDestino.coordenadaY + ")."
        );

        return nuevoDestino;
    }

    Bounds ObtenerLimitesMapa(HexTile[] casillas)
    {
        Bounds limites = new Bounds();
        bool primera = true;

        foreach (HexTile casilla in casillas)
        {
            if (casilla == null)
                continue;

            if (primera)
            {
                limites = new Bounds(
                    casilla.transform.position,
                    Vector3.zero
                );

                primera = false;
            }
            else
            {
                limites.Encapsulate(casilla.transform.position);
            }
        }

        return limites;
    }

    float CalcularDistanciaMinima(HexTile[] casillas)
    {
        float menorDistancia = float.MaxValue;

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
                    distancia < menorDistancia)
                {
                    menorDistancia = distancia;
                }
            }
        }

        return menorDistancia == float.MaxValue
            ? 0f
            : menorDistancia;
    }
}
