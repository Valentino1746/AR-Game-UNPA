using UnityEngine;                   // GameObject, Transform, Vector3 y MonoBehaviour.
using UnityEngine.XR.ARFoundation;   // ARTrackedImageManager y ARTrackedImage.
using UnityEngine.XR.ARSubsystems;   // TrackingState.

// Si este objeto no tiene el gestor de imágenes, Unity lo agrega
// al colocar el script. En tu escena, el objeto es XR Origin.
[RequireComponent(typeof(ARTrackedImageManager))]
public class MostrarSol : MonoBehaviour
{
    // Plantilla del sol. Se arrastra desde Project al Inspector.
    [SerializeField] private GameObject prefabSun;

    // Componente que mantiene la lista de imágenes rastreadas.
    private ARTrackedImageManager gestor;

    // Copia del prefab que se crea durante la ejecución.
    private GameObject sun;

    private void Awake()
    {
        // Busca el gestor en el mismo objeto que tiene este script.
        gestor = GetComponent<ARTrackedImageManager>();
    }

    private void LateUpdate()
    {
        // Si no asignaste el prefab en el Inspector, no hay nada que crear.
        if (prefabSun == null)
            return;

        // Revisa las imágenes que AR Foundation está gestionando.
        foreach (ARTrackedImage imagen in gestor.trackables)
        {
            // Ignora la imagen si no se llama "Sol" o si su seguimiento
            // no está en estado Tracking.
            if (imagen.referenceImage.name != "Sun" ||
                imagen.trackingState != TrackingState.Tracking)
                continue;

            if (sun == null)
            {
                // Crea el cubo como hijo de la imagen rastreada.
                // false indica que no debe conservar una pose mundial.
                sun = Instantiate(prefabSun, imagen.transform, false);
            }
            else if (sun.transform.parent != imagen.transform)
            {
                // Si ya existe, reutilízalo y vincúlalo a la imagen actual.
                sun.transform.SetParent(imagen.transform, false);
            }

            // Posición relativa a la tarjeta, no al mundo ni a la cámara.
            // Si el cubo mide 4 cm y su pivote está en el centro,
            // elevarlo 2 cm deja su base sobre la tarjeta.
            sun.transform.localPosition = new Vector3(0f, 0.02f, 0f);

            // Sin rotación adicional respecto a la tarjeta.
            sun.transform.localRotation = Quaternion.identity;

            sun.SetActive(true);

            // Ya encontramos una imagen "Sol" válida.
            // Salimos para no ejecutar el bloque que oculta el cubo.
            return;
        }

        // No encontramos un "Sol" con seguimiento activo en este fotograma.
        // Si el cubo todavía existe, lo ocultamos sin destruirlo.
        if (sun != null)
            sun.SetActive(false);
    }
}