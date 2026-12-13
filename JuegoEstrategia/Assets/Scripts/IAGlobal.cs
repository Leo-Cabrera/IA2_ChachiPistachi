using UnityEngine;
using System.Collections.Generic;

public class IAGlobal : MonoBehaviour
{
    public enum Estado  //de momento vamos a hacer estos estados para la IA
    {
        Compra,
        Economia,
        Ataque,
        Defensa
    }

    //para alamcenar el estado de la IA, inicialmente estará comprando en la tienda
    public Estado estado = Estado.Compra;

    public Tienda tienda;  //gaurdamos referencia a nuestra tienda
    public ControlUnidades control;  //para acceder a cosas de las tropas, como monedas, etc

    private List<List<int>> mejoresEquipos = new List<List<int>>(); //guardara los equipos que haya obtenido la mejor puntuacion (la misma en todos)

    //guardara la puntuacion segun vaya mejorando en las comparaciones
    //usamos lo de negative infinity para que la primera vez siempre se cambie el valor inicial
    private float mejorPuntuacion = float.NegativeInfinity;

    //equipo es una lista con los indices de las tropas que la IA considera comprar
    //las monedas son las que le sobran, vamos a tratar de simular una posible composicion
    private float PuntuarEquipo(List<int> equipo, int monedas)
    {
        //almacenamos los diferentes tipos de tropas que tendría el equipo
        List<TipoTropa> tipos = new List<TipoTropa>();

        foreach (int indice in equipo)
        {
            //obtenemos el tipo de tropa segun su indice 
            TipoTropa tipo = tienda.productos[indice].prefabIA.datosTropa.tipoTropa;

            //si no tenemos ese tipo de tropa en la lista, lo añadimos
            if (!tipos.Contains(tipo))
            {
                tipos.Add(tipo);
            }
        }

        //por cada tropa que tengamos damo 3 puntos
        float puntos = equipo.Count * 3f;

        //sumamos 2 puntos por cada tipo diferente que tengamos
        puntos += tipos.Count * 2f;

        //añadimos medio punto por cada moneda que nos sobre
        puntos += monedas * 0.5f;

        //sumamos la puntuacion obtenida del terreno, mulltiplicandolo por 0.5 para no darle tanta importancia
        puntos += PuntuarTerreno(equipo) * 0.5f;

        return puntos; //devolvemos cuantos puntos finales tendremos

        //basicamente nos montamos un sistema, renta tener muchas tropas para obtener monedas
        //en la partida y tener mas movimiento, pero tambien renta tener varios tipos para atacar
        //a las tropas del jugador de las que puedas aprovechar su tipo
        //quedarse con monedas en un plus pero no es tan importante como lo demás 
    }

    private float PuntuarTerreno(List<int> equipo)
    {
        //guardamos referencia al sistema de afinidades que tenemos
        PesosTerreno pesos = control.GetComponent<MovimientoHex>().pesosTerreno;

        //guardamos los tipos de terrenos que pueden aparecer en el mapa en un array
        TipoTerreno[] terrenos = {
        TipoTerreno.Tierra,
        TipoTerreno.Agua,
        TipoTerreno.Fuego,
        TipoTerreno.Planta
        };

        float puntos = 0f;

        //por cada terreno queremos encontrar la tropa de nuestro equipo que mejor vaya
        foreach (TipoTerreno terreno in terrenos)
        {
            int mejorAfinidad = 0;  //inicializado en 0 porque no hemos evaluado

            foreach (int indice in equipo) //con este recorremos las tropas
            {
                //obtenemos los datos de cada tropa
                DatosTropa datos = tienda.productos[indice].prefabIA.datosTropa;

                //guardamos su afinidad respecto al terreno que estamos evaluando
                int afinidad = pesos.ObtenerAfinidad(datos, terreno);

                //compara ambos valores para ver con cual se queda y saber 
                //el maximo de afinidad del equipo con cada terreno
                mejorAfinidad = Mathf.Max(mejorAfinidad, afinidad);
            }

            //luego sumaremos la maxima afinidad del terreno actual antes de cambiar al siguiente
            puntos += mejorAfinidad;
        }

        return puntos; //devolvemos los puntos finales relacionados con los terrenos

        //estamos cogiendo y diciendo vale yo tengo este equipo, a ver si me renta teniendo en
        //cuenta los tipos de terrenos que hay, esto sera algo que nos sumara mas o menos puntos
        //dependiendo de nuestro equipo, porque podemos tener tropas que tengan afinidad 0,1,2
    }

