
using UnityEngine;
using System.Collections.Generic;

public class EvaluadorTactico : MonoBehaviour
{
    public HexGrid grid;
    public MovimientoHex movimiento;

    [Header("Pesos")]
    public float pesoDistancia = 1f;
    public float pesoCoste = 0.1f;
    public float pesoPeligro = 1f;
    public float pesoVentajaTerreno = 1f;
    public float pesoTerrenoObjetivo = 0.5f;
    public int turnosMaximos = 2;

    [Header("Debug")]
    public bool debugCostes = false;

    //para que cada vez que el evaluador lea blackBoard, consulte que instancia esta disponible en ese momento
    private Blackboard blackBoard => Blackboard.Instancia;  



    // =========================================================
    // APROXIMACIÓN A ENEMIGOS
    // =========================================================


    public List<HexTile> RutaHaciaUnidad(UnidadHex enemigo, UnidadHex objetivo)
    {
        if (enemigo == null ||
            objetivo == null ||
            grid == null ||
            movimiento == null ||
            movimiento.pesosTerreno == null)
        {
            return new List<HexTile>();
        }

        HexTile casillaInicial = grid.ObtenerCasilla(
            enemigo.coordenadaX,
            enemigo.coordenadaY
        );

        HexTile casillaObjetivo = grid.ObtenerCasilla(
            objetivo.coordenadaX,
            objetivo.coordenadaY
        );

        if (casillaInicial == null || casillaObjetivo == null)
            return new List<HexTile>();

        List<HexTile> casillasAdyacentes =
            movimiento.ObtenerVecinas(casillaObjetivo);

        if (casillasAdyacentes == null ||
            casillasAdyacentes.Count == 0)
        {
            return new List<HexTile>();
        }

        List<HexTile> mejorRuta = new List<HexTile>();
        float menorCoste = float.MaxValue;

        foreach (HexTile casilla in casillasAdyacentes)
        {
            if (casilla == null ||
                !casilla.esTransitable ||
                movimiento.EstaOcupada(casilla, enemigo))
            {
                continue;
            }

            List<HexTile> ruta = movimiento.CalcularRuta(
                casillaInicial,
                casilla,
                enemigo
            );

            if (ruta == null || ruta.Count == 0)
                continue;

            float costeRuta = 0f;
            bool rutaValida = true;

            for (int i = 1; i < ruta.Count; i++)
            {
                int coste = movimiento.pesosTerreno.ObtenerCoste(
                    enemigo.datosTropa,
                    ruta[i].tipoTerreno
                );

                if (coste <= 0)
                {
                    rutaValida = false;
                    break;
                }

                costeRuta += coste;
            }

            if (!rutaValida)
                continue;

            if (costeRuta < menorCoste)
            {
                menorCoste = costeRuta;
                mejorRuta = ruta;
            }
        }

        if (debugCostes && mejorRuta.Count > 0)
        {
            Debug.Log(
                "[IA] Ruta hacia unidad elegida. Coste total: " +
                menorCoste
            );
        }

        return mejorRuta;
    }


    public List<HexTile> RutaHaciaTile(UnidadHex enemigo, HexTile objetivo)
    {
        if (enemigo == null ||
            objetivo == null ||
            grid == null ||
            movimiento == null ||
            movimiento.pesosTerreno == null)
        {
            return new List<HexTile>();
        }

        HexTile casillaInicial = grid.ObtenerCasilla(
            enemigo.coordenadaX,
            enemigo.coordenadaY
        );

        if (casillaInicial == null)
            return new List<HexTile>();

        if (!objetivo.esTransitable ||
            movimiento.EstaOcupada(objetivo, enemigo))
        {
            return new List<HexTile>();
        }

        if (casillaInicial == objetivo)
            return new List<HexTile> { casillaInicial };

        List<HexTile> ruta = movimiento.CalcularRuta(
            casillaInicial,
            objetivo,
            enemigo
        );

        if (ruta == null || ruta.Count == 0)
            return new List<HexTile>();

        float costeTotal = 0f;

        for (int i = 1; i < ruta.Count; i++)
        {
            int coste = movimiento.pesosTerreno.ObtenerCoste(
                enemigo.datosTropa,
                ruta[i].tipoTerreno
            );

            if (coste <= 0)
                return new List<HexTile>();

            costeTotal += coste;
        }

        if (debugCostes)
        {
            Debug.Log(
                "[IA] Ruta hacia tile (" +
                objetivo.coordenadaX + "," +
                objetivo.coordenadaY +
                "). Coste total: " + costeTotal
            );
        }

        return ruta;
    }

    public bool ConvieneEnfrentarse(UnidadHex unidad, UnidadHex rival, bool golpeInmediato)
    {
        ControlUnidades control = ControlUnidades.instance;

        if (control == null || unidad == null || rival == null ||
            unidad.datosTropa == null || rival.datosTropa == null ||
            unidad.esJugador == rival.esJugador)
        {
            return false;
        }

        SaludPersonaje saludPropia = unidad.GetComponent<SaludPersonaje>();
        SaludPersonaje saludRival = rival.GetComponent<SaludPersonaje>();

        if (saludPropia == null || saludRival == null ||
            saludPropia.vidaActual <= 0 || saludRival.vidaActual <= 0)
        {
            return false;
        }

        int dañoPropio = control.CalcularDañoAtaque(unidad, rival);
        int dañoRival = control.CalcularDañoAtaque(rival, unidad);

        if (dañoPropio <= 0)
            return false;

        if (dañoRival <= 0)
            return true;

        int golpesParaGanar = Mathf.CeilToInt(saludRival.vidaActual / (float)dañoPropio);
        int golpesParaPerder = Mathf.CeilToInt(saludPropia.vidaActual / (float)dañoRival);

        if (golpeInmediato)
            return golpesParaGanar <= golpesParaPerder;

        return golpesParaGanar < golpesParaPerder;
    }

