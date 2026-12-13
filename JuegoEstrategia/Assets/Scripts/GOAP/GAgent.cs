using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class SubGoal
{
    public Dictionary<string, int> sgoals;
    public bool remove;

    public SubGoal(string s, int i, bool r)
    {
        sgoals = new Dictionary<string, int>();
        sgoals.Add(s, i);
        remove = r;
    }
}


public class GAgent : MonoBehaviour
{
    public List<GAction> actions = new List<GAction>();
    public Dictionary<SubGoal, int> goals = new Dictionary<SubGoal, int>();

    GPlanner planner;
    Queue<GAction> actionQueue;

    [HideInInspector] public GAction currentAction;
    [HideInInspector] public GAction lastAction;

    SubGoal currentGoal;

    public event System.Action<GAgent> OnTurnFinished;

    private bool turnFinished = true;
    private bool planningAttempted = false;
    private bool invoke = false;

    [HideInInspector] public UnidadHex unidad;

    [HideInInspector] public int unitIndex;

    [HideInInspector] public WorldStates beliefs;

    [HideInInspector] public List<HexTile> rutaCache;
    [HideInInspector] public bool rutaCacheValida;

    [HideInInspector] public HexTile destinoActual;
    [HideInInspector] public UnidadHex objetivoUnidad;
    [HideInInspector] public ControlUnidades control;
    [HideInInspector] public Blackboard blackBoard;

    [HideInInspector] public bool objetivoAsignadoPorIAGlobal;


    protected virtual void Start()
    {
        control = ControlUnidades.instance;
        unidad = GetComponent<UnidadHex>();
        blackBoard = Blackboard.Instancia;

        if (unidad != null && !unidad.esJugador)
        {
            EvolucionGOAP evolucion = gameObject.AddComponent<EvolucionGOAP>();

            evolucion.preconditions["turnoIntacto"] = 1;
            evolucion.effects["Evolucionar"] = 1;
            evolucion.effects["turnoIntacto"] = 0;

            goals.Add(new SubGoal("Evolucionar", 1, false), 4);
        }

        GAction[] acts = GetComponents<GAction>();


        foreach (GAction a in acts)
        {
            if (!actions.Contains(a))
                actions.Add(a);
        }

        unitIndex = GWorld.Instance.AddUnitAndGetIndex(gameObject);

        beliefs = new WorldStates();
        beliefs.SetState("turnoIntacto", 1);
    }


    private void CompleteAction()
    {
        if (currentAction == null)
            return;

        bool success = currentAction.PostPerform();

        lastAction = currentAction;

        currentAction.running = false;
        currentAction = null;

        invoke = false;

        if (!success)
        {
            actionQueue = null;
            blackBoard.LiberarObjetivo(unidad);
            FinishTurn();
        }
    }


    private void LateUpdate()
    {
        if (turnFinished)
            return;

        if (unidad == null)
        {
            FinishTurn();
            return;
        }

        // Esperamos a que termine la acción actual.
        if (currentAction != null && currentAction.running)
        {
            if (currentAction.finished && !invoke)
            {
                Invoke(nameof(CompleteAction), currentAction.duration);
                invoke = true;
            }

            return;
        }

        /*
        //Si no quedan puntos de movimiento,comprobamos si todavía puede atacar
        if (unidad.puntosMovimientoRestantes <= 0)
        {
            RefreshBeliefs();

            if (!beliefs.HasState("preparadoAtacar") ||
                unidad.yaHaAtacadoEsteTurno)
            {
                FinishTurn();
                return;
            }
        }*/

        // Si no quedan acciones en el plan, comprobamos el objetivo.
        if (actionQueue != null && actionQueue.Count == 0)
        {
            if (currentGoal != null &&
                currentGoal.remove &&
                lastAction != null)
            {
                goals.Remove(currentGoal);
            }

            FinishTurn();
            return;
        }

        if (lastAction != null)
        {
            bool puedeAtacarTrasAvanzar =
                lastAction is Advance &&
                unidad.seHaDesplazadoEsteTurno &&
                actionQueue != null && actionQueue.Count > 0 &&
                actionQueue.Peek() is Attack &&
                control != null && control.evaluador != null &&
                control.PuedeAtacarObjetivo(unidad, objetivoUnidad) &&
                control.evaluador.ConvieneEnfrentarse(unidad, objetivoUnidad, true);

            if (puedeAtacarTrasAvanzar == false)
            {
                FinishTurn();
                return;
            }
        }

        // Ejecutamos la siguiente acción.
        if (actionQueue != null && actionQueue.Count > 0)
        {
            currentAction = actionQueue.Dequeue();

            if (currentAction.PrePerform())
            {
                // REGISTRO CENTRALIZADO DE ACCIONES.
                // No depende de las condiciones del Inspector.
                bool esStayStill = currentAction is StayStill;

                unidad.RegistrarAccionGOAP(esStayStill);

                currentAction.running = true;
                currentAction.finished = false;

                currentAction.IniciateAction();
                
            }
            else
            {
                currentAction = null;
                actionQueue = null;
                FinishTurn();
            }
        }
    }


