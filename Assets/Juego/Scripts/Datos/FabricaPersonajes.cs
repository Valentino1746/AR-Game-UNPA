using UnityEngine;

// Funciones comunes para crear, orientar y animar personajes.
public static class FabricaPersonajes
{
    // Crea el personaje con el alto indicado (en metros)
    public static GameObject Crear(DatosPersonaje datos, Transform padre, float altura)
    {
        GameObject go = Object.Instantiate(datos.prefab, padre, false);
        go.name = datos.nombre;
        CambiarAltura(go, datos, altura);
        return go;
    }

    public static void CambiarAltura(GameObject go, DatosPersonaje datos, float altura)
    {
        if (go != null)
            go.transform.localScale = Vector3.one * (altura / Mathf.Max(0.01f, datos.alturaModelo));
    }

    // Rotación para que la cara del personaje apunte hacia "direccion" (se ignora la altura)
    public static Quaternion MirarHacia(Vector3 direccion, float frenteModelo)
    {
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 1e-6f)
            direccion = Vector3.forward;
        return Quaternion.LookRotation(direccion.normalized, Vector3.up) * Quaternion.Euler(0f, -frenteModelo, 0f);
    }

    public static void Reproducir(GameObject personaje, string estado, float transicion = 0.15f)
    {
        if (personaje == null)
            return;
        Animator animador = personaje.GetComponentInChildren<Animator>();
        if (animador != null)
            animador.CrossFadeInFixedTime(estado, transicion);
    }
}