    //busca entre los rivales visibles, comprueba la ventaja de tipo y se queda con el rival con desventaja y ruta mas barata hasta el
    public UnidadHex BuscarAtaqueFavorableEsteTurno(UnidadHex unidad)
    {
        ControlUnidades control = ControlUnidades.instance;  //para consultar la ventaja de tipo y el coste de movimiento

        if (control == null || blackBoard == null || unidad == null || unidad.datosTropa == null ||
            unidad.yaHaAtacadoEsteTurno || unidad.puntosMovimientoRestantes <= 0)
        {
            return null;  //si ocurre algo de esto devolvemos null porque no seria favorable ni posible, se acaba la busqueda
        }

        UnidadHex mejorRival = null;  //porque al inicio no tenemos candidato para ver a por cual renta ir
        float menorCoste = float.MaxValue;  //para que asi el primero que consiga  coste se meta en esta variable

        bool usaLimites = movimiento.UsaLimitesPorTerreno(unidad.datosTropa);

        Dictionary<HexTile, float> alcanzables = usaLimites
            ? movimiento.CalcularCasillasAlcanzables(unidad, unidad.puntosMovimientoRestantes)
            : null;

        foreach (var enemigo in blackBoard.EnemigosConocidos())  //enemigo es la del blackboard, de los rivales que tenemos guardados
        {
            UnidadHex rival = enemigo.unidad;  //guardamos ese enemigo con la referencia del tablero

            if (!enemigo.visibleAhora || rival == null || rival.esJugador == unidad.esJugador || 
                rival.datosTropa == null)  //si no es visible en el turno, si no hay rival, si las dos tropas son del mismo bando o si no tenemos datos
            {
                continue;  //pasamos a comprobar la siguiente tropa porque esta ya no nos sirve
            }

            if (ConvieneEnfrentarse(unidad, rival, false) == false ||
                blackBoard.AtaqueSaturado(rival, unidad))
            {
                continue;
            }

            /*
            //si no tiene ventaja sobre el rival, o no puede asignarse ese rival porque ya esta asignado a otros
            if (control.TieneVentajaTipo(unidad.datosTropa.tipoTropa, rival.datosTropa.tipoTropa) == false ||
                blackBoard.AtaqueSaturado(rival, unidad))
            {
                continue;  //cambiamos de rival a comprobar
            }*/

            SaludPersonaje salud = rival.GetComponent<SaludPersonaje>();  //guardamos la salud del rival que ha superado los ifs anteriores

            if (salud == null || salud.vidaActual <= 0)  //si hay algun problema con la slaud de ese personaje cambiamos
                continue;

            List<HexTile> ruta = RutaHaciaUnidad(unidad, rival);  //guardamos el camino hascia una casilla vecina al rival

            if (ruta == null || ruta.Count <= 1)   //si no hay ruta o es que no requiere movimientos
                continue;

            float costeRuta;

            if (usaLimites)
            {
                HexTile casillaAtaque = ruta[ruta.Count - 1];

                if (!alcanzables.TryGetValue(casillaAtaque, out costeRuta))
                    continue;
            }

            else
            {
                int movimientoRestante = unidad.puntosMovimientoRestantes;  //para una ruta que si hay movimiento guardamos los puntos

                //cada vuelta simula entrar en la siguiente casilla y resta lo que cuesta ese terreno, asi vemos su rentabilidad
                for (int i = 1; i < ruta.Count; i++)
                {
                    int coste = control.ObtenerCosteMovimiento(unidad, ruta[i]);

                    if (coste > movimientoRestante)  //si supera los movimientos esperados
                    {
                        movimientoRestante = -1;  //ponemos esto para marcar que la ruta no cabe 
                        break;  //salimos del bucle for
                    }

                    movimientoRestante -= coste;  //si no sale gurdamos el movimiento restante
                }

                if (movimientoRestante < 0) //si el movimiento que quedara fuera menor de 0, la ruta no se puede hacer
                    continue;  //vamos a otro rival

                costeRuta = unidad.puntosMovimientoRestantes - movimientoRestante;  //calculamos cuanto costaria esa ruta
            }

            if (costeRuta < menorCoste)  //asi podemos luego guardar cual es la ruta mas barata si ha encontrado varios rivales que cumplen requisitos
            {
                menorCoste = costeRuta;
                mejorRival = rival;
            }
        }

        return mejorRival;  //devolvemos el rival que haya ganado
    }

    public UnidadHex ObtenerUnidadObjetivo(UnidadHex enemigo)
    {
        UnidadHex elegido = BuscarObjetivo(enemigo, ignorarSaturados: false);
        if (elegido == null)                                  // si esta saturado ignorar la saturacion
            elegido = BuscarObjetivo(enemigo, ignorarSaturados: true);
        return elegido;
    }

    private UnidadHex BuscarObjetivo(UnidadHex enemigo, bool ignorarSaturados)
    {
        if (blackBoard == null)  //para evitar que el codigo intente usar una referencia vacia
            return null;

        List<UnidadHex> objetivos = blackBoard.UnidadesConocidas();

        if (enemigo == null ||
            ControlUnidades.instance == null ||
            objetivos == null)
        {
            return null;
        }

        float costeMaximo = enemigo.puntosMovimientoMaximos * turnosMaximos;

        UnidadHex mejorObjetivo = null;
        float menorCoste = float.MaxValue;

        foreach (UnidadHex objetivo in objetivos)
        {
            if (objetivo == null || !objetivo.esJugador)
                continue;

            if (ConvieneEnfrentarse(enemigo, objetivo, false) == false)
                continue;

            if (!ignorarSaturados && blackBoard != null &&
                blackBoard.AtaqueSaturado(objetivo, enemigo)) continue;

            List<HexTile> ruta = RutaHaciaUnidad(
                enemigo,
                objetivo
            );

            if (ruta == null || ruta.Count == 0)
                continue;

            float costeRuta = 0f;
            bool rutaValida = true;

            for (int i = 1; i < ruta.Count; i++)
            {
                int coste = movimiento.pesosTerreno.ObtenerCoste(
                    enemigo.datosTropa,
                    ruta[i].tipoTerreno
                );

                if (coste <= 0)
                {
                    rutaValida = false;
                    break;
                }

                costeRuta += coste;
            }

            if (!rutaValida)
                continue;

            if (costeRuta > costeMaximo) continue;

            if (costeRuta < menorCoste)
            {
                menorCoste = costeRuta;
                mejorObjetivo = objetivo;
            }
        }

        if (debugCostes && mejorObjetivo != null)
        {
            Debug.Log(
                "[IA] Objetivo elegido: " +
                mejorObjetivo.name +
                ". Coste de ruta: " + menorCoste
            );
        }

        return mejorObjetivo;
    }


