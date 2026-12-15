using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Modo piso (sin marcadores): detecta el piso o una mesa y coloca ahí al personaje.
//   Tocar el piso: coloca al personaje (o lo mueve a ese lugar).
//   Arrastrar con un dedo: lo mueve.   Dos dedos: pellizcar = tamaño, girar = rotar.
// En el editor sin AR usa un piso imaginario 1.2 m debajo de la cámara para poder probar.
public class ColocadorPiso : MonoBehaviour
{
    public ARRaycastManager raycaster;
    public ARPlaneManager planos;
    public Camera camara;
    public Material materialIndicador;
    public Material materialSombra;

    [Tooltip("Lo llena ControladorJuego")]
    public CatalogoPersonajes catalogo;

    [Tooltip("Lo activa ControladorJuego cuando no hay AR (solo en el editor)")]
    public bool simular;

    [Tooltip("Si se asigna, al tocar el piso se crea esto en lugar de un personaje (lo usa el duelo)")]
    public System.Func<Transform, GameObject> crearContenido;
    public System.Action<GameObject> alColocar;

    [Tooltip("Sombra redonda debajo del centro (se apaga en el duelo, que pone una por luchador)")]
    public bool sombraCentral = true;

    [Tooltip("Durante la pelea: no se mueve con toques ni arrastrando, solo tamaño y giro")]
    public bool soloTamanoYGiro;

    public Material MaterialSombra => materialSombra;
    public Material MaterialIndicador => materialIndicador;

    public bool Activo { get; private set; }
    public bool VePiso { get; private set; }
    public GameObject Personaje { get; private set; }
    public DatosPersonaje Datos { get; private set; }

    private static readonly int IdVisibilidad = Shader.PropertyToID("_VisibilidadPlanos");
    private readonly List<ARRaycastHit> golpes = new List<ARRaycastHit>();
    private readonly Gestos gestos = new Gestos();

    private Transform escenario;   // punto del piso donde está parado el personaje
    private Transform sombra;
    private Transform indicador;
    private float altura;
    private float orientarEn = -1f;   // momento para volver a orientar al personaje ya animado

    private void Awake()
    {
        if (camara == null)
            camara = Camera.main;
        escenario = new GameObject("Escenario (piso)").transform;
        sombra = CrearMarca("Sombra", materialSombra, escenario);
        indicador = CrearMarca("Indicador", materialIndicador, null);
        indicador.localScale = Vector3.one * 0.25f;
        escenario.gameObject.SetActive(false);
        indicador.gameObject.SetActive(false);
        Shader.SetGlobalFloat(IdVisibilidad, 1f);
    }

    private void OnEnable() => gestos.Activar();
    private void OnDisable() => gestos.Desactivar();