    private void BuscarEquipo(List<int> equipo, int monedas, int inicio)
    {
        if (equipo.Count > 0)  //que al menos tenga una tropa
        {
            float puntos = PuntuarEquipo(equipo, monedas);  //calculamos su puntuacion

            if (puntos > mejorPuntuacion)  //si los puntos que sacamos ahora son mayores a los guardados
            {
                mejorPuntuacion = puntos;  //hacemos el cambio
                mejoresEquipos.Clear();  //al ser mejor eliminamos las combinaciones anteriores
                mejoresEquipos.Add(new List<int>(equipo)); //hacemos lista del mejor equipo del momento
            }

            else if (puntos == mejorPuntuacion) //es un equipo con la misma puntuacion que el mejor que hay ahora
            {
                mejoresEquipos.Add(new List<int>(equipo));  //lo añadimos a la lista tambien
            }
        }

        //recorremos todos los productos de la tienda a partir del índice inicio hasta que no queden productos que revisar
        //necesitamos usar inicio porque así no comprobamos equipos que se hayan comprobado en distinto orden
        //por ejemplo podemos mirar happiny y timburr, happiny y fennekin, y en vez de mirar timburr happiny iria a timburr fennekin
        for (int i = inicio; i < tienda.productos.Count; i++)
        {
            //guardamos la tropa que revisamos
            Tienda.Producto producto = tienda.productos[i];

            if (producto == null || producto.prefabIA == null ||
                producto.prefabIA.datosTropa == null ||
                producto.precio <= 0 || producto.precio > monedas)
            {
                continue;  //si se cumple algo que pueda evitar la compra continuamos con el siguiente
            }

            //añadimos la tropa a la lista de posible equipo que luego usaremos para comparar cual deberia elegir
            equipo.Add(i);

            //llamamos al metodo recursivo, con la nueva tropa añadida al equipo, las monedas que nos quedarian y la siguiente i
            BuscarEquipo(equipo, monedas - producto.precio, i);

            //eliminamos la ultima tropa cada vez que terminamos un posible equipo, de esta manera podemos ir probando 
            //distintas combinaciones, pues si el primer equipo acaba con happiny, happiny, la ultima se va y prueba con otro si es posible
            equipo.RemoveAt(equipo.Count - 1);
        }
    }

    public void ComprarTropas()
    {
        //vaciamos lista y reiniciamos puntuacion para empezar la busqueda de 0 y no conservar un resultado anterior
        mejoresEquipos.Clear();
        mejorPuntuacion = float.NegativeInfinity;

        //obtenemos las monedas disponibles de la ia (por eso pasamos false porque no consultamos al jugador)
        int monedas = control.gestorMonedas.ObtenerMonedas(false);

        //llamamos al metodo, con una lista vacia, las monedas de la IA y empezando con 0 (el primer producto de la tienda)
        BuscarEquipo(new List<int>(), monedas, 0);

        if (mejoresEquipos.Count == 0) //comprobamos que al menos hay un equipo valido
        {
            return;  //sino nos salimos
        }
        //elegimos un numero random para ver que euipo seleccionamos entre los posibles de la lista
        int elegido = Random.Range(0, mejoresEquipos.Count);

        //guardamos el equipo seleccionado en otra variable que se la del equipo definitivo
        List<int> mejorEquipo = mejoresEquipos[elegido];

        //recorremos el equipo que haya salido 
        foreach (int indice in mejorEquipo)
        {
            if (tienda.Comprar(indice, false))  //si la compra ha sido posible
            {
                //mostramos en la consola que compra se ha hecho y asi vemos que decisiones se dan
                Debug.Log("IA compra: " + tienda.productos[indice].prefabIA.datosTropa.nombreTropa);
            }
        }
    }

