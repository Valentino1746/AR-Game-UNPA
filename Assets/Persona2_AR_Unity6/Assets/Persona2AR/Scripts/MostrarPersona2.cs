using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Muestra el prefab de la persona encima de la tarjeta "Persona2".
// Ponlo en XR Origin, junto a MostrarSol y MostrarPersona. No cambia nada del Sol.
public class MostrarPersona2 : MonoBehaviour
{
    [Tooltip("El AR Tracked Image Manager de XR Origin. Si lo dejas vacío, se busca solo.")]
    [SerializeField] private ARTrackedImageManager administradorImagenes;

    [Tooltip("Arrastra aquí Assets/Persona2AR/Generado/Persona2_AR.prefab")]
    [SerializeField] private GameObject prefabPersona;

    [Tooltip("Debe ser igual al nombre de la imagen en MarcadoresUNPA")]
    [SerializeField] private string nombreMarcador = "Persona2";

    [Tooltip("Los pies ya están en la base del prefab, por eso es 0")]
    [SerializeField] private float alturaSobreTarjeta = 0f;

    [Tooltip("Si la persona sale de espaldas, cámbialo a 0")]
    [SerializeField] private float giroY = 180f;

    private GameObject personaCreada;

    private void Awake()
    {
        if (administradorImagenes == null)
            administradorImagenes = FindAnyObjectByType<ARTrackedImageManager>();
    }

    private void OnEnable()
    {
        if (administradorImagenes != null)
            administradorImagenes.trackablesChanged.AddListener(AlCambiarImagenes);
    }

    private void OnDisable()
    {
        if (administradorImagenes != null)
            administradorImagenes.trackablesChanged.RemoveListener(AlCambiarImagenes);
    }

    private void AlCambiarImagenes(ARTrackablesChangedEventArgs<ARTrackedImage> cambios)
    {
        foreach (ARTrackedImage imagen in cambios.added)
        {
            RevisarImagen(imagen);
        }

        foreach (ARTrackedImage imagen in cambios.updated)
        {
            RevisarImagen(imagen);
        }
    }

    private void RevisarImagen(ARTrackedImage imagen)
    {
        // Solo nos interesa la tarjeta de la persona
        if (imagen.referenceImage.name != nombreMarcador)
            return;

        // La primera vez, crear la persona como hija de la tarjeta para que la siga
        if (personaCreada == null)
        {
            personaCreada = Instantiate(prefabPersona, imagen.transform);
            personaCreada.transform.localPosition = new Vector3(0f, alturaSobreTarjeta, 0f);
            personaCreada.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
        }

        // Se ve solo cuando el teléfono está viendo bien la tarjeta
        bool seVeLaTarjeta = imagen.trackingState == TrackingState.Tracking;
        personaCreada.SetActive(seVeLaTarjeta);
    }
}
