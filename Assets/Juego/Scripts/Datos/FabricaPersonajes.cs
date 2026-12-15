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

    // Gira al personaje para que su CUERPO (ya animado) mire hacia "direccion" (en el mundo).
    // Mide hacia dónde mira de verdad usando los hombros del esqueleto, así no importa
    // cómo se exportó el modelo ni cómo gira cada animación.
    public static void Orientar(GameObject go, Vector3 direccion)
    {
        direccion.y = 0f;
        if (go == null || direccion.sqrMagnitude < 1e-6f)
            return;
        Animator a = go.GetComponentInChildren<Animator>();
        if (a == null || !a.isHuman)
            return;
        a.Update(0f);
        Transform izq = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform der = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        if (izq == null || der == null)
        {
            izq = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            der = a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        }
        if (izq == null || der == null)
            return;
        Vector3 derecha = der.position - izq.position;
        derecha.y = 0f;
        Vector3 frente = Vector3.Cross(derecha, Vector3.up);   // hacia donde mira el pecho
        if (frente.sqrMagnitude < 1e-8f)
            return;
        go.transform.Rotate(0f, Vector3.SignedAngle(frente, direccion, Vector3.up), 0f, Space.World);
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