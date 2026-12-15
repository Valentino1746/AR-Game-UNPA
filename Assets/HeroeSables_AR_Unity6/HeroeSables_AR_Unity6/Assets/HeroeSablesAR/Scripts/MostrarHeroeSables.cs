using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Muestra el prefab del héroe encima de la tarjeta "HeroeSables".
// Ponlo en XR Origin, junto a MostrarSol y MostrarPersona. No cambia nada de los demás.
// Al tocar la pantalla el héroe ataca. También puede hacer acciones solo cada cierto tiempo.
public class MostrarHeroeSables : MonoBehaviour
{
    [Tooltip("El AR Tracked Image Manager de XR Origin. Si lo dejas vacío, se busca solo.")]
    [SerializeField] private ARTrackedImageManager administradorImagenes;

    [Tooltip("Arrastra aquí Assets/HeroeSablesAR/Generado/HeroeSables_AR.prefab")]
    [SerializeField] private GameObject prefabHeroe;

    [Tooltip("Debe ser igual al nombre de la imagen en MarcadoresUNPA")]
    [SerializeField] private string nombreMarcador = "HeroeSables";

    [Tooltip("Los pies ya están en la base del prefab, por eso es 0")]
    [SerializeField] private float alturaSobreTarjeta = 0f;

    [Tooltip("Si el héroe sale de espaldas, cámbialo a 0")]
    [SerializeField] private float giroY = 180f;

    [Tooltip("Al tocar la pantalla, el héroe ataca con el sable")]
    [SerializeField] private bool atacarAlTocar = true;

    [Tooltip("Cada cuántos segundos ataca o salta solo. 0 = nunca")]
    [SerializeField] private float accionAutomaticaCada = 8f;

    private GameObject heroeCreado;
    private Animator animador;
    private bool muerto;
    private float tiempoSinAccion;
    private int siguienteAccion;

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
        // Solo nos interesa la tarjeta del héroe
        if (imagen.referenceImage.name != nombreMarcador)
            return;

        // La primera vez, crear el héroe como hijo de la tarjeta para que la siga
        if (heroeCreado == null)
        {
            heroeCreado = Instantiate(prefabHeroe, imagen.transform);
            heroeCreado.transform.localPosition = new Vector3(0f, alturaSobreTarjeta, 0f);
            heroeCreado.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
            animador = heroeCreado.GetComponentInChildren<Animator>();
        }

        // Se ve solo cuando el teléfono está viendo bien la tarjeta
        bool seVeLaTarjeta = imagen.trackingState == TrackingState.Tracking;
        if (heroeCreado.activeSelf != seVeLaTarjeta)
        {
            heroeCreado.SetActive(seVeLaTarjeta);
            muerto = false;   // al volver a aparecer, empieza en Idle
        }
    }

    private void Update()
    {
        if (heroeCreado == null || !heroeCreado.activeInHierarchy || animador == null)
            return;

        if (atacarAlTocar && SeTocoLaPantalla())
        {
            Atacar();
            tiempoSinAccion = 0f;
        }

        if (accionAutomaticaCada > 0f && !muerto)
        {
            tiempoSinAccion += Time.deltaTime;
            if (tiempoSinAccion >= accionAutomaticaCada)
            {
                tiempoSinAccion = 0f;
                if (siguienteAccion % 2 == 0) Atacar(); else Saltar();
                siguienteAccion++;
            }
        }
    }

    // ------------------------------------------------------------ acciones
    // Son públicas para que puedas conectarlas a botones de la interfaz (OnClick).

    public void Atacar()
    {
        if (animador != null && !muerto) animador.SetTrigger("Attack");
    }

    public void Saltar()
    {
        if (animador != null && !muerto) animador.SetTrigger("Jump");
    }

    public void Morir()
    {
        if (animador == null || muerto) return;
        muerto = true;
        animador.SetTrigger("Die");
    }

    public void Revivir()
    {
        if (animador == null) return;
        muerto = false;
        animador.Rebind();   // regresa al estado inicial (Idle)
    }

    // ------------------------------------------------------------ entrada
    private static bool SeTocoLaPantalla()
    {
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            return true;
        return Input.GetMouseButtonDown(0);
#endif
    }
}