    public HexTile ObtenerMonedaObjetivo(UnidadHex enemigo)
    {
        if (enemigo == null)
            return null;

        HexTile monedaObjetivo;

        ElegirRutaHaciaMoneda(
            enemigo,
            out monedaObjetivo
        );

        if (debugCostes && monedaObjetivo != null)
        {
            Debug.Log(
                "[IA] Moneda objetivo seleccionada en (" +
                monedaObjetivo.coordenadaX + "," +
                monedaObjetivo.coordenadaY + ")"
            );
        }

        return monedaObjetivo;
    }

    public UnidadHex AliadoHeridoMasCercano(UnidadHex enemigo)
    {
        UnidadHex elegido = BuscarVulnerable(enemigo, ignorarSaturados: false);
        if (elegido == null)                                  // si esta saturado ignorar la saturacion
            elegido = BuscarVulnerable(enemigo, ignorarSaturados: true);
        return elegido;
    }
    public UnidadHex BuscarVulnerable(UnidadHex enemigo, bool ignorarSaturados)
    {
        if (enemigo == null ||
            ControlUnidades.instance == null ||
            ControlUnidades.instance.tropasEnemigas == null ||
            movimiento == null ||
            movimiento.pesosTerreno == null)
        {
            return null;
        }
        float costeMaximo = enemigo.puntosMovimientoMaximos + 1;
        List<UnidadHex> aliados =
            ControlUnidades.instance.tropasEnemigas;

        UnidadHex mejorAliado = null;
        float menorCoste = float.MaxValue;

        foreach (UnidadHex aliado in aliados)
        {
            if (aliado == null ||
                aliado == enemigo ||
                aliado.esJugador)
            {
                continue;
            }

            if (!ignorarSaturados && blackBoard != null &&
                blackBoard.DefensaSaturada(aliado, enemigo)) continue;

            SaludPersonaje salud =
                aliado.GetComponent<SaludPersonaje>();

            if (salud == null)
                salud = aliado.GetComponentInChildren<SaludPersonaje>();

            if (salud == null)
                salud = aliado.GetComponentInParent<SaludPersonaje>();

            if (salud == null)
                continue;

            if (salud.vidaActual >= salud.vidaMaxima)
                continue;

            List<HexTile> ruta = RutaHaciaUnidad(
                enemigo,
                aliado
            );

            if (ruta == null || ruta.Count == 0)
                continue;

            float costeRuta = 0f;
            bool rutaValida = true;

            for (int i = 1; i < ruta.Count; i++)
            {
                int coste = movimiento.pesosTerreno.ObtenerCoste(
                    enemigo.datosTropa,
                    ruta[i].tipoTerreno
                );

                if (coste <= 0)
                {
                    rutaValida = false;
                    break;
                }

                costeRuta += coste;
            }

            if (!rutaValida)
                continue;
            if (costeRuta > costeMaximo) continue;
            if (costeRuta < menorCoste)
            {
                menorCoste = costeRuta;
                mejorAliado = aliado;
            }
        }

        if (debugCostes && mejorAliado != null)
        {
            Debug.Log(
                "[IA] Aliado herido elegido: " +
                mejorAliado.name +
                ". Coste de ruta: " + menorCoste
            );
        }

        return mejorAliado;
    }

    public UnidadHex ObtenerAliadoCurar(UnidadHex enemigo)
    {
        UnidadHex elegido = BuscarVulnerableCurar(enemigo, ignorarSaturados: false);
        if (elegido == null)                                  // si esta saturado ignorar la saturacion
            elegido = BuscarVulnerableCurar(enemigo, ignorarSaturados: true);
        return elegido;
    }
    public UnidadHex BuscarVulnerableCurar(UnidadHex enemigo, bool ignorarSaturados)
    {
        if (enemigo == null ||
            ControlUnidades.instance == null ||
            ControlUnidades.instance.tropasEnemigas == null ||
            movimiento == null ||
            movimiento.pesosTerreno == null)
        {
            return null;
        }
        List<UnidadHex> aliados =
            ControlUnidades.instance.tropasEnemigas;

        UnidadHex mejorAliado = null;
        float menorCoste = float.MaxValue;

        foreach (UnidadHex aliado in aliados)
        {
            if (aliado == null ||
                aliado == enemigo ||
                aliado.esJugador)
            {
                continue;
            }

            if (!ignorarSaturados && blackBoard != null &&
                blackBoard.CuraSaturada(aliado, enemigo)) continue;

            SaludPersonaje salud =
                aliado.GetComponent<SaludPersonaje>();

            if (salud == null)
                salud = aliado.GetComponentInChildren<SaludPersonaje>();

            if (salud == null)
                salud = aliado.GetComponentInParent<SaludPersonaje>();

            if (salud == null)
                continue;

            if (salud.vidaActual >= salud.vidaMaxima)
                continue;

            List<HexTile> ruta = RutaHaciaUnidad(
                enemigo,
                aliado
            );

            if (ruta == null || ruta.Count == 0)
                continue;

            float costeRuta = 0f;
            bool rutaValida = true;

            for (int i = 1; i < ruta.Count; i++)
            {
                int coste = movimiento.pesosTerreno.ObtenerCoste(
                    enemigo.datosTropa,
                    ruta[i].tipoTerreno
                );

                if (coste <= 0)
                {
                    rutaValida = false;
                    break;
                }

                costeRuta += coste;
            }

            if (!rutaValida)
                continue;
            if (costeRuta < menorCoste)
            {
                menorCoste = costeRuta;
                mejorAliado = aliado;
            }
        }

        if (debugCostes && mejorAliado != null)
        {
            Debug.Log(
                "[IA] Aliado herido elegido: " +
                mejorAliado.name +
                ". Coste de ruta: " + menorCoste
            );
        }

        return mejorAliado;
    }
    public bool DebeAcercarseElPaciente(UnidadHex paciente, UnidadHex curador)
    {
        if (paciente == null || curador == null) return false;

        List<HexTile> rutaPaciente = RutaHaciaUnidad(paciente, curador);
        if (rutaPaciente == null || rutaPaciente.Count == 0) return false;  // no puedo llegar

        float costePaciente = CosteRuta(paciente, rutaPaciente);
        if (costePaciente <= 0f) return false;                              // ya está al lado

        List<HexTile> rutaCurador = RutaHaciaUnidad(curador, paciente);
        if (rutaCurador == null || rutaCurador.Count == 0) return true;     // el curador no llega

        return costePaciente < CosteRuta(curador, rutaCurador);
    }
    private float CosteRuta(UnidadHex u, List<HexTile> ruta)
    {
        float total = 0f;
        for (int i = 1; i < ruta.Count; i++)
        {
            int c = movimiento.pesosTerreno.ObtenerCoste(u.datosTropa, ruta[i].tipoTerreno);
            if (c <= 0) return float.MaxValue;
            total += c;
        }
        return total;
    }

