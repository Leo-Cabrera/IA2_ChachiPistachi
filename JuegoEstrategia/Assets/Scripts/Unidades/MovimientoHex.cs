using UnityEngine;
using System.Collections.Generic;

public class MovimientoHex : MonoBehaviour
{
    public HexGrid grid;
    public PesosTerreno pesosTerreno;

    private Dictionary<HexTile, EstadoMovimiento> estadosAlcanzables = new Dictionary<HexTile, EstadoMovimiento>();

    private class EstadoMovimiento
    {
        public HexTile casilla;
        public int[] casillasPorTerreno = new int[4];
        public float coste;
        public EstadoMovimiento padre;
    }

    private int ObtenerIndiceTerreno(TipoTerreno terreno)
    {
        switch (terreno)
        {
            case TipoTerreno.Planta: return 0;
            case TipoTerreno.Tierra: return 1;
            case TipoTerreno.Fuego: return 2;
            case TipoTerreno.Agua: return 3;
            default: return -1;
        }
    }

    public List<HexTile> ObtenerVecinas(HexTile casilla)
    {
        List<HexTile> vecinas = new List<HexTile>();

        int x = casilla.coordenadaX;
        int y = casilla.coordenadaY;

        Vector2Int[] desplazamientosPares = { new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 0), new Vector2Int(0, 1) };
        Vector2Int[] desplazamientosImpares = { new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1) };

        Vector2Int[] desplazamientos = (x % 2 == 0) ? desplazamientosPares : desplazamientosImpares;

        foreach (Vector2Int desplazamiento in desplazamientos)
        {
            HexTile vecina = grid.ObtenerCasilla(x + desplazamiento.x, y + desplazamiento.y);
            if (vecina != null) vecinas.Add(vecina);
        }

        return vecinas;
    }

    // El presupuesto se pasa explícitamente: no depende de puntosMovimientoRestantes
    public Dictionary<HexTile, float> CalcularCasillasAlcanzables(UnidadHex unidad, float presupuesto, HexTile origen = null,
                                                                  UnidadHex unidadSimulada = null, HexTile destinoSimulado = null)
    {
        //origen es la casilla desde la que queremos hacer las cuentas. Si le pasamos una casilla, el calculo empieza ahi
        //si llamamos al metodo con los dos parametros de siempre, origen vale null y el if busca donde esta realmente la tropa
        HexTile inicio = origen; 

        if (inicio == null)  //si no le hemos pasado valor a origen desde la llamada del metodo
            inicio = grid.ObtenerCasilla(unidad.coordenadaX, unidad.coordenadaY);  //buscamos la casilla donde esta la tropa

        /*if (UsaLimitesPorTerreno(unidad.datosTropa)) 
            return CalcularCasillasConLimites(unidad, inicio);*/

        HashSet<HexTile> ocupadas =
    ObtenerCasillasOcupadas(unidad, unidadSimulada, destinoSimulado);

        if (UsaLimitesPorTerreno(unidad.datosTropa))
            return CalcularCasillasConLimites(unidad, inicio, ocupadas);

        Dictionary<HexTile, float> alcanzables = new Dictionary<HexTile, float>();
        List<HexTile> pendientes = new List<HexTile>();

        if (inicio == null) return alcanzables;
        if (presupuesto <= 0) return alcanzables;

        alcanzables[inicio] = 0f;
        pendientes.Add(inicio);

        while (pendientes.Count > 0)
        {
            HexTile actual = pendientes[0];
            foreach (HexTile c in pendientes)
                if (alcanzables[c] < alcanzables[actual]) actual = c;

            pendientes.Remove(actual);

            foreach (HexTile vecina in ObtenerVecinas(actual))
            {
                if (!vecina.esTransitable) continue;
                if (!EstaDentroDeCamara(vecina)) continue;
                if (EstaOcupada(vecina, unidad)) continue;

                int coste = pesosTerreno.ObtenerCoste(unidad.datosTropa, vecina.tipoTerreno);
                if (coste <= 0) continue;

                float nuevoCoste = alcanzables[actual] + coste;
                if (nuevoCoste > presupuesto) continue;


                if (!alcanzables.ContainsKey(vecina) || nuevoCoste < alcanzables[vecina])
                {
                    alcanzables[vecina] = nuevoCoste;
                    if (!pendientes.Contains(vecina)) pendientes.Add(vecina);
                }
            }
        }

        return alcanzables;
    }

    private HashSet<HexTile> ObtenerCasillasOcupadas(UnidadHex unidadQueSeMueve, UnidadHex unidadSimulada, HexTile destinoSimulado)
    {
        HashSet<HexTile> ocupadas = new HashSet<HexTile>();

        foreach (UnidadHex unidad in FindObjectsByType<UnidadHex>(FindObjectsSortMode.None))
        {
            if (unidad == unidadQueSeMueve)
                continue;

            HexTile casilla = unidad == unidadSimulada
                ? destinoSimulado
                : grid.ObtenerCasilla(unidad.coordenadaX, unidad.coordenadaY);

            if (casilla != null)
                ocupadas.Add(casilla);
        }

        return ocupadas;
    }

    public bool EstaOcupada(HexTile casilla, UnidadHex unidadActual)
    {
        UnidadHex[] unidades = FindObjectsOfType<UnidadHex>();

        foreach (UnidadHex unidad in unidades)
        {
            if (unidad == unidadActual) continue;
            if (unidad.coordenadaX == casilla.coordenadaX && unidad.coordenadaY == casilla.coordenadaY)
                return true;
        }

        return false;
    }

    public List<HexTile> CalcularRuta(HexTile inicio, HexTile destino, UnidadHex unidad)
    {
        List<HexTile> abierta = new List<HexTile>();
        HashSet<HexTile> cerrada = new HashSet<HexTile>();

        Dictionary<HexTile, float> g = new Dictionary<HexTile, float>();
        Dictionary<HexTile, HexTile> padre = new Dictionary<HexTile, HexTile>();

        if (inicio == null || destino == null) return new List<HexTile>();

        g[inicio] = 0f;
        abierta.Add(inicio);

        while (abierta.Count > 0)
        {
            HexTile actual = abierta[0];
            float mejorF = CalcularF(actual, destino, g);

            foreach (HexTile casilla in abierta)
            {
                float f = CalcularF(casilla, destino, g);
                if (f < mejorF) { mejorF = f; actual = casilla; }
            }

            if (actual == destino)
            {

                List<HexTile> resultado =
                    ReconstruirRuta(padre, inicio, destino);

                return resultado;
            }

            abierta.Remove(actual);
            cerrada.Add(actual);

            foreach (HexTile vecina in ObtenerVecinas(actual))
            {
                if (cerrada.Contains(vecina)) continue;
                if (!vecina.esTransitable) continue;
                if (EstaOcupada(vecina, unidad)) continue;

                int coste = pesosTerreno.ObtenerCoste(unidad.datosTropa, vecina.tipoTerreno);
                if (coste <= 0) continue;

                float gTentativo = g[actual] + coste;

                if (g.ContainsKey(vecina) && gTentativo >= g[vecina]) continue;

                padre[vecina] = actual;
                g[vecina] = gTentativo;

                if (!abierta.Contains(vecina)) abierta.Add(vecina);
            }
        }

        return new List<HexTile>(); 
    }

    private float CalcularF(HexTile casilla, HexTile destino, Dictionary<HexTile, float> g)
    {
        return g[casilla] + Heuristica(casilla, destino);
    }

    // public: EvaluadorTactico también la usa
    public float Heuristica(HexTile a, HexTile b)
    {
        int aq = a.coordenadaX;
        int ar = a.coordenadaY - (a.coordenadaX - (a.coordenadaX & 1)) / 2;

        int bq = b.coordenadaX;
        int br = b.coordenadaY - (b.coordenadaX - (b.coordenadaX & 1)) / 2;

        int as_ = -aq - ar;
        int bs = -bq - br;

        int distancia = (Mathf.Abs(aq - bq) + Mathf.Abs(ar - br) + Mathf.Abs(as_ - bs)) / 2;

        return distancia * 1f;
    }

    private List<HexTile> ReconstruirRuta(
    Dictionary<HexTile, HexTile> padre,
    HexTile inicio,
    HexTile destino)
    {
        List<HexTile> ruta = new List<HexTile>();
        HexTile actual = destino;

        while (actual != inicio)
        {
            ruta.Add(actual);

            if (!padre.ContainsKey(actual))
            {
                return new List<HexTile>();
            }

            actual = padre[actual];
        }

        // Añadimos el inicio, que no tiene padre.
        ruta.Add(inicio);

        ruta.Reverse();

        return ruta;
    }

    public bool UsaLimitesPorTerreno(DatosTropa tropa)
    {
        if (tropa == null) return false;

        return tropa.tipoTropa == TipoTropa.Oshawott ||
            tropa.tipoTropa == TipoTropa.Fennekin ||
            tropa.tipoTropa == TipoTropa.Turtwig;
    }

    //añadimos lo de inicio porque asi ya llegara del primer metodo calcularcasillasalcanzables
    private Dictionary<HexTile, float> CalcularCasillasConLimites(UnidadHex unidad, HexTile inicio, HashSet<HexTile> ocupadas)
    {
        Dictionary<HexTile, float> alcanzables = new Dictionary<HexTile, float>();
        List<EstadoMovimiento> pendientes = new List<EstadoMovimiento>();
        List<EstadoMovimiento> procesados = new List<EstadoMovimiento>();

        if (inicio == null) return alcanzables;

        EstadoMovimiento estadoInicial = new EstadoMovimiento();
        estadoInicial.casilla = inicio;
        estadoInicial.coste = 0;

        estadosAlcanzables.Clear();
        estadosAlcanzables[inicio] = estadoInicial;

        pendientes.Add(estadoInicial);
        alcanzables[inicio] = 0;

        while (pendientes.Count > 0)
        {
            EstadoMovimiento actual = pendientes[0];

            foreach (EstadoMovimiento estado in pendientes)
                if (estado.coste < actual.coste) actual = estado;

            pendientes.Remove(actual);
            procesados.Add(actual);

            foreach (HexTile vecina in ObtenerVecinas(actual.casilla))
            {
                if (!vecina.esTransitable || EstaOcupada(vecina, unidad) || !EstaDentroDeCamara(vecina)) continue;

                int indice = ObtenerIndiceTerreno(vecina.tipoTerreno);
                if (indice < 0) continue;

                int limite = pesosTerreno.ObtenerLimiteTerreno(unidad.datosTropa, vecina.tipoTerreno);
                if (limite <= 0 || actual.casillasPorTerreno[indice] >= limite) continue;

                EstadoMovimiento nuevo = new EstadoMovimiento();
                nuevo.casilla = vecina;
                nuevo.casillasPorTerreno = (int[])actual.casillasPorTerreno.Clone();
                nuevo.casillasPorTerreno[indice]++;
                nuevo.coste = actual.coste + 1;
                nuevo.padre = actual;

                if (!alcanzables.ContainsKey(vecina) || nuevo.coste < alcanzables[vecina])
                {
                    alcanzables[vecina] = nuevo.coste;
                    estadosAlcanzables[vecina] = nuevo;
                }
                if (nuevo.casillasPorTerreno[indice] < limite &&
                    !ExisteEstado(pendientes, nuevo) &&
                    !ExisteEstado(procesados, nuevo))
                {
                    pendientes.Add(nuevo);
                }
            }
        }

        return alcanzables;
    }


    private bool ExisteEstado(List<EstadoMovimiento> estados, EstadoMovimiento nuevo)
    {
        foreach (EstadoMovimiento estado in estados)
        {
            if (estado.casilla != nuevo.casilla) continue;

            bool iguales = true;

            for (int i = 0; i < 4; i++)
                if (estado.casillasPorTerreno[i] != nuevo.casillasPorTerreno[i])
                    iguales = false;

            if (iguales) return true;
        }

        return false;
    }


    public List<HexTile> ObtenerRutaMovimiento(HexTile destino)
    {
        List<HexTile> ruta = new List<HexTile>();

        if (destino == null || !estadosAlcanzables.ContainsKey(destino))
            return ruta;

        EstadoMovimiento actual = estadosAlcanzables[destino];

        while (actual != null)
        {
            ruta.Add(actual.casilla);
            actual = actual.padre;
        }

        ruta.Reverse();
        return ruta;
    }


    private bool EstaDentroDeCamara(HexTile casilla)
    {
        Vector3 posicion = Camera.main.WorldToViewportPoint(
            casilla.transform.position
        );

        float margen = 0.05f;

        return posicion.x >= margen && posicion.x <= 1 - margen && posicion.y >= margen &&  posicion.y <= 1 - margen;
    }
}
