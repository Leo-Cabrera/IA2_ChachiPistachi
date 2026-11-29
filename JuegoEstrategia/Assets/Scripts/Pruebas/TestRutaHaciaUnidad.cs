
using UnityEngine;
using System.Collections.Generic;

public class TestRutaHaciaUnidad : MonoBehaviour
{
    public UnidadHex unidad;

    [ContextMenu("Probar Ruta Hacia Unidad")]
    public void ProbarRuta()
    {
        if (unidad == null)
        {
            Debug.LogError("[PRUEBA] No se ha asignado la unidad.");
            return;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
        {
            Debug.LogError(
                "[PRUEBA] Falta ControlUnidades o EvaluadorTactico."
            );
            return;
        }

        List<UnidadHex> objetivos = control.tropasJugador;

        if (objetivos == null || objetivos.Count == 0)
        {
            Debug.LogWarning(
                "[PRUEBA] No hay unidades del jugador."
            );
            return;
        }

        foreach (UnidadHex objetivo in objetivos)
        {
            if (objetivo == null)
                continue;

            List<HexTile> ruta =
                control.evaluador.RutaHaciaUnidad(unidad, objetivo);

            if (ruta == null || ruta.Count == 0)
            {
                Debug.Log(
                    "[PRUEBA] No hay ruta hacia " + objetivo.name
                );
                continue;
            }

            Debug.Log(
                "[PRUEBA] Ruta hacia " + objetivo.name +
                " encontrada. Casillas: " + ruta.Count
            );

            foreach (HexTile casilla in ruta)
            {
                Debug.Log(
                    "[PRUEBA] Casilla: (" +
                    casilla.coordenadaX + ", " +
                    casilla.coordenadaY + ")"
                );
            }
        }
    }


    [ContextMenu("Probar Ruta Hacia Tile")]
    public void ProbarRutaHaciaTile()
    {
        if (unidad == null)
        {
            Debug.LogError("[PRUEBA] No se ha asignado la unidad.");
            return;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
        {
            Debug.LogError("[PRUEBA] Falta ControlUnidades o EvaluadorTactico.");
            return;
        }

        if (control.grid == null)
        {
            Debug.LogError("[PRUEBA] No se ha encontrado el HexGrid.");
            return;
        }

        HexTile destino = control.grid.ObtenerCasilla(4, 4);

        if (destino == null)
        {
            Debug.LogError("[PRUEBA] No existe la casilla (4, 4).");
            return;
        }

        List<HexTile> ruta =
            control.evaluador.RutaHaciaTile(unidad, destino);

        if (ruta == null || ruta.Count == 0)
        {
            Debug.LogWarning(
                "[PRUEBA] No se ha encontrado una ruta hasta el destino."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Ruta encontrada hasta (" +
            destino.coordenadaX + ", " +
            destino.coordenadaY + "). Casillas: " + ruta.Count
        );

        foreach (HexTile casilla in ruta)
        {
            Debug.Log(
                "[PRUEBA] Casilla: (" +
                casilla.coordenadaX + ", " +
                casilla.coordenadaY + ")"
            );
        }
    }


    [ContextMenu("Probar Obtener Unidad Objetivo")]
    public void ProbarObtenerUnidadObjetivo()
    {
        if (unidad == null)
        {
            Debug.LogError("[PRUEBA] No se ha asignado la unidad.");
            return;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
        {
            Debug.LogError(
                "[PRUEBA] Falta ControlUnidades o EvaluadorTactico."
            );
            return;
        }

        UnidadHex objetivo =
            control.evaluador.ObtenerUnidadObjetivo(unidad);

        if (objetivo == null)
        {
            Debug.LogWarning(
                "[PRUEBA] No se ha encontrado ninguna unidad objetivo válida."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Unidad objetivo seleccionada: " +
            objetivo.name +
            " (X: " + objetivo.coordenadaX +
            ", Y: " + objetivo.coordenadaY + ")"
        );

        List<HexTile> ruta =
            control.evaluador.RutaHaciaUnidad(unidad, objetivo);

        if (ruta == null || ruta.Count == 0)
        {
            Debug.LogError(
                "[PRUEBA] La unidad seleccionada no tiene una ruta válida."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Ruta comprobada correctamente. Casillas: " +
            ruta.Count
        );
    }


    [ContextMenu("Probar Obtener Moneda Objetivo")]
    public void ProbarObtenerMonedaObjetivo()
    {
        if (unidad == null)
        {
            Debug.LogError("[PRUEBA] No se ha asignado la unidad.");
            return;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
        {
            Debug.LogError(
                "[PRUEBA] Falta ControlUnidades o EvaluadorTactico."
            );
            return;
        }

        HexTile objetivo =
            control.evaluador.ObtenerMonedaObjetivo(unidad);

        if (objetivo == null)
        {
            Debug.LogWarning(
                "[PRUEBA] No se ha encontrado ninguna moneda objetivo válida."
            );
            return;
        }

        if (objetivo.monedaEnCasilla == null)
        {
            Debug.LogError(
                "[PRUEBA] La casilla seleccionada no contiene ninguna moneda."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Moneda objetivo encontrada en (" +
            objetivo.coordenadaX + ", " +
            objetivo.coordenadaY + ")."
        );

        List<HexTile> ruta =
            control.evaluador.RutaHaciaTile(unidad, objetivo);

        if (ruta == null || ruta.Count == 0)
        {
            Debug.LogError(
                "[PRUEBA] No se ha encontrado una ruta válida hasta la moneda."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Ruta hacia la moneda comprobada correctamente. " +
            "Casillas: " + ruta.Count
        );
    }


    [ContextMenu("Probar Aliado Herido Mas Cercano")]
    public void ProbarAliadoHeridoMasCercano()
    {
        if (unidad == null)
        {
            Debug.LogError("[PRUEBA] No se ha asignado la unidad.");
            return;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
        {
            Debug.LogError(
                "[PRUEBA] Falta ControlUnidades o EvaluadorTactico."
            );
            return;
        }

        UnidadHex aliado =
            control.evaluador.AliadoHeridoMasCercano(unidad);

        if (aliado == null)
        {
            Debug.LogWarning(
                "[PRUEBA] No se ha encontrado ningún aliado herido accesible."
            );
            return;
        }

        SaludPersonaje salud = aliado.GetComponent<SaludPersonaje>();

        if (salud == null)
            salud = aliado.GetComponentInChildren<SaludPersonaje>();

        if (salud == null)
            salud = aliado.GetComponentInParent<SaludPersonaje>();

        if (salud == null)
        {
            Debug.LogError(
                "[PRUEBA] El aliado seleccionado no tiene SaludPersonaje."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Aliado herido seleccionado: " + aliado.name +
            ". Vida: " + salud.vidaActual +
            "/" + salud.vidaMaxima
        );

        List<HexTile> ruta =
            control.evaluador.RutaHaciaUnidad(unidad, aliado);

        if (ruta == null || ruta.Count == 0)
        {
            Debug.LogError(
                "[PRUEBA] No se ha encontrado una ruta válida hacia el aliado."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Ruta hacia el aliado comprobada correctamente. " +
            "Casillas: " + ruta.Count
        );
    }


    [ContextMenu("Probar Casilla Mas Lejana")]
    public void ProbarCasillaMasLejana()
    {
        if (unidad == null)
        {
            Debug.LogError("[PRUEBA] No se ha asignado la unidad.");
            return;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
        {
            Debug.LogError(
                "[PRUEBA] Falta ControlUnidades o EvaluadorTactico."
            );
            return;
        }

        HexTile casillaActual = control.grid.ObtenerCasilla(
            unidad.coordenadaX,
            unidad.coordenadaY
        );

        if (casillaActual == null)
        {
            Debug.LogError(
                "[PRUEBA] No se ha encontrado la casilla actual de la unidad."
            );
            return;
        }

        HexTile destino =
            control.evaluador.CasillaMasLejana(unidad);

        if (destino == null)
        {
            Debug.LogWarning(
                "[PRUEBA] No se ha encontrado una casilla que aumente la distancia."
            );
            return;
        }

        int distanciaInicial =
            control.evaluador.DistanciaHex(casillaActual, ObtenerJugadorMasCercano(control, casillaActual));

        int distanciaFinal =
            control.evaluador.DistanciaHex(destino, ObtenerJugadorMasCercano(control, destino));

        Debug.Log(
            "[PRUEBA] Casilla seleccionada: (" +
            destino.coordenadaX + ", " +
            destino.coordenadaY + ")."
        );

        Debug.Log(
            "[PRUEBA] Distancia inicial al jugador más cercano: " +
            distanciaInicial
        );

        Debug.Log(
            "[PRUEBA] Distancia final al jugador más cercano: " +
            distanciaFinal
        );
    }

    private UnidadHex ObtenerJugadorMasCercano(
        ControlUnidades control,
        HexTile casilla)
    {
        UnidadHex mejorJugador = null;
        int menorDistancia = int.MaxValue;

        foreach (UnidadHex jugador in control.tropasJugador)
        {
            if (jugador == null)
                continue;

            int distancia =
                control.evaluador.DistanciaHex(casilla, jugador);

            if (distancia < menorDistancia)
            {
                menorDistancia = distancia;
                mejorJugador = jugador;
            }
        }

        return mejorJugador;
    }

    [ContextMenu("Probar Buscar Cura Cercana")]
    public void ProbarBuscarCuraCercana()
    {
        if (unidad == null)
        {
            Debug.LogError("[PRUEBA] No se ha asignado la unidad.");
            return;
        }

        ControlUnidades control = ControlUnidades.instance;

        if (control == null || control.evaluador == null)
        {
            Debug.LogError(
                "[PRUEBA] Falta ControlUnidades o EvaluadorTactico."
            );
            return;
        }

        HexTile destino =
            control.evaluador.BuscarCuraCercana(unidad);

        if (destino == null)
        {
            Debug.LogWarning(
                "[PRUEBA] No se ha encontrado ningún refugio o sanador accesible."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Casilla de cura seleccionada: (" +
            destino.coordenadaX + ", " +
            destino.coordenadaY + ")."
        );

        bool esRefugio = false;

        if (GestorRefugios.Instancia != null &&
            GestorRefugios.Instancia.casillasRefugio != null)
        {
            esRefugio =
                GestorRefugios.Instancia.casillasRefugio.Contains(destino);
        }

        if (esRefugio)
        {
            Debug.Log(
                "[PRUEBA] El destino es un refugio. Curación: " +
                GestorRefugios.Instancia.cantidadCuracion
            );
        }
        else
        {
            bool encontradoSanador = false;

            if (control.tropasEnemigas != null)
            {
                foreach (UnidadHex aliado in control.tropasEnemigas)
                {
                    if (aliado == null ||
                        aliado.GetComponent<Heal>() == null)
                    {
                        continue;
                    }

                    List<HexTile> rutaSanador =
                        control.evaluador.RutaHaciaUnidad(unidad, aliado);

                    if (rutaSanador == null || rutaSanador.Count == 0)
                        continue;

                    HexTile casillaAdyacente =
                        rutaSanador[rutaSanador.Count - 1];

                    if (casillaAdyacente == destino)
                    {
                        encontradoSanador = true;

                        Debug.Log(
                            "[PRUEBA] El destino corresponde a una casilla " +
                            "adyacente al sanador: " + aliado.name
                        );
                    }
                }
            }

            if (!encontradoSanador)
            {
                Debug.LogError(
                    "[PRUEBA] El destino no se ha podido identificar " +
                    "como refugio ni como casilla adyacente a un sanador."
                );
                return;
            }
        }

        List<HexTile> ruta =
            control.evaluador.RutaHaciaTile(unidad, destino);

        if (ruta == null || ruta.Count == 0)
        {
            Debug.LogError(
                "[PRUEBA] No se ha encontrado una ruta válida hasta el destino."
            );
            return;
        }

        Debug.Log(
            "[PRUEBA] Ruta hacia la cura comprobada correctamente. " +
            "Casillas: " + ruta.Count
        );
    }





}