    /*
    public int CalcularDañoPrevisto(UnidadHex unidad)
    {
        ControlUnidades control = ControlUnidades.instance;

        if (unidad == null || unidad.datosTropa == null || control == null ||
            grid == null || movimiento == null ||
            movimiento.pesosTerreno == null || blackBoard == null)
        {
            return 0;
        }

        HexTile casillaActual = grid.ObtenerCasilla(
            unidad.coordenadaX, unidad.coordenadaY);

        if (casillaActual == null)
            return 0;

        List<HexTile> vecinas = movimiento.ObtenerVecinas(casillaActual);
        int dañoPrevisto = 0;

        foreach (var enemigo in blackBoard.EnemigosConocidos())
        {
            UnidadHex rival = enemigo.unidad;

            if (!enemigo.visibleAhora || rival == null ||
                rival.datosTropa == null || rival.esJugador == unidad.esJugador)
            {
                continue;
            }

            SaludPersonaje saludRival = rival.GetComponent<SaludPersonaje>();
            if (saludRival == null || saludRival.vidaActual <= 0)
                continue;

            int daño = control.CalcularDañoAtaque(rival, unidad);
            if (daño <= 0)
                continue;

            int presupuesto = movimiento.pesosTerreno.ObtenerPresupuesto(rival.datosTropa);
            Dictionary<HexTile, float> alcanzables =
                movimiento.CalcularCasillasAlcanzables(rival, presupuesto);

            if (vecinas.Exists(alcanzables.ContainsKey))
                dañoPrevisto += daño;
        }

        return dañoPrevisto;
    }*/

    public int CalcularDañoPrevisto(UnidadHex unidad)
    {
        if (unidad == null || grid == null)
            return 0;

        HexTile casilla = grid.ObtenerCasilla(unidad.coordenadaX, unidad.coordenadaY);
        if (casilla == null)
            return 0;

        return CalcularDañoPorCasilla(unidad, new[] { casilla })[casilla];
    }

    private Dictionary<HexTile, int> CalcularDañoPorCasilla(
        UnidadHex unidad, IEnumerable<HexTile> casillas)
    {
        Dictionary<HexTile, int> daños = new Dictionary<HexTile, int>();
        foreach (HexTile casilla in casillas)
            daños[casilla] = 0;

        ControlUnidades control = ControlUnidades.instance;
        if (unidad.datosTropa == null || control == null || movimiento == null ||
            movimiento.pesosTerreno == null || blackBoard == null)
        {
            return daños;
        }

        foreach (var enemigo in blackBoard.EnemigosConocidos())
        {
            UnidadHex rival = enemigo.unidad;
            if (!enemigo.visibleAhora || rival == null ||
                rival.datosTropa == null || rival.esJugador == unidad.esJugador)
            {
                continue;
            }

            SaludPersonaje saludRival = rival.GetComponent<SaludPersonaje>();
            if (saludRival == null || saludRival.vidaActual <= 0)
                continue;

            int daño = control.CalcularDañoAtaque(rival, unidad);
            if (daño <= 0)
                continue;

            int presupuesto = movimiento.pesosTerreno.ObtenerPresupuesto(rival.datosTropa);

            /*Dictionary<HexTile, float> alcanceRival =
                movimiento.CalcularCasillasAlcanzables(rival, presupuesto);

            foreach (HexTile casilla in casillas)
            {
                if (movimiento.ObtenerVecinas(casilla).Exists(alcanceRival.ContainsKey))
                    daños[casilla] += daño;
            }*/

            foreach (HexTile casilla in casillas)
            {
                Dictionary<HexTile, float> alcanceRival =
                    movimiento.CalcularCasillasAlcanzables(
                        rival, presupuesto, unidadSimulada: unidad, destinoSimulado: casilla);

                if (movimiento.ObtenerVecinas(casilla).Exists(alcanceRival.ContainsKey))
                    daños[casilla] += daño;
            }
        }

        return daños;
    }

