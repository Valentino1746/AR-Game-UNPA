// Cámara simple que sigue al personaje desde atrás.
using UnityEngine;

public class HeroeSablesCamaraSeguir : MonoBehaviour
{
    public Transform objetivo;
    public Vector3 distancia = new Vector3(0f, 2.2f, -4f);   // arriba y atrás
    public float suavizado = 6f;

    void LateUpdate()
    {
        if (objetivo == null) return;
        Vector3 destino = objetivo.position + distancia;
        transform.position = Vector3.Lerp(transform.position, destino, suavizado * Time.deltaTime);
        transform.LookAt(objetivo.position + Vector3.up * 1.2f);
    }
}