    public void StartTurn()
    {
        if (!turnFinished)
            return;

        if (unidad == null)
            unidad = GetComponent<UnidadHex>();

        if (unidad == null)
        {
            Debug.LogError("El agente no tiene una UnidadHex.");
            return;
        }

        Debug.Log("START TURN: " + unidad.datosTropa.nombreTropa);

        turnFinished = false;
        planningAttempted = false;
        rutaCacheValida = false;
        unidad.haElegidoStayStillEsteTurno = false;

        planner = null;
        actionQueue = null;
        currentAction = null;
        lastAction = null;
        currentGoal = null;

        CancelInvoke();

        // Reiniciamos el registro de acciones para este turno.
        unidad.ReiniciarRegistroAccionesGOAP();

        beliefs.SetState("turnoIntacto", 1);

        RefreshBeliefs();

        PlanTurn();
    }

    //devuelve el primer rival visible al que la tropa puede atacar
    private UnidadHex BuscarAtaqueInmediato()
    {
        if (control == null || blackBoard == null)  //si no estan referenciados
            return null;

        foreach (var enemigo in blackBoard.EnemigosConocidos())  //recorre los enemigos conocidos que tenemos en el blackboard
        {
            if (enemigo.visibleAhora &&  //el enemigo esta visible en este turno, para asegurarnos que no es de un turno anterior
                control.PuedeAtacarObjetivo(unidad, enemigo.unidad) &&  //si la tropa puede atacar a ese enemigo (rival con vida y en cuna casilla vecina)
                blackBoard.AtaqueSaturado(enemigo.unidad, unidad) == false && //si hay hueco para reservar en el blackboard al rival que se quiere atacar
                control.evaluador.ConvieneEnfrentarse(unidad, enemigo.unidad, true))
            {
                return enemigo.unidad;  //si se cumplen todas 
            }
        }

        return null;  //si no hay ninguno al que pueda atacar el evaluador haria sus cosas y podria encontrar a uno para acercarse 
    }

    private bool EsperarParaEvolucionar()
    {
        if (control.gestorMonedas == null || unidad.datosTropa.nivel >= 2)
            return false;

        int saldo = control.gestorMonedas.ObtenerMonedas(unidad.esJugador);
        int faltan = ControlUnidades.CosteEvolucion - saldo;
        int recompensa = unidad.datosTropa.nivel + 1;

        if (faltan <= 0 || faltan > recompensa)
            return false;

        bool otraTropaYaEspera = control.tropasEnemigas.Any(aliada =>
            aliada != null && aliada != unidad && aliada.PuedeRecibirRecompensaStayStill());

        return !otraTropaYaEspera && control.evaluador.CalcularDañoPrevisto(unidad) == 0;
    }

