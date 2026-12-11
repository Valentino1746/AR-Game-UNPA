using TMPro;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;
using System;

public class ZoomObject : MonoBehaviour
{

    public Transform objeto;
    public float incremento = 0.2f;
    public float zoomIn = 0.3f;
    public float zoomOut = 7.0f;
    public float tamanioReal = 1.0f;
    //public float tamanioMax = 2.0f;
    public GameObject panel;
    public TMP_Text toastMake;

    private Vector3 escalaReal;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        escalaReal = objeto.localScale;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void ZoomIn() {
        tamanioReal -= incremento;

        Debug.Log("Zoom In");
        //panel.SetActive(true);
        //toastMake.text = "Zoom In";
        AplicarCambios();
    }

    public void ZoomOut()
    {
        tamanioReal += incremento;
        Debug.Log("Zoom Out");
        //panel.SetActive(true);
        //toastMake.text = "Zoom Out";
        AplicarCambios();
    }


    public void RestablcerObjeto()
    {
        tamanioReal = 1f;
    }

    public void AplicarCambios()
    {
        tamanioReal = Math.Clamp(tamanioReal, zoomIn, zoomOut);
        objeto.localScale = escalaReal * tamanioReal;
    }
}