    //vamos a calcular la fuerza del equipo, nos proporcionara informacion que mas adelante usaremos para decidir que hacer
    private float FuerzaEquipo(List<UnidadHex> tropas)
    {
        float fuerza = 0f;  //inicialmente su fuerza es 0, ya la iremos calculando

        foreach (UnidadHex unidad in tropas)  //por cada unidad en mis tropas
        {
            if (unidad == null || unidad.datosTropa == null)  //si no hay unidad o no tiene datos
            {
                continue;  //pasamos a la siguiente
            }

            //obtenemos la salud de la unidad en la que estamos
            SaludPersonaje salud = unidad.GetComponent<SaludPersonaje>();

            if (salud == null || salud.vidaMaxima <= 0)  //si no tiene salud 
            {
                continue;  //pasamos a la siguiente tropa
            }

            //lo usamos para conocer la proporcion de vida que le queda, si tiene 70 de 100 entonces aportara
            //un 0.7 de fuerza. Lo de Clamp es para que siempre este entre 0 y 1
            float vida = Mathf.Clamp01((float)salud.vidaActual / salud.vidaMaxima);

            //esto nos sirve para que las tropas evolucionadas tengan mayor nivel estrategico
            //empezamos en 1f porque asi las tropas sin evolucionar aportan tambien fuerza aunque sea menor 
            float nivel = 1f + (unidad.datosTropa.nivel * 0.5f);

            //multiplicamos la proporción de vida por el multiplicador de evolución
            fuerza += vida * nivel;
        }

        //sera la fuerza total que se haya sumado del equipo equipo que le pasemos (porque mirara tambien el del jugador)
        return fuerza;  
    }

    private int TropasCerca()
    {
        int cantidad = 0;  //cuantas tropas de la IA tienen al menos un enemigo cerca

        //recorremos las tropas de la IA y asi miramos las situaciones individuales de cada una
        foreach (UnidadHex unidad in control.tropasEnemigas)
        {
            if (unidad == null)  //como siempre para evitar errores si no hay un unidad
                continue;  //pasamos a la siguiente

            //obtenemos el hexagono/casilla de la tropa que estamos mirando 
            HexTile casilla = control.grid.ObtenerCasilla(unidad.coordenadaX, unidad.coordenadaY);

            if (casilla == null)  
                continue;

            //por cada tropa de la ia, ahora vamos a recorrer cada tropa del jugador (asi vemos si estan o no cerca)
            foreach (UnidadHex jugador in control.tropasJugador)
            {
                if (jugador == null)
                    continue;

                //guardamos a cuantos hexagonos de distancia se encuentra una tropa del jugador de la de la ia
                int distancia = control.evaluador.DistanciaHex(casilla, jugador);

                //si encontramos una tropa del jugador a dos hexagonos o menos de distancia de la tropa de la ia que miramos
                if (distancia <= 2) 
                {
                    cantidad++;  //pues sumamos cantidad porque esta tropa de la ia tiene al menos un adversario cerca
                    break;  //salimos del foreach. No miramos cuantos enemigos tiene cerca la tropa de ia (eso sera mas adelante) sino cuantas de la ia estan amenzadas
                }
            }
        }

        return cantidad;  //devolvemos cuantas tropas del equipo IA tienen adversarios cerca
    }

    public float PuntuarEvolucion(UnidadHex unidad)
    {
        if (control == null || control.evaluador == null || control.grid == null ||
            unidad == null || unidad.esJugador || !control.PuedeEvolucionar(unidad))
        {
            return -1f;
        }

        SaludPersonaje salud = unidad.GetComponent<SaludPersonaje>();
        if (salud == null || salud.vidaActual <= 0 || salud.vidaMaxima <= 0)
            return -1f;

        int dañoPrevisto = control.evaluador.CalcularDañoPrevisto(unidad);
        int vidaTrasGolpe = salud.vidaActual - dañoPrevisto;

        if (vidaTrasGolpe <= 0)
            return -1f;

        HexTile casilla = control.grid.ObtenerCasilla(
            unidad.coordenadaX, unidad.coordenadaY);

        if (casilla == null)
            return -1f;

        PesosTerreno pesos = control.GetComponent<MovimientoHex>().pesosTerreno;
        DatosTropa datos = unidad.datosTropa;

        float ventajaTerreno = pesos.ObtenerAfinidad(datos, casilla.tipoTerreno) == 2
            ? 1f
            : 0f;

        float mejoraAtaque = datos.tipoTropa == TipoTropa.Happiny ? 0f : 2f;
        float proporcionVida = Mathf.Clamp01((float)vidaTrasGolpe / salud.vidaMaxima);

        return (1f + ventajaTerreno + mejoraAtaque) * proporcionVida;
    }