    //necesitamos este metodo aqui para que el goap conozca la posible nueva prioridad del objetivo de la tropa (atacar...)
    private int ObtenerPrioridad(SubGoal objetivo, bool ataqueInmediato, bool priorizarMoneda, int? prioridadEspera)
    {
        if (prioridadEspera.HasValue && objetivo.sgoals.ContainsKey("ConseguirMonedas"))
            return prioridadEspera.Value;

        int prioridadBase = goals[objetivo];  //obtenemos la prioridad inicial que tiene la tropa en ese objetivo (atacar->prioridad 5)

        if (objetivo.sgoals.ContainsKey("Huir") &&
            control != null && control.evaluador != null &&
            control.evaluador.ContarAmenazasCercanas(unidad, true) > 0)
        {
            prioridadBase = Mathf.Max(prioridadBase, 7);
        }

        if (control != null && control.ia != null)  //si tenemos accesor a ControlUnidades e IAGlobal
        {
            //accedemos a la ia global y llamamos al metodo Prioridad, como tenemos almacenados los objetivos como un subogoal
            // usamos lo de sgoals.key.first para extraer el nombre del objetivo en el que estemos y que asi sea un string que es lo que pide el metodo de iaglobal

            return control.ia.Prioridad(objetivo.sgoals.Keys.First(), prioridadBase, ataqueInmediato, priorizarMoneda);
        }

        //si por lo que sea la ia global no esta disponible usamos la prioridad inicial y asi funcionaria sin depender de la fsm
        return prioridadBase;
    }

    private void PlanTurn()
    {
        if (turnFinished || planningAttempted)
            return;

        planningAttempted = true;

        planner = new GPlanner();

        /*UnidadHex rivalInmediato = BuscarAtaqueInmediato();  //guarda a quien podemos atacar
        bool ataqueInmediato = rivalInmediato != null;  //si hay un rival al que podemos atacar entonces ataqueinmedito igualara true

        UnidadHex rivalPreferido = rivalInmediato  //guarda el rival que puede atacar directamente si lo hay, si no lo hay
                                   ?? control.evaluador.BuscarAtaqueFavorableEsteTurno(unidad);  //busca a ver si hay alguno favorable que este a 1 turno de movimiento
                                   //si ambas busquedas fallan devuelve null

        HexTile monedaObjetivo = control.evaluador.ObtenerMonedaObjetivo(unidad);  //guarda la moneda que el evaluador considera rentable frente a estar quieto
        bool tieneObjetivoAtacar = goals.Keys.Any(g => g.sgoals.ContainsKey("Atacar"));
        bool priorizarMoneda = tieneObjetivoAtacar && monedaObjetivo != null && rivalPreferido == null;  //se aplica a las tropas que tienen Atacar entre sus objetivos*/

        EvaluadorTactico evaluador = control.evaluador;
        bool tieneObjetivoAtacar = goals.Keys.Any(g => g.sgoals.ContainsKey("Atacar"));

        UnidadHex rivalObjetivo = null;
        /*bool ataqueInmediato = false;

        if (tieneObjetivoAtacar)
        {
            rivalObjetivo = BuscarAtaqueInmediato();
            ataqueInmediato = rivalObjetivo != null;

            rivalObjetivo = rivalObjetivo
                ?? evaluador.BuscarAtaqueFavorableEsteTurno(unidad)
                ?? evaluador.ObtenerUnidadObjetivo(unidad);
        }*/

        bool ataqueEsteTurno = false;

        if (tieneObjetivoAtacar)
        {
            UnidadHex rivalEsteTurno = BuscarAtaqueInmediato()
                ?? evaluador.BuscarAtaqueFavorableEsteTurno(unidad);

            ataqueEsteTurno = rivalEsteTurno != null;
            rivalObjetivo = rivalEsteTurno ?? evaluador.ObtenerUnidadObjetivo(unidad);
        }

        List<HexTile> rutaMoneda = evaluador.ElegirRutaHaciaMoneda(
            unidad, out HexTile monedaObjetivo);

        bool priorizarMoneda = false;

        if (tieneObjetivoAtacar && !ataqueEsteTurno && monedaObjetivo != null)
        {
            int turnosMoneda = evaluador.TurnosParaRecorrer(unidad, rutaMoneda);
            int turnosAtaque = rivalObjetivo == null
                ? int.MaxValue
                : evaluador.TurnosParaRecorrer(
                    unidad, evaluador.RutaHaciaUnidad(unidad, rivalObjetivo));

            priorizarMoneda = turnosMoneda < turnosAtaque;
        }

        int? prioridadEspera = null;

        if (tieneObjetivoAtacar && monedaObjetivo == null)
        {
            prioridadEspera = !ataqueEsteTurno && EsperarParaEvolucionar() ? 3 : -1;
        }

        // Conservamos las prioridades de cada tropa.
        // Solo aleatorizamos los objetivos con igual prioridad.
        List<SubGoal> availableGoals = goals.Keys
            .OrderByDescending(g => ObtenerPrioridad(g, ataqueEsteTurno, priorizarMoneda, prioridadEspera)) //ahora por cada objetivo se llama a obtener prioridad para consultar la estrategia de la fsm
            .ThenBy(g => Random.value)
            .ToList();

        foreach (SubGoal sg in availableGoals)
        {
            string nombreObjetivo = sg.sgoals.Keys.First();

            if (!AsignarDestino(sg, rivalObjetivo, monedaObjetivo))
            {
                Debug.LogWarning(
                    "[GOAP] No se ha podido asignar un destino para: " +
                    nombreObjetivo
                );

                continue;
            }

            if (nombreObjetivo == "Patrullar")
            {
                Debug.Log(
                    "[GOAP] Destino de patrulla asignado: (" +
                    destinoActual.coordenadaX + ", " +
                    destinoActual.coordenadaY + ")"
                );
            }

            RefreshBeliefs();  //lo necitamos para comprobar la situacion que tiene la tropa de la IA con el rival seleccionado y asi ver a que se llama
            //actionQueue = planner.plan(actions, sg.sgoals, beliefs);

            bool objetivoEvolucion = nombreObjetivo == "Evolucionar";

            List<GAction> accionesDelObjetivo = actions
                .Where(accion => (accion is EvolucionGOAP) == objetivoEvolucion)
                .ToList();

            actionQueue = planner.plan(accionesDelObjetivo, sg.sgoals, beliefs);

            if (actionQueue != null && actionQueue.Count > 0)
            {
                //si el objetivo es conseguir monedas y el plan incluye farming, si al menos una accion que miremos es tipo farming (esto es importante porque 
                //pueden conseguir monedas con staystill pero no es de tipo farming, solo reservara una moneda si su plan es con farming
                if (nombreObjetivo == "ConseguirMonedas" &&
                    actionQueue.Any(accion => accion is Farming) &&
                    blackBoard != null)
                {
                    //si reclamarmoneda devuelve false, es que no hemos podido reservar la moneda de destinoActual para la unidad que estamos usando
                    if (blackBoard.ReclamarMoneda(unidad, destinoActual) == false)
                    {
                        actionQueue = null;  //el plan relacionado con esa moneda no se guarda porque ha fracasado al no poder reservarla
                        continue;  //pasamos al siguiente objetivo a ver si se puede hacer ahora un nuevo plan
                    }
                }

                currentGoal = sg;

                Debug.Log("[IA] " + unidad.datosTropa.nombreTropa + " elige " + nombreObjetivo +  " con prioridad " + ObtenerPrioridad(sg, ataqueEsteTurno, priorizarMoneda, prioridadEspera));

                break;
            }
            else
            {
                Debug.LogWarning(
                    "[GOAP] NO PLAN para el objetivo: " + nombreObjetivo
                );
            }
        }

        if (actionQueue == null || actionQueue.Count == 0)
            FinishTurn();
    }