    // Una marca plana en el piso (un cuadrado acostado con el dibujo del shader)
    private static Transform CrearMarca(string nombre, Material mat, Transform padre)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = nombre;
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.SetParent(padre, false);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localPosition = new Vector3(0f, 0.002f, 0f);
        return go.transform;
    }

    // ---------------------------------------------------------------- lo que usa el controlador
    public void Activar(DatosPersonaje datos)
    {
        Activo = true;
        Datos = datos;
        altura = catalogo != null ? catalogo.alturaEnPiso : 0.5f;
        if (planos != null)
            planos.enabled = true;
        MostrarPlanos(true);
    }

    // Cambia de personaje sin moverlo de lugar
    public void CambiarPersonaje(DatosPersonaje datos)
    {
        Datos = datos;
        if (Personaje == null)
            return;
        Quaternion giro = Personaje.transform.localRotation;
        Destroy(Personaje);
        Personaje = FabricaPersonajes.Crear(datos, escenario, altura);
        Personaje.transform.localRotation = giro;
    }

    public void Desactivar()
    {
        Activo = false;
        if (Personaje != null)
            Destroy(Personaje);
        Personaje = null;
        escenario.gameObject.SetActive(false);
        indicador.gameObject.SetActive(false);
        if (planos != null)
        {
            foreach (ARPlane p in planos.trackables)
                p.gameObject.SetActive(false);
            planos.enabled = false;
        }
    }

    private void MostrarPlanos(bool ver)
    {
        Shader.SetGlobalFloat(IdVisibilidad, ver ? 1f : 0f);
        if (ver && planos != null)
        {
            foreach (ARPlane p in planos.trackables)
                p.gameObject.SetActive(true);
        }
    }

    // ---------------------------------------------------------------- cada cuadro
    private void Update()
    {
        if (!Activo || camara == null)
            return;

        gestos.Actualizar();

        // Indicador en el centro de la pantalla mientras no hay personaje
        Vector2 centro = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        VePiso = BuscarPiso(centro, out Vector3 enCentro);
        indicador.gameObject.SetActive(VePiso && Personaje == null);
        if (VePiso && Personaje == null)
        {
            indicador.position = enCentro + Vector3.up * 0.002f;
            indicador.rotation = FabricaPersonajes.MirarHacia(camara.transform.position - enCentro, 0f) * Quaternion.Euler(90f, 0f, 0f);
        }

        if (gestos.HuboToque && !(soloTamanoYGiro && Personaje != null) && BuscarPiso(gestos.PosicionToque, out Vector3 tocado))
            Colocar(tocado);

        if (Personaje == null)
            return;

        if (orientarEn > 0f && Time.time >= orientarEn)
        {
            orientarEn = -1f;
            FabricaPersonajes.Orientar(Personaje, camara.transform.position - escenario.position);
        }

        // Mientras lo arrastras se vuelven a ver los planos, para saber dónde se puede poner
        Shader.SetGlobalFloat(IdVisibilidad, gestos.Arrastrando ? 0.6f : 0f);
        if (gestos.Arrastrando && !soloTamanoYGiro && BuscarPiso(gestos.PosicionArrastre, out Vector3 arrastre))
            escenario.position = arrastre;

        if (!Mathf.Approximately(gestos.FactorTamano, 1f))
        {
            float min = catalogo != null ? catalogo.alturaMinima : 0.1f;
            float max = catalogo != null ? catalogo.alturaMaxima : 2f;
            altura = Mathf.Clamp(altura * gestos.FactorTamano, min, max);
            AjustarTamano();
        }

        if (Mathf.Abs(gestos.Giro) > 0.001f)
            Personaje.transform.Rotate(0f, gestos.Giro, 0f, Space.World);
    }

    private void Colocar(Vector3 punto)
    {
        escenario.position = punto;
        escenario.gameObject.SetActive(true);
        if (Personaje == null && Datos != null)
        {
            Personaje = crearContenido != null ? crearContenido(escenario) : FabricaPersonajes.Crear(Datos, escenario, altura);
            // De frente al teléfono
            float frente = catalogo != null ? catalogo.frenteModelo : 180f;
            Personaje.transform.rotation = FabricaPersonajes.MirarHacia(camara.transform.position - punto, frente);
            if (crearContenido == null)
            {
                FabricaPersonajes.Orientar(Personaje, camara.transform.position - punto);
                orientarEn = Time.time + 0.2f;
            }
            AjustarTamano();
            alColocar?.Invoke(Personaje);
        }
        MostrarPlanos(false);
    }

    private void AjustarTamano()
    {
        if (Personaje != null && Datos != null)
            FabricaPersonajes.CambiarAltura(Personaje, Datos, altura);
        sombra.localScale = Vector3.one * (altura * 0.55f);
        sombra.gameObject.SetActive(sombraCentral);
    }

    // Punto del piso que está detrás de esa posición de la pantalla
    private bool BuscarPiso(Vector2 pantalla, out Vector3 punto)
    {
        punto = Vector3.zero;
        if (raycaster != null && raycaster.enabled &&
            raycaster.Raycast(pantalla, golpes, TrackableType.PlaneWithinPolygon))
        {
            punto = golpes[0].pose.position;
            return true;
        }

        if (!simular)
            return false;

        // Piso imaginario para probar en el editor sin AR
        Ray rayo = camara.ScreenPointToRay(pantalla);
        var piso = new Plane(Vector3.up, camara.transform.position + Vector3.down * 1.2f);
        if (piso.Raycast(rayo, out float distancia) && distancia < 15f)
        {
            punto = rayo.GetPoint(distancia);
            return true;
        }
        return false;
    }
}