    public int ContarAmenazasCercanas(UnidadHex unidad, bool soloDesfavorables = false)
    {
        if (unidad == null || grid == null || blackBoard == null)
            return 0;

        HexTile casillaActual = grid.ObtenerCasilla(
            unidad.coordenadaX, unidad.coordenadaY);

        if (casillaActual == null)
            return 0;

        int amenazas = 0;

        foreach (var enemigo in blackBoard.EnemigosConocidos())
        {
            UnidadHex rival = enemigo.unidad;

            if (!enemigo.visibleAhora || rival == null ||
                rival.esJugador == unidad.esJugador || rival.datosTropa == null ||
                rival.datosTropa.tipoTropa == TipoTropa.Happiny)
            {
                continue;
            }

            SaludPersonaje salud = rival.GetComponent<SaludPersonaje>();

            if (salud != null && salud.vidaActual > 0 &&
                DistanciaHex(casillaActual, rival) <= 2 &&
                (!soloDesfavorables || !ConvieneEnfrentarse(unidad, rival, true)))
            {
                amenazas++;
            }

            /*
            if (salud != null && salud.vidaActual > 0 &&
                DistanciaHex(casillaActual, rival) <= 2)
            {
                amenazas++;
            }*/
        }

        return amenazas;
    }

    public HexTile CasillaConMenosDaño(
    UnidadHex unidad, out int dañoActual, out int dañoDestino)
    {
        dañoActual = 0;
        dañoDestino = 0;

        if (unidad == null || grid == null || movimiento == null)
            return null;

        HexTile origen = grid.ObtenerCasilla(unidad.coordenadaX, unidad.coordenadaY);
        if (origen == null)
            return null;

        Dictionary<HexTile, float> alcanzables =
            movimiento.CalcularCasillasAlcanzables(unidad, unidad.puntosMovimientoRestantes);

        Dictionary<HexTile, int> daños = CalcularDañoPorCasilla(unidad, alcanzables.Keys);
        if (!daños.TryGetValue(origen, out dañoActual))
            return null;

        dañoDestino = dañoActual;
        HexTile mejorCasilla = null;
        float menorCoste = float.MaxValue;

        foreach (KeyValuePair<HexTile, float> candidata in alcanzables)
        {
            int daño = daños[candidata.Key];
            if (daño >= dañoActual)
                continue;

            if (daño < dañoDestino || (daño == dañoDestino && candidata.Value < menorCoste))
            {
                mejorCasilla = candidata.Key;
                dañoDestino = daño;
                menorCoste = candidata.Value;
            }
        }

        return mejorCasilla;
    }

    public HexTile CasillaMasLejana(UnidadHex enemigo)
    {
        if (enemigo == null ||
            grid == null ||
            movimiento == null ||
            ControlUnidades.instance == null ||
            ControlUnidades.instance.tropasJugador == null)
        {
            return null;
        }

        List<UnidadHex> tropasJugador =
            ControlUnidades.instance.tropasJugador;

        if (tropasJugador.Count == 0)
            return null;

        HexTile casillaActual = grid.ObtenerCasilla(
            enemigo.coordenadaX,
            enemigo.coordenadaY
        );

        if (casillaActual == null)
            return null;

        int distanciaMinimaActual = int.MaxValue;
        bool hayObjetivos = false;

        foreach (UnidadHex objetivo in tropasJugador)
        {
            if (objetivo == null || !objetivo.esJugador)
                continue;

            int distancia = DistanciaHex(casillaActual, objetivo);

            if (distancia < distanciaMinimaActual)
                distanciaMinimaActual = distancia;

            hayObjetivos = true;
        }

        if (!hayObjetivos)
            return null;

        Dictionary<HexTile, float> alcanzables =
            movimiento.CalcularCasillasAlcanzables(
                enemigo,
                enemigo.puntosMovimientoRestantes
            );

        if (alcanzables == null || alcanzables.Count == 0)
            return null;

        HexTile mejorCasilla = null;
        int mejorDistanciaMinima = distanciaMinimaActual;

        foreach (KeyValuePair<HexTile, float> par in alcanzables)
        {
            HexTile candidata = par.Key;

            if (candidata == null || candidata == casillaActual)
                continue;

            int distanciaMinima = int.MaxValue;

            foreach (UnidadHex objetivo in tropasJugador)
            {
                if (objetivo == null || !objetivo.esJugador)
                    continue;

                int distancia = DistanciaHex(candidata, objetivo);

                if (distancia < distanciaMinima)
                    distanciaMinima = distancia;
            }

            if (distanciaMinima > mejorDistanciaMinima)
            {
                mejorDistanciaMinima = distanciaMinima;
                mejorCasilla = candidata;
            }
        }

        if (debugCostes)
        {
            if (mejorCasilla != null)
            {
                Debug.Log(
                    "[IA] Huida elegida hacia (" +
                    mejorCasilla.coordenadaX + "," +
                    mejorCasilla.coordenadaY +
                    "). Distancia mínima: " +
                    mejorDistanciaMinima
                );
            }
            else
            {
                Debug.Log(
                    "[IA] No hay una casilla que permita alejarse " +
                    "de todas las tropas del jugador."
                );
            }
        }

        return mejorCasilla;
    }