    private void FinishTurn()
    {
        if (turnFinished)
            return;

        turnFinished = true;
        blackBoard.LiberarObjetivo(unidad);
        blackBoard.MarcarTurnoTerminado(unidad);
        CancelInvoke();

        OnTurnFinished?.Invoke(this);
    }


    public void RefreshBeliefs()
    {
        int pm = unidad.puntosMovimientoRestantes;

        beliefs.SetState("puntosMovimiento", pm);

        if (pm > 0)
            beliefs.SetState("puedeMoverse", 1);
        else
            beliefs.RemoveState("puedeMoverse");

        //para borrar la condicion del turno anterior antes de volver a comprobar la posicion. Si un enemigo cerca se ha movido lejos que no crea que sigue cerca
        beliefs.RemoveState("EnemigoAlLado");
        beliefs.RemoveState("AliadoAlLado");

        if (unidad.datosTropa.tipoTropa != TipoTropa.Happiny &&
            EnemigoAlLado() && !unidad.yaHaAtacadoEsteTurno )

        {
            beliefs.SetState("preparadoAtacar", 1);
            beliefs.SetState("EnemigoAlLado", 1);  //condicion necesaria para que el planificador incluta attack
        }

        else if (unidad.datosTropa.tipoTropa == TipoTropa.Happiny &&
            AliadoAlLado() && !unidad.yaHaAtacadoEsteTurno)
        {
            beliefs.SetState("preparadoAtacar", 1);
            beliefs.SetState("AliadoAlLado", 1);
        }

        else
        {
            beliefs.RemoveState("preparadoAtacar");
        }

        beliefs.RemoveState("enemigoConocido");
        beliefs.RemoveState("enemigoVisible");



        if (blackBoard == null || blackBoard.EnemigosConocidos() == null)
            return;

        foreach (var e in blackBoard.EnemigosConocidos())
        {
            if (e.unidad == null) continue;

            beliefs.SetState("enemigoConocido", 1);
            if (e.visibleAhora) beliefs.SetState("enemigoVisible", 1);
            break;
        }
    }

