using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class MenuPrincipal : MonoBehaviour
{
    public void IniciarJuego()
    {
        StartCoroutine(loadMainGame());
    }

    IEnumerator loadMainGame() {
        yield return new WaitForSeconds(2.5f);
        SceneManager.LoadScene("MainGame");
    }

    public void SalirJuego()
    {
        Application.Quit();
        Debug.Log("Saliendo del juego");
    }
}