    public HexTile BuscarCuraCercana(UnidadHex enemigo)
    {
        if (enemigo == null ||
            grid == null ||
            movimiento == null ||
            movimiento.pesosTerreno == null)
        {
            return null;
        }

        HexTile mejorDestino = null;
        float menorCoste = float.MaxValue;

        // =====================================================
        // 1. BUSCAR EL REFUGIO MÁS CERCANO
        // =====================================================

        if (GestorRefugios.Instancia != null &&
            GestorRefugios.Instancia.casillasRefugio != null)
        {
            List<HexTile> refugios =
                GestorRefugios.Instancia.casillasRefugio;

            foreach (HexTile refugio in refugios)
            {
                if (refugio == null)
                    continue;

                List<HexTile> ruta = RutaHaciaTile(
                    enemigo,
                    refugio
                );

                if (ruta == null || ruta.Count == 0)
                    continue;

                float costeRuta = 0f;
                bool rutaValida = true;

                for (int i = 1; i < ruta.Count; i++)
                {
                    int coste = movimiento.pesosTerreno.ObtenerCoste(
                        enemigo.datosTropa,
                        ruta[i].tipoTerreno
                    );

                    if (coste <= 0)
                    {
                        rutaValida = false;
                        break;
                    }

                    costeRuta += coste;
                }

                if (!rutaValida)
                    continue;

                if (costeRuta < menorCoste)
                {
                    menorCoste = costeRuta;
                    mejorDestino = refugio;
                }
            }
        }

        // =====================================================
        // 2. BUSCAR EL CURANDERO MÁS CERCANO
        // =====================================================

        if (ControlUnidades.instance != null &&
            ControlUnidades.instance.tropasEnemigas != null)
        {
            List<UnidadHex> aliados =
                ControlUnidades.instance.tropasEnemigas;

            foreach (UnidadHex aliado in aliados)
            {
                if (aliado == null ||
                    aliado == enemigo ||
                    aliado.esJugador)
                {
                    continue;
                }

                // Solo los aliados con Heal son curanderos.
                Heal curandero = aliado.GetComponent<Heal>();

                if (curandero == null)
                    continue;

                // Buscamos una ruta hasta una casilla adyacente
                // al curandero, nunca hasta su casilla ocupada.
                List<HexTile> ruta = RutaHaciaUnidad(
                    enemigo,
                    aliado
                );

                if (ruta == null || ruta.Count == 0)
                    continue;

                float costeRuta = 0f;
                bool rutaValida = true;

                for (int i = 1; i < ruta.Count; i++)
                {
                    int coste = movimiento.pesosTerreno.ObtenerCoste(
                        enemigo.datosTropa,
                        ruta[i].tipoTerreno
                    );

                    if (coste <= 0)
                    {
                        rutaValida = false;
                        break;
                    }

                    costeRuta += coste;
                }

                if (!rutaValida)
                    continue;

                if (costeRuta < menorCoste)
                {
                    menorCoste = costeRuta;

                    // El último elemento de la ruta es la casilla
                    // libre desde la que podrá recibir la curación.
                    mejorDestino = ruta[ruta.Count - 1];
                }
            }
        }

        if (debugCostes)
        {
            if (mejorDestino != null)
            {
                Debug.Log(
                    "[IA] Destino de curación elegido en (" +
                    mejorDestino.coordenadaX + "," +
                    mejorDestino.coordenadaY +
                    "). Coste de ruta: " + menorCoste
                );
            }
            else
            {
                Debug.Log(
                    "[IA] No se ha encontrado ningún refugio " +
                    "ni curandero accesible."
                );
            }
        }

        return mejorDestino;
    }


    public List<HexTile> ElegirRuta(
        UnidadHex enemigo,
        List<UnidadHex> objetivos)
    {
        if (enemigo == null ||
            objetivos == null ||
            objetivos.Count == 0)
        {
            return new List<HexTile>();
        }

        HexTile casillaEnemigo = grid.ObtenerCasilla(
            enemigo.coordenadaX,
            enemigo.coordenadaY
        );

        if (casillaEnemigo == null)
            return new List<HexTile>();

        Dictionary<HexTile, float> alcanzables =
            movimiento.CalcularCasillasAlcanzables(
                enemigo,
                enemigo.puntosMovimientoRestantes
            );

        if (alcanzables.Count == 0)
            return new List<HexTile>();

        HexTile mejorCasilla = null;
        UnidadHex mejorObjetivo = null;

        float mejorPuntuacion = float.MinValue;
        float puntuacionActual = float.MinValue;

        foreach (UnidadHex objetivo in objetivos)
        {
            if (objetivo == null)
                continue;

            float puntuacion = PuntuarCasilla(
                casillaEnemigo,
                0f,
                enemigo,
                objetivo
            );

            if (puntuacion > puntuacionActual)
                puntuacionActual = puntuacion;
        }

        foreach (var par in alcanzables)
        {
            HexTile casilla = par.Key;

            if (casilla == casillaEnemigo)
                continue;

            float coste = par.Value;

            foreach (UnidadHex objetivo in objetivos)
            {
                if (objetivo == null)
                    continue;

                float puntuacion = PuntuarCasilla(
                    casilla,
                    coste,
                    enemigo,
                    objetivo
                );

                if (EsMejor(
                    casilla,
                    objetivo,
                    puntuacion,
                    mejorCasilla,
                    mejorObjetivo,
                    mejorPuntuacion))
                {
                    mejorPuntuacion = puntuacion;
                    mejorCasilla = casilla;
                    mejorObjetivo = objetivo;
                }
            }
        }

        if (mejorCasilla == null)
            return new List<HexTile>();

        if (mejorPuntuacion <= puntuacionActual + 0.05f)
        {
            Debug.Log(
                "[IA] Se moverá igualmente para probar la ruta."
            );
        }

        List<HexTile> ruta = movimiento.CalcularRuta(
            casillaEnemigo,
            mejorCasilla,
            enemigo
        );

        return ruta;
    }


    // =========================================================
    // NUEVO: BÚSQUEDA DE MONEDAS
    // =========================================================

    //este metodo calcula cuatas monedas de mas o menos ganaria la tropa si se mueve a por la moneda
    //los parametros son: lo que cobraria al llegar, cuantos turnos gastaria para llegar, lo que cobra por quedarse quieta en un turno
    private int VentajaMoneda(int valorMoneda, int turnos, int recompensaPorTurno)
    {
        int monedasSiEspera = turnos * recompensaPorTurno;   //calculamos cuanto cobraria si estuviera quieta en vez ir a por la moneda
        return valorMoneda - monedasSiEspera;  
        //devolvemos si renta moverse o no. EJ: si la moneda cuesta 5 y tarda 3 turnos donde cobra 1 moneda por turno -> 5-3 = 2, consigue más moviendose
    }

    public int TurnosParaRecorrer(UnidadHex unidad, List<HexTile> ruta)
    {
        ControlUnidades control = ControlUnidades.instance;

        if (control == null || unidad == null || unidad.datosTropa == null ||
            ruta == null || ruta.Count == 0)
        {
            return int.MaxValue;
        }

        int turnos = 1;
        int presupuesto = unidad.puntosMovimientoMaximos;
        int restantes = unidad.puntosMovimientoRestantes;

        for (int i = 1; i < ruta.Count; i++)
        {
            int coste = control.ObtenerCosteMovimiento(unidad, ruta[i]);

            if (coste == int.MaxValue || coste > presupuesto)
                return int.MaxValue;

            if (coste > restantes)
            {
                turnos++;
                restantes = presupuesto;
            }

            restantes -= coste;
        }

        return turnos;
    }