    private bool EnemigoAlLado()
    {
        if (blackBoard == null || objetivoUnidad == null) return false;

        var e = blackBoard.Obtener(objetivoUnidad);
        if (e == null || !e.visibleAhora) return false;

        HexTile mia = control.grid.ObtenerCasilla(unidad.coordenadaX, unidad.coordenadaY);
        return  control.evaluador.DistanciaHex(mia, objetivoUnidad) == 1;
        //if (control == null ||
        //    control.grid == null ||
        //    control.evaluador == null)
        //{
        //    return false;
        //}

        //HexTile casillaActual = control.grid.ObtenerCasilla(
        //    unidad.coordenadaX,
        //    unidad.coordenadaY
        //);

        //if (casillaActual == null)
        //    return false;

        //foreach (UnidadHex jugador in control.tropasJugador)
        //{
        //    if (jugador == null)
        //        continue;

        //    int distancia = control.evaluador.DistanciaHex(
        //        casillaActual,
        //        jugador
        //    );

        //    if (distancia == 1)
        //    {
        //        objetivoUnidad = jugador;
        //        destinoActual = null;
        //        return true;

        //    }
        //}

        //return false;
    }

    /*
    private bool AliadoAlLado()
    {
        if (control == null ||
            control.grid == null ||
            control.evaluador == null)
        {
            return false;
        }

        HexTile casillaActual = control.grid.ObtenerCasilla(
            unidad.coordenadaX,
            unidad.coordenadaY
        );

        if (casillaActual == null)
            return false;

        foreach (UnidadHex jugador in control.tropasEnemigas)
        {
            if (jugador == null)
                continue;

            int distancia = control.evaluador.DistanciaHex(
                casillaActual,
                jugador
            );

            if (distancia == 1)
            {
                objetivoUnidad = jugador;
                destinoActual = null;
                return true;

            }
        }

        return false;
    }*/

    private bool AliadoAlLado()
    {
        if (unidad == null || objetivoUnidad == null ||
            control == null || control.grid == null || control.evaluador == null)
        {
            return false;
        }

        if (objetivoUnidad == unidad || objetivoUnidad.esJugador != unidad.esJugador)
            return false;

        HexTile casillaActual = control.grid.ObtenerCasilla(
            unidad.coordenadaX, unidad.coordenadaY);

        return casillaActual != null &&
               control.evaluador.DistanciaHex(casillaActual, objetivoUnidad) == 1;
    }



    private bool PrepararCuracionPropia()
    {
        objetivoUnidad = null;
        destinoActual = null;

        SaludPersonaje salud = unidad.GetComponent<SaludPersonaje>();

        if (salud == null || salud.vidaActual <= 0 ||
            salud.vidaActual >= salud.vidaMaxima)
        {
            return false;
        }

        bool curaCoordinada = blackBoard != null && blackBoard.ReclamoDe(unidad) != null;

        Debug.Log(
            $"[Curarse] {unidad.datosTropa.nombreTropa} | " +
            $"Vida: {salud.vidaActual}/{salud.vidaMaxima} | " +
            $"Cura coordinada: {curaCoordinada}");

        if (curaCoordinada)
            return true;

        if (salud.vidaActual >= salud.vidaMaxima * 0.5f)
            return false;

        destinoActual = control.evaluador.BuscarCuraCercana(unidad);

        HexTile casillaActual = control.grid.ObtenerCasilla(
            unidad.coordenadaX, unidad.coordenadaY);

        return destinoActual != null && destinoActual != casillaActual;
    }

