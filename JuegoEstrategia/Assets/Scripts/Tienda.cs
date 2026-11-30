using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class Tienda : MonoBehaviour
{
    [System.Serializable]  //lo meto para ver los datos del producto y cambiarlos en el inspector
    public class Producto //creamos la clase porque cada tropa que vendamos necesitara esto
    {
        public UnidadHex prefabJugador;  //el prefab del jugador si compra el jugador
        public UnidadHex prefabIA;  //el prefab de la IA si compra la IA
        public int precio;  //cuantas monedas cuesta cada tropa
    }

    //es la lista de lo que tengamos en la tienda, como un catalogo 
    public List<Producto> productos = new List<Producto>();

    private class Compra  //cada que alguno compre guardamos estos datos
    {
        public UnidadHex prefab;  //referencia al prefab
        public HexTile casilla;  //referencia al hexagono donde aparezca al iniciar
    }

    private List<Compra> comprasJugador = new List<Compra>();  //los productos que seleccione el jugador
    private List<Compra> comprasIA = new List<Compra>();  //los que seleccione la IA

    private List<HexTile> reservadas = new List<HexTile>(); //las casillas reservadas para las tropas compradas

    public ControlUnidades control; //para acceder al mapa, a gestormonedas y las tropas de los equipos
    public GameObject panelTienda;  //para poder ocultar la ventana de la tienda cuando inicie la partida
    public TextMeshProUGUI textoCompra;  //para enseñar el texto de monedas, tropas...
    public IAGlobal ia;

    //pasamos de parametros el prefab para conocer sus caracteristicas y luego si es o no jugador
    private HexTile BuscarCasilla(UnidadHex prefab, bool esJugador)
    {
        HexGrid grid = control.grid;  //referencia del mapa 
        MovimientoHex movimiento = control.GetComponent<MovimientoHex>();  //comprobar el terreno y compatibilidad
        Camera camara = Camera.main;  //guardamos la camara para saber que parte del mapa se ve

        //para evitar buscar casillas antes de su creacion o si no hay camara
        if (!grid.mapaCreado || camara == null) 
            return null;

        List<HexTile> disponibles = new List<HexTile>(); //lista de casillas disponibles

        //recorremos todo el tablero con los dos fors
        for (int x = 0; x < grid.ancho; x++)
        {
            for (int y = 0; y < grid.alto; y++)
            {
                HexTile casilla = grid.ObtenerCasilla(x, y);  //referencia al hexagono en el que estamos

                //si la casilla no existe, no se puede transitar, hay una moneda, esta resrvada
                //para otra tropa, o ya hay alguna tropa ocupandola
                if (casilla == null || !casilla.esTransitable ||
                    casilla.monedaEnCasilla != null ||
                    reservadas.Contains(casilla) ||
                    movimiento.EstaOcupada(casilla, null))
                {
                    continue;  //dejamos las comprobaciones del metodo y pasamos de casilla con el for
                }

                //contiene la posicion de la casilla dentro del mapa de Unity
                //WorldToViewportPoint transforma esa posición en las coordenadas muestra la cámara.
                Vector3 posicion = camara.WorldToViewportPoint(casilla.transform.position);

                //descartamos las casillas cerca de los extremos 10% izq 90% der)
                if (posicion.x < 0.1f || posicion.x > 0.9f)
                    continue;  //pasamos de casilla con los fors

                if (esJugador) //ha de aparecer entre el 10% y 25% del map inferior
                {
                    if (posicion.y < 0.1f || posicion.y > 0.25f)
                        continue; //si no es una casilla dentro de ese porcentaje continuamos
                }
                else  //si es la IA
                {
                    if (posicion.y < 0.75f || posicion.y > 0.9f)
                        continue;  //si no aparece entre una casilla dentro del 75% y 90%
                }

                //si es una casilla en la que la tropa no puede moverse, que no aparezca 
                if (movimiento.pesosTerreno.ObtenerCoste(
                    prefab.datosTropa, casilla.tipoTerreno) <= 0)
                {
                    continue;
                }

                //si llegamos hasta aqui, la casilla ha superado todo asi que la añadimos a la lista
                disponibles.Add(casilla);
            }
        }

        //si la lista esta vacia entonces no podemos hacer nada 
        if (disponibles.Count == 0)
            return null;

        //seleccionamos un numero aleatorio para ver cual casilla toca
        int indice = Random.Range(0, disponibles.Count);

        return disponibles[indice];  //devolvemos la referencia de la casilla en ese indice
    }

    //bool porque devolvera si ha sido posible la compra, indice dependiendo de la tropa y quien la compra
    public bool Comprar(int indice, bool esJugador)
    {
        //si la partida ha empezado, el indice no coincide con alguna tropa
        if (GameManager.instance.partidaIniciada ||
            indice < 0 || indice >= productos.Count)
        {
            return false;  //no se hace la compra
        }

        //guardamos la referencia del producto seleccionado
        Producto producto = productos[indice];

        //comprobamos quien lo compra
        UnidadHex prefab = esJugador
            ? producto.prefabJugador  //si es true ponemos el prefab del jugador
            : producto.prefabIA;  //si es false lo compra la IA ponemos el suyo

        //si no existe el prefab o no tiene asignado datosTropa
        if (prefab == null || prefab.datosTropa == null)
        {
            return false;  //no hacemos la compra
        }

        //llamamos al metodo para encontrar una casilla valida acorde con el prefab seleccionado
        HexTile casilla = BuscarCasilla(prefab, esJugador);

        //si casilla es null porque no ha encontrado
        if (casilla == null)
        {
            Debug.LogWarning("No hay espacio para esta tropa.");
            return false;
        }

        //si gastarmonedas da false es porque no tiene dinero suficiente 
        if (control.gestorMonedas.GastarMonedas(esJugador, producto.precio) ==false)
        {
            Debug.Log("No hay monedas suficientes.");
            return false;
        }

        
        Compra compra = new Compra();  //creamos un objeto de la clase compra
        compra.prefab = prefab; //en el guardamos el prefab
        compra.casilla = casilla;  //y la casilla donde aparecera

        if (esJugador)
            comprasJugador.Add(compra);  //añadimos a la lista de la compra
        else
            comprasIA.Add(compra);  //si compra la IA usamos su lista

        //añadimos esta casilla usada a reservadas para que ya no pueda haber mas tropas en esa
        reservadas.Add(casilla);  

        return true;  //devolvemos true porque la compra se ha realizado
    }

    //creamos tropas en base a la lista conseguida de las tropas que compra si el jugador o IA
    private void CrearTropas(List<Compra> compras, bool esJugador)
    {
        //recorremos cada compra en la lista compras
        foreach (Compra compra in compras)
        {
            UnidadHex unidad = Instantiate(  //crear copia de un objeto existente (en este caso prefab)
                compra.prefab,  //el prefab que queremos poner en el mapa
                compra.casilla.transform.position,  //donde estara 
                Quaternion.identity  //rotacion neutra, sin cambios (0,0,0)
            );

            //registramos las coordenadas del tablero para que pueda usarlas el A*
            unidad.coordenadaX = compra.casilla.coordenadaX;
            unidad.coordenadaY = compra.casilla.coordenadaY;

            //añadimos a la lista de las tropas las que acabamos de crear, en su respectivo equipo
            if (esJugador)
                control.tropasJugador.Add(unidad);  
            else
                control.tropasEnemigas.Add(unidad);
        }
    }

    private void ActualizarTexto()
    {
        //consultamos el saldo de monedas dle jugador por eso es true
        textoCompra.text = "Monedas: " + control.gestorMonedas.ObtenerMonedas(true) +
                            "\n\nTropas compradas:\n";
                            //tambien ponemos esto fuera del foreach para que salga 1 vez

        //recorremos las compras que hemos hecho
        foreach (Compra compra in comprasJugador)
        {
            //las añadimos al texto debajo de tropas compradas y con un salto de linea por cada tropa
            textoCompra.text += compra.prefab.datosTropa.nombreTropa + "\n";
        }
    }

    private void Start() 
    {
        //queremos que se actualice el texto para que aparezca el saldo de monedas desde el inicio
        ActualizarTexto();
    }

    //metodo que necesitamos para los botones del canvas, necesita el indice del producto
    public void ComprarJugador(int indice)
    {
        //si el metodo comprar deveulve true es que se cumplen los requisitos de compra
        if (Comprar(indice, true) ==true)
        {
            ActualizarTexto();  //hemos comprado una tropa, se ha de añadir al texto
        }
    }

    public void ComenzarPartida()
    {
        //comprobamos que no se ejecute dos veces para evitar copias de las tropas
        if (GameManager.instance.partidaIniciada)
            return;

        //comprabmos que el jugador tiene tropas compradas
        if (comprasJugador.Count == 0)
        {
            Debug.Log("Debes comprar al menos una tropa.");
            return;
        }

        //para que la IA tenga tropas compradas (provisional hasta la IA global)
        if (comprasIA.Count == 0)
        {
            if (ia == null) //si no esta aignado el campo de ia 
            {
                Debug.LogError("Falta asignar la IA global.");
                return;
            }

            //mandamos que haga la compra comprobando todo lo que se tiene metido en IAGlobal
            ia.ComprarTropas();
        }

        //comprobamos que la IA haya hecho compras
        if (comprasIA.Count == 0)
        {
            Debug.LogWarning("La IA no ha podido comprar tropas.");
            return;
        }

        //creamos ambos equipos con lo que hayan comprado
        CrearTropas(comprasJugador, true);
        CrearTropas(comprasIA, false);

        panelTienda.SetActive(false);  //cerramos la tienda

        GameManager.instance.IniciarPartida();  //comenzamos la partida 
    }
}
