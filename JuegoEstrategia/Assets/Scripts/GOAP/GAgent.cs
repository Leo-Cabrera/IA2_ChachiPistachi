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

    
        // Si no quedan puntos de movimiento,
        // comprobamos si todavía puede atacar.
        if (unidad.puntosMovimientoRestantes <= 0)
        {
            RefreshBeliefs();

            if (!beliefs.HasState("preparadoAtacar") ||
                unidad.yaHaAtacadoEsteTurno)
            {
                FinishTurn();
                return;
            }
        }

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

    //necesitamos este metodo aqui para que el goap conozca la posible nueva prioridad del objetivo de la tropa (atacar...)
    private int ObtenerPrioridad(SubGoal objetivo)
    {
        int prioridadBase = goals[objetivo];  //obtenemos la prioridad inicial que tiene la tropa en ese objetivo (atacar->prioridad 5)

        if (control != null && control.ia != null)  //si tenemos accesor a ControlUnidades e IAGlobal
        {
            //accedemos a la ia global y llamamos al metodo Prioridad, como tenemos almacenados los objetivos como un subogoal
            // usamos lo de sgoals.key.first para extraer el nombre del objetivo en el que estemos y que asi sea un string que es lo que pide el metodo de iaglobal

            return control.ia.Prioridad(objetivo.sgoals.Keys.First(), prioridadBase);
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

        // Conservamos las prioridades de cada tropa.
        // Solo aleatorizamos los objetivos con igual prioridad.
        List<SubGoal> availableGoals = goals.Keys
            .OrderByDescending(g => ObtenerPrioridad(g)) //ahora por cada objetivo se llama a obtener prioridad para consultar la estrategia de la fsm
            .ThenBy(g => Random.value)
            .ToList();

        foreach (SubGoal sg in availableGoals)
        {
            string nombreObjetivo = sg.sgoals.Keys.First();

            if (!AsignarDestino(sg))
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

            actionQueue = planner.plan(actions, sg.sgoals, beliefs);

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

                Debug.Log("[IA] " + unidad.datosTropa.nombreTropa + " elige " + nombreObjetivo +  " con prioridad " + ObtenerPrioridad(sg));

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


        if (EnemigoAlLado() && !unidad.yaHaAtacadoEsteTurno || AliadoAlLado())

        {
            beliefs.SetState("preparadoAtacar", 1);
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
    }

    private bool AsignarDestino(SubGoal sg)
    {
        if (objetivoAsignadoPorIAGlobal) return true;
        string clave = sg.sgoals.Keys.First();
        rutaCacheValida = false;

        List <HexTile> posiblesObjetivos = new List<HexTile>();


        switch (clave)
        {
            case "Atacar":
                //codigo viejo
                objetivoUnidad = control.evaluador.ObtenerUnidadObjetivo(this.unidad);
                destinoActual = null;
                //fin codigo viejo

                //posiblesObjetivos = control.evaluador.ObtenerEnemigosCercanos(this.unidad);
                //foreach (HexTile objetivo in posiblesObjetivos)
                //{
                //    if (blackBoard.ReclamarObjetivo(this.unidad, objetivo))
                //    {
                //        objetivoUnidad = objetivo;
                //        destinoActual = null;
                //        return true;
                //    }
                //}
                return objetivoUnidad != null;

            case "Curarse":
                destinoActual = control.evaluador.BuscarCuraCercana(this.unidad);
                objetivoUnidad = null;
                if (!blackBoard.ReclamarObjetivoCuracion(this.unidad, this.unidad)) return false;
                //esto hay que revisarlo porque estaría bien que su objetivo si van a curarlo
                //sea la unidad de cura o que se quede quieto
                return destinoActual != null;

            case "ConseguirMonedas":
                destinoActual = control.evaluador.ObtenerMonedaObjetivo(this.unidad);
                objetivoUnidad = null;
                //fin codigo viejo

                //posiblesObjetivos = control.evaluador.ReclamarMoneda(this.unidad);
                //foreach (HexTile objetivo in posiblesObjetivos)
                //{
                //    if (blackBoard.ReclamarObjetivoCuracion(this.unidad, objetivo))
                //    {
                //        objetivoUnidad = null;
                //        destinoActual = objetivo;
                //        return true;
                //    }
                //}
                //return destinoActual != null;

                return true;  //para que el goap pueda tener en cuenta staystill aunque el evaluador no encuentre una moneda disponible

            case "Proteger":
                objetivoUnidad = control.evaluador.AliadoHeridoMasCercano(this.unidad);
                destinoActual = null;
                //fin codigo viejo

                //posiblesObjetivos = control.evaluador.AliadoHeridoMasCercano(this.unidad);
                //foreach (HexTile objetivo in posiblesObjetivos)
                //{
                //    if (blackBoard.ReclamarObjetivoProteccion(this.unidad, objetivo))
                //    {
                //        objetivoUnidad = objetivo;
                //        destinoActual = null;
                //        return true;
                //    }
                //}
                return objetivoUnidad != null;

            case "Huir":
                destinoActual = control.evaluador.CasillaMasLejana(control.evaluador.ObtenerUnidadObjetivo(this.unidad));
                objetivoUnidad = null;
                Debug.Log("asignar destino: " + (destinoActual != null));
                return destinoActual != null;

            case "Curar":
                objetivoUnidad = control.evaluador.AliadoHeridoMasCercano(this.unidad);
                destinoActual = null;
                //fin codigo viejo

                //posiblesObjetivos = control.evaluador.BuscarCuraCercana(this.unidad);
                //foreach (HexTile objetivo in posiblesObjetivos)
                //{
                //    if (blackBoard.ReclamarObjetivoCuracion(this.unidad, objetivo))
                //    {
                //        objetivoUnidad = objetivo;
                //        destinoActual = null;
                //        return true;
                //    }
                //}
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