    /*lo usamos para saber si segui una ruta, cuantas monedas de mas o de menos se ganarian en comparacion con quedarse quieto
    //recibe la unidad que valora el viaje, la lista de casillas del camino, el mobjeto moneda que leemos su valor
    public int VentajaRutaMoneda(UnidadHex unidad, List<HexTile> ruta, Moneda moneda)
    {
        ControlUnidades control = ControlUnidades.instance;

        if (control == null || unidad == null || unidad.datosTropa == null ||
            moneda == null || ruta == null || ruta.Count <= 1 ||  //ruta vacia o que solo contiene la casilla actual
            unidad.puntosMovimientoMaximos <= 0)  //no tiene puntos de movimiento
        {
            return 0;  //si devuelve 0 la ruta queda descartada, porque al elegir moneda solo aceptamos ventajas >0
        }

        int costeTotal = 0;

        //i = 1 porque entrar en la casilla donde ya estás no cuesta movimiento
        for (int i = 1; i < ruta.Count; i++)
        {
            int coste = control.ObtenerCosteMovimiento(unidad, ruta[i]);  //calcula el coste de entrar en la siguiente casilla

            //sumamos el coste de entrar en cada casilla y descartamos la ruta si hay un paso imposible o si no podemos empezar este turno
            if (coste == int.MaxValue ||
                coste > unidad.puntosMovimientoMaximos ||
                (i == 1 && coste > unidad.puntosMovimientoRestantes))
            {
                return 0;
            }

            costeTotal += coste;
        }

        //estima cuantos tunos se usarian para el viaje (si da decimal se redondea hacia arriba)
        int turnos = Mathf.CeilToInt(costeTotal / (float)unidad.puntosMovimientoMaximos);
        
        //calcula la recompensa por quedarse quieta la tropa. NIvel 0 cobra 1, nivel 1 cobra 2, nivel 2 cobra 3
        int recompensa = Mathf.Clamp(unidad.datosTropa.nivel, 0, 2) + 1;

        //usamos el metodo de antes para comparar el valor de la moneda con lo que se ganaria quedandose quieto
        return VentajaMoneda(moneda.valor, turnos, recompensa);
    }*/

    //probamos otra manera de ver si recibimos ventaja o no
    public int VentajaRutaMoneda(UnidadHex unidad, List<HexTile> ruta, Moneda moneda)
    {
        if (unidad == null || unidad.datosTropa == null ||
            moneda == null || ruta == null || ruta.Count <= 1)
        {
            return 0;
        }

        ControlUnidades control = ControlUnidades.instance;
        if (control == null ||
            control.ObtenerCosteMovimiento(unidad, ruta[1]) > unidad.puntosMovimientoRestantes)
        {
            return 0;
        }

        int turnos = TurnosParaRecorrer(unidad, ruta);
        if (turnos == int.MaxValue)
            return 0;

        int recompensa = Mathf.Clamp(unidad.datosTropa.nivel, 0, 2) + 1;
        return VentajaMoneda(moneda.valor, turnos, recompensa);
    }

    public List<HexTile> ElegirRutaHaciaMoneda(UnidadHex unidad, out HexTile monedaObjetivo)
    {
        monedaObjetivo = null;

        if (unidad == null ||
            grid == null ||
            movimiento == null)
        {
            return new List<HexTile>();
        }

        HexTile casillaInicial = grid.ObtenerCasilla(
            unidad.coordenadaX,
            unidad.coordenadaY
        );

        if (casillaInicial == null)
            return new List<HexTile>();

        HexTile[,] todasLasCasillas =
            grid.ObtenerTodasLasCasillas();

        if (todasLasCasillas == null)
            return new List<HexTile>();

        List<HexTile> mejorRuta = new List<HexTile>();

        //float menorCoste = float.MaxValue;
        int mejorVentaja = 0;

        foreach (HexTile casilla in todasLasCasillas)
        {
            if (casilla == null ||
                casilla.monedaEnCasilla == null ||
                !casilla.esTransitable)
            {
                continue;
            }

            //el blackboard está referenciado. Luego se hace que se mire si la moneda que miramos está reservada
            //si está reservada por una unidad distinta del la unidad que le pasamos devolverá true, sino devolverá false
            if (Blackboard.Instancia != null && Blackboard.Instancia.MonedaReservada(unidad, casilla))
            {
                continue;  //si esta la moneda reservada pasamos a la siguiente vuelta del foreach,asi no calcula la ruta 
                           //hacia una moneda que no tiene asignada, y podrá pasar a valorar otra moneda
            }

            /*if (casilla == casillaInicial)
            {
                monedaObjetivo = casilla;
                return new List<HexTile> { casillaInicial };
            }

            List<HexTile> ruta = movimiento.CalcularRuta(
                casillaInicial,
                casilla,
                unidad
            );

            if (ruta == null || ruta.Count <= 1)
                continue;

            float costeRuta = 0f;

            for (int i = 1; i < ruta.Count; i++)
            {
                int coste = movimiento.pesosTerreno.ObtenerCoste(
                    unidad.datosTropa,
                    ruta[i].tipoTerreno
                );

                if (coste <= 0)
                {
                    costeRuta = float.MaxValue;
                    break;
                }

                costeRuta += coste;
            }

            if (costeRuta < menorCoste)
            {
                menorCoste = costeRuta;
                mejorRuta = ruta;
                monedaObjetivo = casilla;
            }*/

            List<HexTile> ruta = RutaHaciaTile(unidad, casilla); //busca el camino desde la tropa hasta la casilla que estamos revisando
            Moneda moneda = casilla.monedaEnCasilla.GetComponent<Moneda>();  //obtenemos los datos de la moneda en esa casilla
            int ventaja = VentajaRutaMoneda(unidad, ruta, moneda);  //llamamos al metodo creado antes para ver si rnenta la ruta

            if (debugCostes && moneda != null && unidad.datosTropa.tipoTropa == TipoTropa.Turtwig)
            {
                int turnos = TurnosParaRecorrer(unidad, ruta);
                string tiempo = turnos == int.MaxValue ? "sin ruta válida" : $"{turnos} turno(s)";

                Debug.Log($"[MONEDA TURTWIG] Casilla ({casilla.coordenadaX}, {casilla.coordenadaY}) " +
                          $"| Valor: {moneda.valor} | Llegada: {tiempo} | Ventaja: {ventaja}");
            }


            //EJ: si la primera moneda da −1, el if falla porque −1 es menor que 0. Si la segunda da +1, la guardamos
            //si todas dan 0 o menos, monedaObjetivo sigue en null y el GOAP podra valorar StayStill
            if (ventaja > mejorVentaja) 
            {
                mejorVentaja = ventaja;  //cambiariamos la mejor ventaja ahora porque es mejor 1 que 0 
                mejorRuta = ruta;  //la mejor ruta la actualizamos tambien
                monedaObjetivo = casilla;  //y marcamos esa casilla como nuestro objetivo
            }
        }

        if (monedaObjetivo == null)
            return new List<HexTile>();

        if (debugCostes)
        {
            Debug.Log(
                "[Farming] Moneda elegida en (" +
                monedaObjetivo.coordenadaX + "," +
                monedaObjetivo.coordenadaY +
                "). Ventaja: " + mejorVentaja
            );
        }

        return mejorRuta;
    }