    public void ElegirEstado()
    {
        //calculamos la fuerza de ambos equipos
        float fuerzaIA = FuerzaEquipo(control.tropasEnemigas);
        float fuerzaJugador = FuerzaEquipo(control.tropasJugador);

        estado = Estado.Ataque;  //entrariamos en el estado de ataque

        //int cerca = TropasCerca();  //guardamos cuantas tropas de la Ia tiene un adversario cerca

        //if (cerca == 0)  //si no tiene ninguna tropa enemiga cerca
        //{
        //    estado = Estado.Economia;  //nos vamos a centrar en la economia para mejorar nuestras tropas
        //}

        ////ponemos el 0.85 que representa el 85% de la fuerza del jugador, entonces is la IA tiene una fuerza
        ////menos al 85% consideramos que existe una desventaja importante entre un equipo y otro
        //else if (fuerzaIA < fuerzaJugador * 0.85f)
        //{
        //    estado = Estado.Defensa;  //por ello decidimos estar en estado Defensa, no nos rentara atacar
        //}

        ////si la fuerza es mayor al 115% de la fuerza del jugador, tenemos una ventaja considerable
        //else if (fuerzaIA > fuerzaJugador * 1.15f)
        //{
        //    estado = Estado.Ataque;  //entrariamos en el estado de ataque
        //}

        ////las fuerzas que tiene son iguales o no entran en el umbral asi que no hace falta atacar o defender
        //else
        //{
        //    estado = Estado.Economia;  //entramos en economia para centrarnos en mejorar las tropas
        //}

        //Debug.Log("Estado IA: " + estado + " | Fuerza IA: " + fuerzaIA +
        //          " | Fuerza jugador: " + fuerzaJugador + " | Tropas cerca: " + cerca);
    }

    //necesitamos este metodo para conectar nuestra fsm global con el goap de cada tropa, usaremos prioridades dinamicas
    //cada tropa tiene una una prioridad fija, pero queremos que se adapte segun como vaya la partida teniendo en cuenta tambien sus preferencias
    //llamaremos a este metodo desde gagent, recibimos que quiere hacer la tropa y su prioridad original de hacer eso
    public int Prioridad(string objetivo, int prioridadBase, bool ataqueInmediato, bool priorizarMoneda)
    {
        //vamos a consultar el estado actual de la ia global
        switch (estado)
        {
            case Estado.Economia:  //si estamos en el estado de economia

                if (objetivo == "ConseguirMonedas") //si el GOAP comprueba este objetivo de la tropa
                    return prioridadBase + 6;  //le sumamos prioridad porque queremos darle importancia a esto

                break;  //salimos del switch porque ya se ha cumplido el caso

            case Estado.Ataque:  //si estamos en el estado de ataque

                if (objetivo == "Atacar" && ataqueInmediato) //comprobamos este objetivo
                    return prioridadBase + 6;  //le damos importancia a atacar, el goap sera quien se encargue de elaborar un plan de atque

                if (objetivo == "ConseguirMonedas" && priorizarMoneda) //si estando en ataque a otra tropa le renta mas conseguir moneda en vez de atacar
                    return prioridadBase + 4;  //le sumamos la prioridad para que pueda pasar de atacar

                break;  //salimos del switch

            case Estado.Defensa:  //como en este estado estamos en una situacion desfavorable

                if (objetivo == "Huir" || 
                    objetivo == "Curarse" ||
                    objetivo == "Curar" ||
                    objetivo == "Proteger")
                {
                    return prioridadBase + 6; //aumentamos la prioridad de varios objetivos, que son los que ayudan a preservar el equipo
                }

                break;
        }

        //si el objetivo no esta favorecido por el estado actual devolvemos la prioridad original. O sea si evaluamos huir
        //en estado de economia por ejemplo, pues dejamos la prioridad de huir como estaba porque no vamos a entrar en ningun caso ¡
        return prioridadBase;  
    }
}