    private bool PrepararHuida()
    {
        objetivoUnidad = null;
        destinoActual = null;

        SaludPersonaje salud = unidad.GetComponent<SaludPersonaje>();

        if (salud == null || salud.vidaActual <= 0 ||
            unidad.puntosMovimientoRestantes <= 0)
        {
            return false;
        }

        EvaluadorTactico evaluador = control.evaluador;

        destinoActual = evaluador.CasillaConMenosDaño(
            unidad, out int dañoActual, out int dañoDestino);

        if (destinoActual != null)
        {
            Debug.Log($"[Huir] {unidad.datosTropa.nombreTropa} | " +
                      $"Daño previsto: {dañoActual} -> {dañoDestino}");
            return true;
        }

        if (dañoActual > 0)
            return false;

        int amenazas = evaluador.ContarAmenazasCercanas(unidad);
        bool vidaBaja = salud.vidaActual <= salud.vidaMaxima * 0.35f;
        bool dueloDesfavorable = evaluador.ContarAmenazasCercanas(unidad, true) > 0;

        if (dueloDesfavorable || amenazas >= 2 || (amenazas == 1 && vidaBaja))
            destinoActual = evaluador.CasillaMasLejana(unidad);

        return destinoActual != null;
    }

    private bool AsignarDestino(SubGoal sg, UnidadHex rivalObjetivo, HexTile monedaObjetivo)
    {
        if (objetivoAsignadoPorIAGlobal) return true;
        string clave = sg.sgoals.Keys.First();
        rutaCacheValida = false;

        List <HexTile> posiblesObjetivos = new List<HexTile>();


        switch (clave)
        {
            case "Evolucionar":
                objetivoUnidad = null;
                destinoActual = null;
                return control.ia != null
                       ? control.ia.PuntuarEvolucion(unidad) >= 0f
                       : control.PuedeEvolucionar(unidad);

            case "Atacar":
                objetivoUnidad = rivalObjetivo;
                destinoActual = null;

                return objetivoUnidad != null;

            case "Curarse":

                return PrepararCuracionPropia();

            /*destinoActual = control.evaluador.BuscarCuraCercana(unidad);  //propone un sitio donde curarse
            objetivoUnidad = null;

            //si hay referencia a la blackboard y un curandero ya se ha asignado la cura de la tropa
            if (blackBoard != null && blackBoard.ReclamoDe(unidad) != null)
                return true;  //Devolvemos true y SearchHeal ya se encargara de la coordinacion 

            //guardamos donde se encuentra la tropa actualmente
            HexTile casillaActual = control.grid.ObtenerCasilla( unidad.coordenadaX, unidad.coordenadaY);

            //para evitar que si ya se ha curado se quede en la misma casilla en el siguiente turno para curarse otra vez
            return destinoActual != null && destinoActual != casillaActual;*/

            case "ConseguirMonedas":
                destinoActual = monedaObjetivo;
                objetivoUnidad = null;
                return true;  //para que el goap pueda tener en cuenta staystill aunque el evaluador no encuentre una moneda disponible

            case "Proteger":
                objetivoUnidad = control.evaluador.AliadoHeridoMasCercano(this.unidad);
                destinoActual = null;

                return objetivoUnidad != null;

            case "Huir":

                return PrepararHuida();

            /*destinoActual = control.evaluador.CasillaMasLejana(unidad);
            objetivoUnidad = null;

            Debug.Log("asignar destino: " + (destinoActual != null));
            return destinoActual != null;*/

            case "Curar":  //bloque de happiny porque atiende a un aliado
                objetivoUnidad = control.evaluador.ObtenerAliadoCurar(this.unidad);
                destinoActual = null;
                return objetivoUnidad != null;

            case "Patrullar":
                objetivoUnidad = null;
                if (GestorWaypoints.Instancia == null)
                    return false;
                destinoActual = GestorWaypoints.Instancia.ObtenerDestinoPatrulla(unidad);
                return destinoActual != null;
        }
        return false;
    }


}