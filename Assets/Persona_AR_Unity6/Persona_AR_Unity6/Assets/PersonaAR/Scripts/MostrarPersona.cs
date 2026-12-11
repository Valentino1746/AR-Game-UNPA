using UnityEngine;                   // GameObject, Transform, Vector3 y MonoBehaviour.
using UnityEngine.XR.ARFoundation;   // ARTrackedImageManager y ARTrackedImage.
using UnityEngine.XR.ARSubsystems;   // TrackingState.

// Mismo estilo que MostrarSol, pero para la tarjeta "Persona".
// La persona siempre queda de pie (con la cabeza hacia el cielo real)
// y mirando hacia la cámara, sin importar si la tarjeta está
// acostada en la mesa, parada o en la pantalla de una computadora.
[RequireComponent(typeof(ARTrackedImageManager))]
public class MostrarPersona : MonoBehaviour
{
    // Plantilla de la persona. Arrastra aquí Persona_AR.prefab.
    [SerializeField] private GameObject prefabPersona;

    // Debe ser igual al nombre de la imagen en MarcadoresUNPA.
    [SerializeField] private string nombreMarcador = "Persona";

    // Altura de la persona en AR (Persona_AR mide 8 cm).
    [SerializeField] private float alturaPersona = 0.08f;

    // Si sale de espaldas, cámbialo a 180.
    [SerializeField] private float giroY = 0f;

    // Componente que mantiene la lista de imágenes rastreadas.
    private ARTrackedImageManager gestor;

    // Copia del prefab que se crea durante la ejecución.
    private GameObject persona;

    private void Awake()
    {
        gestor = GetComponent<ARTrackedImageManager>();
    }

    private void LateUpdate()
    {
        if (prefabPersona == null)
            return;

        foreach (ARTrackedImage imagen in gestor.trackables)
        {
            if (imagen.referenceImage.name != nombreMarcador ||
                imagen.trackingState != TrackingState.Tracking)
                continue;

            if (persona == null)
            {
                persona = Instantiate(prefabPersona, imagen.transform, false);
            }
            else if (persona.transform.parent != imagen.transform)
            {
                persona.transform.SetParent(imagen.transform, false);
            }

            Transform tarjeta = imagen.transform;

            // "Arriba" del mundo real (contrario a la gravedad).
            Vector3 arriba = Vector3.up;

            // ¿Qué tan parada está la tarjeta?
            // 0 = acostada en la mesa, 1 = parada como un cuadro en la pared.
            float tarjetaParada = 1f - Mathf.Abs(Vector3.Dot(tarjeta.up, arriba));

            // Acostada: los pies van en el centro de la tarjeta.
            // Parada: se baja media persona para que quede centrada en la tarjeta.
            Vector3 posicion = tarjeta.position - arriba * (alturaPersona * 0.5f * tarjetaParada);

            // Si la tarjeta está parada, se adelanta un poquito para no atravesarla.
            posicion += tarjeta.up * (0.01f * tarjetaParada);

            persona.transform.position = posicion;

            // Mirar hacia la cámara, pero solo girando de lado (sin inclinarse).
            Vector3 haciaCamara = tarjeta.up; // por si no hay cámara
            if (Camera.main != null)
                haciaCamara = Camera.main.transform.position - posicion;
            haciaCamara = Vector3.ProjectOnPlane(haciaCamara, arriba);

            if (haciaCamara.sqrMagnitude > 0.0001f)
            {
                persona.transform.rotation =
                    Quaternion.LookRotation(haciaCamara, arriba) * Quaternion.Euler(0f, giroY, 0f);
            }

            persona.SetActive(true);
            return;
        }

        // No se ve la tarjeta en este fotograma: ocultar sin destruir.
        if (persona != null)
            persona.SetActive(false);
    }
}