    // =========================================================
    // PUNTUACIÓN TÁCTICA
    // =========================================================

    public float PuntuarCasilla(
        HexTile casilla,
        float coste,
        UnidadHex enemigo,
        UnidadHex objetivo)
    {
        if (casilla == null || objetivo == null)
            return float.MinValue;

        float puntuacion = 0f;

        puntuacion -= DistanciaHex(casilla, objetivo) *
                      pesoDistancia;

        puntuacion -= coste * pesoCoste;

        puntuacion -= CalcularPeligro(casilla, enemigo) *
                      pesoPeligro;

        int afinidadCasilla =
            movimiento.pesosTerreno.ObtenerAfinidad(
                enemigo.datosTropa,
                casilla.tipoTerreno
            );

        float ventajaCasilla = afinidadCasilla - 1;

        puntuacion += ventajaCasilla * pesoVentajaTerreno;

        HexTile casillaObjetivo = grid.ObtenerCasilla(
            objetivo.coordenadaX,
            objetivo.coordenadaY
        );

        if (casillaObjetivo != null)
        {
            int afinidadObjetivo =
                movimiento.pesosTerreno.ObtenerAfinidad(
                    enemigo.datosTropa,
                    casillaObjetivo.tipoTerreno
                );

            float ventajaObjetivo = afinidadObjetivo - 1;

            puntuacion += ventajaObjetivo *
                          pesoTerrenoObjetivo;
        }

        return puntuacion;
    }


    private bool EsMejor(
        HexTile candidata,
        UnidadHex objetivoCandidato,
        float puntuacion,
        HexTile actual,
        UnidadHex objetivoActual,
        float mejorPuntuacion)
    {
        if (actual == null)
            return true;

        const float epsilon = 0.001f;

        if (puntuacion > mejorPuntuacion + epsilon)
            return true;

        if (puntuacion < mejorPuntuacion - epsilon)
            return false;

        int distanciaCandidata =
            DistanciaHex(candidata, objetivoCandidato);

        int distanciaActual =
            DistanciaHex(actual, objetivoActual);

        if (distanciaCandidata != distanciaActual)
            return distanciaCandidata < distanciaActual;

        if (candidata.coordenadaX != actual.coordenadaX)
            return candidata.coordenadaX < actual.coordenadaX;

        if (candidata.coordenadaY != actual.coordenadaY)
            return candidata.coordenadaY < actual.coordenadaY;

        if (objetivoCandidato.coordenadaX !=
            objetivoActual.coordenadaX)
        {
            return objetivoCandidato.coordenadaX <
                   objetivoActual.coordenadaX;
        }

        return objetivoCandidato.coordenadaY <
               objetivoActual.coordenadaY;
    }


    public float CalcularPeligro(
        HexTile casilla,
        UnidadHex unidad)
    {
        List<HexTile> vecinas =
            movimiento.ObtenerVecinas(casilla);

        if (vecinas.Count == 0)
            return 1f;

        float peligro = 0f;

        foreach (HexTile v in vecinas)
        {
            if (!v.esTransitable ||
                movimiento.EstaOcupada(v, unidad))
            {
                peligro += 1f;
                continue;
            }

            int coste =
                movimiento.pesosTerreno.ObtenerCoste(
                    unidad.datosTropa,
                    v.tipoTerreno
                );

            if (coste <= 0)
            {
                peligro += 1f;
                continue;
            }

            peligro += Mathf.Clamp01((coste - 1) / 2f);
        }

        return peligro / vecinas.Count;
    }


    public int DistanciaHex(HexTile a, UnidadHex b)
    {
        if (a == null || b == null)
            return 999;

        HexTile c = grid.ObtenerCasilla(
            b.coordenadaX,
            b.coordenadaY
        );

        if (c == null)
            return 999;

        return DistanciaHexEntreCasillas(a, c);
    }


    private int DistanciaHexEntreCasillas(
        HexTile a,
        HexTile b)
    {
        int aq = a.coordenadaX;
        int ar = a.coordenadaY -
            (a.coordenadaX - (a.coordenadaX & 1)) / 2;

        int bq = b.coordenadaX;
        int br = b.coordenadaY -
            (b.coordenadaX - (b.coordenadaX & 1)) / 2;

        int as_ = -aq - ar;
        int bs = -bq - br;

        return (
            Mathf.Abs(aq - bq) +
            Mathf.Abs(ar - br) +
            Mathf.Abs(as_ - bs)
        ) / 2;
    }
}
