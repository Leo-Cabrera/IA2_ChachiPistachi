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
public class ReclamoCuracion
{
    public UnidadHex curador;
    public bool pacienteSeAcerca;   
    public int turnoReclamo;
}

public class Blackboard : MonoBehaviour
{
    public static Blackboard Instancia { get; private set; }

    //coodinacion de objetivos entre agentes
    private readonly Dictionary<UnidadHex, List<UnidadHex>> atacantesPorObjetivo = new();
    private readonly Dictionary<UnidadHex, UnidadHex> proteccionReclamada = new();
    private readonly Dictionary<UnidadHex, ReclamoCuracion> curaReclamada = new();
    private readonly Dictionary<HexTile, UnidadHex> monedaReclamada = new();
    private readonly Dictionary<HexTile, UnidadHex> casillaReservada = new();
    private readonly HashSet<UnidadHex> turnoTerminado = new();
    private int maxAtacantesPorObjetivo = 2;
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

    //ataque

    public int AtacantesDe(UnidadHex objetivo)
    {
        return objetivo != null && atacantesPorObjetivo.TryGetValue(objetivo, out var l)
            ? l.Count : 0;
    }
    public bool AtaqueSaturado(UnidadHex objetivo, UnidadHex consulta = null)
    {
        if (objetivo == null) return true;
        if (!atacantesPorObjetivo.TryGetValue(objetivo, out var l)) return false;
        if (consulta != null && l.Contains(consulta)) return false;
        return l.Count >= maxAtacantesPorObjetivo;
    }
    public bool ReclamarObjetivoAtaque(UnidadHex agente, UnidadHex objetivo)
    {
        if (agente == null || objetivo == null) return false;

        if (!atacantesPorObjetivo.TryGetValue(objetivo, out var lista))
        {
            lista = new List<UnidadHex>();
            atacantesPorObjetivo[objetivo] = lista;
        }

        if (lista.Contains(agente)) return true;              // ya lo tenía
        if (lista.Count >= maxAtacantesPorObjetivo) return false;

        lista.Add(agente);
        return true;
    }
    //defensa
    public bool DefensaSaturada(UnidadHex objetivo, UnidadHex consulta = null)
    {
        if (objetivo == null) return true;
        if (!proteccionReclamada.TryGetValue(objetivo, out var otro)) return false;
        if (consulta != null && otro == consulta) return false;
        return true;
    }

    public bool ReclamarObjetivoProteccion(UnidadHex agente, UnidadHex objetivo)
    {
        if (agente == null || objetivo == null) return false;

        if (proteccionReclamada.TryGetValue(objetivo, out var otro) && otro != agente)
            return false;
        proteccionReclamada[objetivo] = agente;
        return true;
    }
    //curacion
    public bool CuraSaturada(UnidadHex objetivo, UnidadHex consulta = null)
    {
        if (objetivo == null) return true;
        if (!curaReclamada.TryGetValue(objetivo, out var r)) return false;
        if (consulta != null && r.curador == consulta) return false;
        return true;
    }
    public ReclamoCuracion ReclamoDe(UnidadHex paciente)
    {
        if (paciente == null) return null;
        return curaReclamada.TryGetValue(paciente, out var r) ? r : null;
    }

    public bool PacienteSeAcerca(UnidadHex paciente)
    {
        var r = ReclamoDe(paciente);
        return r != null && r.pacienteSeAcerca;
    }
    public bool ReclamarObjetivoCuracion(UnidadHex curador, UnidadHex paciente,
                                     EvaluadorTactico evaluador, int turnoActual)
    {
        if (curador == null || paciente == null || evaluador == null) return false;

        if (curaReclamada.TryGetValue(paciente, out var existente))
            return existente.curador == curador;   // ya es mío, o lo lleva otro

        curaReclamada[paciente] = new ReclamoCuracion
        {
            curador = curador,
            pacienteSeAcerca = evaluador.DebeAcercarseElPaciente(paciente, curador),
            turnoReclamo = turnoActual
        };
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
        if (agente == null) return;

        QuitarValor(proteccionReclamada, agente);
        QuitarValor(monedaReclamada, agente);
        QuitarValor(casillaReservada, agente);
        QuitarCuracionDe(agente);

        foreach (var par in atacantesPorObjetivo)
            par.Value.Remove(agente);
        LimpiarListasVacias();
    }

    private void QuitarCuracionDe(UnidadHex agente)
    {
        var claves = new List<UnidadHex>();
        foreach (var par in curaReclamada)
            if (par.Value.curador == agente) claves.Add(par.Key);
        foreach (var k in claves) curaReclamada.Remove(k);
    }
    public void LiberarObjetivoAtaque(UnidadHex agente)
    {
        if (agente == null) return;
        foreach (var par in atacantesPorObjetivo)
            par.Value.Remove(agente);
        LimpiarListasVacias();
    }
    public void LiberarCuracion(UnidadHex curador, UnidadHex paciente)
    {
        if (paciente == null) return;
        if (curaReclamada.TryGetValue(paciente, out var r) && r.curador == curador)
            curaReclamada.Remove(paciente);
    }
    private static void QuitarValor<TKey>(Dictionary<TKey, UnidadHex> dict, UnidadHex agente)
    {
        var claves = new List<TKey>();
        foreach (var par in dict)
            if (par.Value == agente) claves.Add(par.Key);
        foreach (var k in claves) dict.Remove(k);
    }
    public void LimpiarTurno()
    {
        monedaReclamada.Clear();
        casillaReservada.Clear();
        proteccionReclamada.Clear();
        curaReclamada.Clear();
        turnoTerminado.Clear();
        SanearReclamos();
    }

    public void MarcarTurnoTerminado(UnidadHex u) => turnoTerminado.Add(u);
    public bool TodosTerminaron(IEnumerable<UnidadHex> unidades)
    {
        foreach (var u in unidades)
            if (u != null && !turnoTerminado.Contains(u)) return false;
        return true;
    }
    public void SanearReclamos()
    {
        PurgarMuertos(proteccionReclamada);
        PurgarMuertos(monedaReclamada);
        PurgarMuertos(casillaReservada);

        foreach (var par in atacantesPorObjetivo)
            par.Value.RemoveAll(a => !SigueViva(a));
        LimpiarListasVacias();

        var curasMuertas = new List<UnidadHex>();
        foreach (var par in curaReclamada)
            if (!SigueViva(par.Key) || !SigueViva(par.Value.curador))
                curasMuertas.Add(par.Key);
        foreach (var k in curasMuertas) curaReclamada.Remove(k);
    }


    private static void PurgarMuertos<TKey>(Dictionary<TKey, UnidadHex> dict)
    {
        var claves = new List<TKey>();
        foreach (var par in dict)
            if (!SigueViva(par.Value)) claves.Add(par.Key);
        foreach (var k in claves) dict.Remove(k);
    }

    private static bool SigueViva(UnidadHex u)
    {
        if (u == null) return false;
        if (u.saludPersonaje == null) return true;
        return u.saludPersonaje.vidaActual > 0;
    }

    private void LimpiarListasVacias()
    {
        var vacias = new List<UnidadHex>();
        foreach (var par in atacantesPorObjetivo)
            if (par.Value.Count == 0) vacias.Add(par.Key);
        foreach (var k in vacias) atacantesPorObjetivo.Remove(k);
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
