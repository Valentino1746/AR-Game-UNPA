using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Modo tarjetas (con marcadores): cada personaje aparece parado sobre su tarjeta impresa.
// La tarjeta se reconoce por su nombre en la biblioteca de marcadores (Juego/Datos/Marcadores),
// que debe ser igual al "nombreMarcador" de su ficha (Persona, Persona2, Heroe...).
public class SeguidorTarjetas : MonoBehaviour
{
    public ARTrackedImageManager imagenes;
    public Camera camara;

    [Tooltip("Lo llena ControladorJuego")]
    public CatalogoPersonajes catalogo;

    public bool Activo { get; private set; }

    // Personajes que se ven ahora mismo, en el orden en que aparecieron
    public List<DatosPersonaje> Visibles { get; } = new List<DatosPersonaje>();

    public System.Action<DatosPersonaje> AlAparecer;

    private readonly Dictionary<TrackableId, GameObject> creados = new Dictionary<TrackableId, GameObject>();
    private readonly Dictionary<TrackableId, DatosPersonaje> datosDe = new Dictionary<TrackableId, DatosPersonaje>();

    private void Awake()
    {
        if (camara == null)
            camara = Camera.main;
    }

    public void Activar()
    {
        if (imagenes == null)
        {
            Debug.LogWarning("UNPA Arena: falta el ARTrackedImageManager en el XR Origin.");
            return;
        }
        if (imagenes.referenceLibrary == null)
        {
            Debug.LogWarning("UNPA Arena: el ARTrackedImageManager no tiene biblioteca de marcadores. " +
                "Pon las imágenes en Juego/Marcadores y corre Tools > UNPA Arena > 3.");
            return;
        }
        Activo = true;
        imagenes.trackablesChanged.AddListener(AlCambiar);
        imagenes.enabled = true;
    }

    public void Desactivar()
    {
        Activo = false;
        if (imagenes != null)
        {
            imagenes.trackablesChanged.RemoveListener(AlCambiar);
            imagenes.enabled = false;
        }
        foreach (GameObject go in creados.Values)
        {
            if (go != null)
                Destroy(go);
        }
        creados.Clear();
        datosDe.Clear();
        Visibles.Clear();
    }

    public GameObject PersonajeDe(DatosPersonaje datos)
    {
        foreach (KeyValuePair<TrackableId, DatosPersonaje> par in datosDe)
        {
            if (par.Value == datos && creados.TryGetValue(par.Key, out GameObject go) && go != null && go.activeInHierarchy)
                return go;
        }
        return null;
    }

    private DatosPersonaje Buscar(string marcador)
    {
        if (catalogo == null)
            return null;
        return catalogo.personajes.Find(d => d != null && d.nombreMarcador == marcador);
    }

    private void AlCambiar(ARTrackablesChangedEventArgs<ARTrackedImage> cambios)
    {
        foreach (ARTrackedImage img in cambios.added)
            Revisar(img);
        foreach (ARTrackedImage img in cambios.updated)
            Revisar(img);
    }

    private void Revisar(ARTrackedImage img)
    {
        if (!creados.TryGetValue(img.trackableId, out GameObject go))
        {
            DatosPersonaje datos = Buscar(img.referenceImage.name);
            if (datos == null || datos.prefab == null)
            {
                creados[img.trackableId] = null;   // tarjeta desconocida: no volver a buscar
                return;
            }
            float altura = catalogo != null ? catalogo.alturaEnTarjeta : 0.12f;
            go = FabricaPersonajes.Crear(datos, img.transform, altura);
            // De pie sobre la tarjeta y mirando hacia el borde de abajo (donde suele estar quien la ve)
            float frente = catalogo != null ? catalogo.frenteModelo : 180f;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(0f, 180f - frente, 0f);
            FabricaPersonajes.Orientar(go, img.transform.TransformDirection(Vector3.back));
            creados[img.trackableId] = go;
            datosDe[img.trackableId] = datos;
        }
        if (go == null)
            return;

        // Solo se muestra mientras la cámara ve la tarjeta
        bool seVe = img.trackingState == TrackingState.Tracking;
        if (go.activeSelf != seVe)
            go.SetActive(seVe);

        DatosPersonaje d = datosDe[img.trackableId];
        if (seVe && !Visibles.Contains(d))
        {
            Visibles.Add(d);
            AlAparecer?.Invoke(d);
        }
        else if (!seVe && Visibles.Contains(d))
        {
            Visibles.Remove(d);
            AlAparecer?.Invoke(null);
        }
    }
}
