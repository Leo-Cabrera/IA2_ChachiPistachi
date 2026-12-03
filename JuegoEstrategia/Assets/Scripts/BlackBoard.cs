using System.Collections.Generic;
using UnityEngine;

public class EntradaPercepcion
{
    public UnidadHex unidad;        // la unidad vista
    public HexTile ultimaCasilla;   // dónde se le vio por última vez
    public int vidaConocida;        // vida en ese momento
    public int turnoVisto;          // turno en que se actualizó
    public bool visibleAhora;       // hay línea de visión este turno
}

public class Blackboard : MonoBehaviour
{
    public static Blackboard Instancia { get; private set; }

    //coodinacion de objetivos entre agentes
    private readonly Dictionary<UnidadHex, UnidadHex> objetivoReclamado = new();
    private readonly Dictionary<UnidadHex, UnidadHex> proteccionReclamada = new();
    private readonly Dictionary<UnidadHex, UnidadHex> curaReclamada = new();
    private readonly Dictionary<HexTile, UnidadHex> monedaReclamada = new();
    private readonly Dictionary<HexTile, UnidadHex> casillaReservada = new();
    private readonly HashSet<UnidadHex> turnoTerminado = new();

    //percepcion
    [Header("Configuración")]
    public int alcanceVision = 4;
    public int turnosParaOlvidar = 3;
    private readonly Dictionary<UnidadHex, EntradaPercepcion> conocidas = new();
    private readonly HashSet<UnidadHex> visiblesEsteTurno = new();

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
    }

    //coodinacion de objetivos entre agentes

    public bool ReclamarObjetivoAtaque(UnidadHex agente, UnidadHex objetivo)
    {
        if (objetivo == null) return false;
        if (objetivoReclamado.TryGetValue(objetivo, out var otro) && otro != agente)
            return false;
        objetivoReclamado[objetivo] = agente;
        return true;
    }
    public bool ReclamarObjetivoProteccion(UnidadHex agente, UnidadHex objetivo)
    {
        if (objetivo == null) return false;
        if (proteccionReclamada.TryGetValue(objetivo, out var otro) && otro != agente)
            return false;
        proteccionReclamada[objetivo] = agente;
        return true;
    }
    public bool ReclamarObjetivoCuracion(UnidadHex agente, UnidadHex objetivo)
    {
        if (objetivo == null) return false;
        if (curaReclamada.TryGetValue(objetivo, out var otro) && otro != agente)
            return false;
        curaReclamada[objetivo] = agente;
        return true;
    }

    //necesitamos reservar una moneda por si dos tropas se interesan en la misma, puedan tenerse en cuenta
    //recibe agente que es la tropa y moneda que es la moneda de la casilla que esta revisando
    public bool MonedaReservada(UnidadHex agente, HexTile moneda)
    {
        return moneda != null &&  //tenemos una casilla con moneda valida 
               monedaReclamada.TryGetValue(moneda, out var otro) &&  //busca esa casilla en el diccionario
               //false= la moneda no esta reservada, true = moneda reservada y guarda al agente que mira en variable otro
               otro != agente; //si el agente que mira es el mismo con la moneda reservada devuelve false
               //por lo que sigue con la reserva, si es distinto devuelve true porque ya se ha reservado a un agente diferente 
    }

    //cuando una moneda no esta reservada, la reclama para reservarsela
    public bool ReclamarMoneda(UnidadHex agente, HexTile moneda)
    {
        if (moneda == null || MonedaReservada(agente, moneda))
            return false; //si no hay moneda o monedareservada devuelve true, es que ya esta reservada no se puede reclamar

        //si no se entra a ese if entonces si podemos reclamar la moneda y reservarla a un agente
        monedaReclamada[moneda] = agente;  //guardamos quien va a por ella
        return true;  //y devolvemos true porque hemos podido hacer la reserva
    }
    public void LiberarObjetivo(UnidadHex agente)
    {
        var claves = new List<UnidadHex>();
        foreach (var par in objetivoReclamado)
            if (par.Value == agente) claves.Add(par.Key);
        foreach (var k in claves) objetivoReclamado.Remove(k);
    }
    public void LimpiarTurno()
    {
        objetivoReclamado.Clear();
        monedaReclamada.Clear();  //borra los encargos del turno anterior, el sistema elegira si una tropa va por una moneda nueva o la misma
        casillaReservada.Clear();
        turnoTerminado.Clear();
    }

    public void MarcarTurnoTerminado(UnidadHex u) => turnoTerminado.Add(u);
    public bool TodosTerminaron(IEnumerable<UnidadHex> unidades)
    {
        foreach (var u in unidades)
            if (u != null && !turnoTerminado.Contains(u)) return false;
        return true;
    }

    //percepcion
    public void ActualizarPercepcion(List<UnidadHex> observadores,List<UnidadHex> objetivos,
       HexGrid grid, EvaluadorTactico evaluador,int turnoActual)
    {
        visiblesEsteTurno.Clear();

        foreach (var obs in observadores)
        {
            if (obs == null) continue;

            HexTile casillaObs = grid.ObtenerCasilla(obs.coordenadaX, obs.coordenadaY);
            if (casillaObs == null) continue;

            foreach (var obj in objetivos)
            {
                if (obj == null) continue;

                HexTile casillaObj = grid.ObtenerCasilla(obj.coordenadaX, obj.coordenadaY);
                if (casillaObj == null) continue;

                if (evaluador.DistanciaHex(casillaObs, obj) > alcanceVision)
                    continue;

                visiblesEsteTurno.Add(obj);

                conocidas[obj] = new EntradaPercepcion
                {
                    unidad = obj,
                    ultimaCasilla = casillaObj,
                    vidaConocida = obj.saludPersonaje != null
                        ? obj.saludPersonaje.vidaActual : 0,
                    turnoVisto = turnoActual,
                    visibleAhora = true
                };
            }
        }

        // Marcar como no visibles las que no se han visto este turno
        foreach (var par in conocidas)
            par.Value.visibleAhora = visiblesEsteTurno.Contains(par.Key);

       BorrarRecuerdosAntiguos(turnoActual);
    }

    public void BorrarRecuerdosAntiguos(int turnoActual)
    {
        var aBorrar = new List<UnidadHex>();
        foreach (var par in conocidas)
            if (turnoActual - par.Value.turnoVisto > turnosParaOlvidar)
                aBorrar.Add(par.Key);

        foreach (var k in aBorrar) conocidas.Remove(k);
    }

    public IEnumerable<EntradaPercepcion> EnemigosConocidos()
    {
        return conocidas.Values;
    }

    public List<UnidadHex> UnidadesConocidas()
    {
        var enemigos = new List<UnidadHex>();
        foreach (var e in conocidas.Values)
            enemigos.Add(e.unidad);
        return enemigos;
    }

    public EntradaPercepcion Obtener(UnidadHex u)
    {
        return u != null && conocidas.TryGetValue(u, out var e) ? e : null;
    }


}
