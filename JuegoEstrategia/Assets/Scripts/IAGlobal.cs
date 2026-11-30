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
}
