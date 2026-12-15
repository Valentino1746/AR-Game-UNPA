using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

// UNPA Arena: menú principal, elección de personaje y galería en AR con botones de animación.
//   Inicio  ->  "Duelo vs IA" (fase 3)                 ->  ControladorDuelo
//           ->  "Entrenamiento físico" (fase 4)        ->  ControladorEntrenamiento
//           ->  "Colocar en el piso" (sin marcadores)  ->  Elegir personaje  ->  AR
//           ->  "Usar tarjetas" (con marcadores)       ->  AR
// La interfaz se arma sola con los personajes del catálogo (Juego/Datos/Catalogo).
public class ControladorJuego : MonoBehaviour
{
    public CatalogoPersonajes catalogo;
    public ColocadorPiso piso;
    public SeguidorTarjetas tarjetas;

    [Tooltip("Fondo redondeado de los botones (lo pone el menú 3; puede quedar vacío)")]
    public Sprite spriteRedondeado;

    private enum Modo { Piso, Tarjetas }

    private Modo modo;
    private DatosPersonaje elegido;      // modo piso
    private DatosPersonaje activo;       // modo tarjetas (null = todos)
    private bool cambiandoDesdeAR;

    // Interfaz
    private RectTransform pantallaInicio, pantallaEleccion, pantallaAR;
    private Text titulo, ayuda;
    private Button botonCambiar;
    private RectTransform listaAnimaciones, filaVisibles;
    private Rect zonaSegura;
    private RectTransform raizSegura;
    private ControladorDuelo duelo;
    private ControladorEntrenamiento entrenamiento;
    private DatosPersonaje animacionesDe;
    private bool animacionesDeTodos;

    private void Start()
    {
        if (piso == null) piso = FindFirstObjectByType<ColocadorPiso>();
        if (tarjetas == null) tarjetas = FindFirstObjectByType<SeguidorTarjetas>();

        if (catalogo == null || catalogo.personajes.Count(d => d != null && d.prefab != null) == 0)
            Debug.LogError("UNPA Arena: el catálogo está vacío. Corre Tools > UNPA Arena > 3.");

        if (piso != null) { piso.catalogo = catalogo; piso.Desactivar(); }
        if (tarjetas != null)
        {
            tarjetas.catalogo = catalogo;
            tarjetas.Desactivar();
            tarjetas.AlAparecer = AlCambiarTarjetas;
        }

        PrepararEventSystem();
        UIRapida.Fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        UIRapida.Redondeado = spriteRedondeado;
        ConstruirInterfaz();
        Mostrar(pantallaInicio);
    }

    // Sin EventSystem con acciones de entrada, los botones no reciben clics ni toques
    private static void PrepararEventSystem()
    {
        UnityEngine.EventSystems.EventSystem es = FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (es == null)
            es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
        if (!es.TryGetComponent(out UnityEngine.InputSystem.UI.InputSystemUIInputModule modulo))
            modulo = es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        if (modulo.actionsAsset == null || modulo.point == null || modulo.point.action == null || modulo.leftClick == null || modulo.leftClick.action == null)
        {
            modulo.AssignDefaultActions();
            Debug.Log("UNPA Arena: asigné las acciones de entrada por defecto al EventSystem.");
        }
#else
        if (!es.TryGetComponent(out UnityEngine.EventSystems.StandaloneInputModule _))
            es.gameObject.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
    }

    // ================================================================ pantallas
    private void ConstruirInterfaz()
    {
        var canvas = new GameObject("Interfaz", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var escala = canvas.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1080, 1920);
        escala.matchWidthOrHeight = 0.5f;

        // Todo va dentro de la zona segura (sin la muesca ni la barra del teléfono)
        raizSegura = UIRapida.Crear("Zona segura", canvas.transform);
        AjustarZonaSegura();

        ConstruirInicio();
        ConstruirEleccion();
        ConstruirAR();
    }

    private void ConstruirInicio()
    {
        Image fondo = UIRapida.Panel("Inicio", raizSegura, UIRapida.Fondo);
        pantallaInicio = UIRapida.Estirar(fondo.rectTransform);
        UIRapida.Columna(pantallaInicio, 26, 70).childAlignment = TextAnchor.MiddleCenter;

        UIRapida.Alto(UIRapida.Texto("Titulo", pantallaInicio, "UNPA Arena AR", 96, UIRapida.TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold), 150);
        UIRapida.Alto(UIRapida.Texto("Subtitulo", pantallaInicio, "Duelos, entrenamiento y galería", 44, UIRapida.TextoTenue), 80);
        UIRapida.Alto(UIRapida.Crear("Espacio", pantallaInicio).gameObject.AddComponent<LayoutElement>(), 50);

        UIRapida.Boton("Duelo vs IA", pantallaInicio, new Color(0.80f, 0.30f, 0.15f), AbrirDuelo, 150, -1, 50);
        UIRapida.Alto(UIRapida.Texto("Nota duelo", pantallaInicio, "Dos luchadores sobre la mesa: gana 2 rondas.", 34, UIRapida.TextoTenue), 60);
        UIRapida.Boton("Entrenamiento físico", pantallaInicio, new Color(0.15f, 0.55f, 0.35f), AbrirEntrenamiento, 150, -1, 50);
        UIRapida.Alto(UIRapida.Texto("Nota entrenamiento", pantallaInicio, "Mueve el teléfono para pegarle al costal.", 34, UIRapida.TextoTenue), 60);

        UIRapida.Boton("Colocar en el piso", pantallaInicio, UIRapida.Azul, () => Empezar(Modo.Piso), 150, -1, 50);
        UIRapida.Alto(UIRapida.Texto("Nota piso", pantallaInicio, "Sin marcadores: apunta a una mesa o al piso.", 34, UIRapida.TextoTenue), 60);
        UIRapida.Boton("Usar tarjetas", pantallaInicio, UIRapida.Gris, () => Empezar(Modo.Tarjetas), 150, -1, 50);
        UIRapida.Alto(UIRapida.Texto("Nota tarjetas", pantallaInicio, "Con las tarjetas impresas: cada una trae a su personaje.", 34, UIRapida.TextoTenue), 60);
    }

    private void ConstruirEleccion()
    {
        Image fondo = UIRapida.Panel("Eleccion", raizSegura, UIRapida.Fondo);
        pantallaEleccion = UIRapida.Estirar(fondo.rectTransform);

        Text t = UIRapida.Texto("Titulo", pantallaEleccion, "Elige tu personaje", 70, UIRapida.TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1); rt.sizeDelta = new Vector2(0, 160); rt.anchoredPosition = new Vector2(0, -30);

        RectTransform contenido = UIRapida.Lista("Personajes", pantallaEleccion, false, 30);
        UIRapida.Estirar((RectTransform)contenido.parent.parent, 60, 220, 60, 200);
        foreach (DatosPersonaje d in catalogo != null ? catalogo.personajes : new List<DatosPersonaje>())
        {
            if (d == null || d.prefab == null)
                continue;
            DatosPersonaje este = d;
            Button b = UIRapida.Boton(d.nombre, contenido, d.color, () => Elegir(este), 230, -1, 60);
            // Nombre arriba, descripción abajo
            Text nombre = b.GetComponentInChildren<Text>();
            nombre.alignment = TextAnchor.UpperLeft;
            UIRapida.Estirar(nombre.rectTransform, 40, 120, 40 + (d.foto != null ? 200 : 0), 24);
            Text desc = UIRapida.Texto("Descripcion", b.transform, d.descripcion, 34, UIRapida.TextoClaro, TextAnchor.LowerLeft);
            UIRapida.Estirar(desc.rectTransform, 40, 24, 40 + (d.foto != null ? 200 : 0), 100);
            if (d.foto != null)
            {
                Image foto = UIRapida.Panel("Foto", b.transform, Color.white);
                foto.sprite = d.foto;
                foto.preserveAspect = true;
                foto.raycastTarget = false;
                RectTransform f = foto.rectTransform;
                f.anchorMin = new Vector2(1, 0); f.anchorMax = new Vector2(1, 1);
                f.pivot = new Vector2(1, 0.5f); f.sizeDelta = new Vector2(190, -20); f.anchoredPosition = new Vector2(-15, 0);
            }
        }

        Button atras = UIRapida.Boton("Atrás", pantallaEleccion, UIRapida.Gris, AtrasDesdeEleccion, 130);
        RectTransform a = (RectTransform)atras.transform;
        a.anchorMin = new Vector2(0, 0); a.anchorMax = new Vector2(1, 0);
        a.pivot = new Vector2(0.5f, 0); a.sizeDelta = new Vector2(-120, 130); a.anchoredPosition = new Vector2(0, 50);
    }

    private void ConstruirAR()
    {
        pantallaAR = UIRapida.Estirar(UIRapida.Crear("AR", raizSegura));

        // Barra de arriba: Menú | nombre | Cambiar
        Image barra = UIRapida.Panel("Barra arriba", pantallaAR, UIRapida.Barra);
        RectTransform b = barra.rectTransform;
        b.anchorMin = new Vector2(0, 1); b.anchorMax = new Vector2(1, 1);
        b.pivot = new Vector2(0.5f, 1); b.sizeDelta = new Vector2(0, 150); b.anchoredPosition = Vector2.zero;
        var fila = barra.gameObject.AddComponent<HorizontalLayoutGroup>();
        fila.padding = new RectOffset(20, 20, 18, 18);
        fila.spacing = 20;
        fila.childControlWidth = true; fila.childControlHeight = true;
        fila.childForceExpandWidth = false; fila.childForceExpandHeight = true;

        UIRapida.Boton("Menú", barra.transform, UIRapida.Gris, VolverAlInicio, 110, 220);
        titulo = UIRapida.Texto("Nombre", barra.transform, "", 56, UIRapida.TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
        titulo.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        botonCambiar = UIRapida.Boton("Cambiar", barra.transform, UIRapida.Azul, () =>
        {
            cambiandoDesdeAR = true;
            Mostrar(pantallaEleccion);
        }, 110, 260);

        // Mensaje de ayuda debajo de la barra
        Image caja = UIRapida.Panel("Ayuda", pantallaAR, new Color(0, 0, 0, 0.45f), true);
        caja.raycastTarget = false;
        RectTransform c = caja.rectTransform;
        c.anchorMin = new Vector2(0, 1); c.anchorMax = new Vector2(1, 1);
        c.pivot = new Vector2(0.5f, 1); c.sizeDelta = new Vector2(-80, 130); c.anchoredPosition = new Vector2(0, -175);
        ayuda = UIRapida.Texto("Texto", caja.transform, "", 38, UIRapida.TextoClaro);
        UIRapida.Estirar(ayuda.rectTransform, 24, 8, 24, 8);

        // Modo tarjetas: a quién se anima (fila de nombres)
        Image zonaVisibles = UIRapida.Panel("Visibles", pantallaAR, new Color(0, 0, 0, 0));
        zonaVisibles.raycastTarget = false;   // que no tape el toque al piso
        RectTransform v = zonaVisibles.rectTransform;
        v.anchorMin = new Vector2(0, 0); v.anchorMax = new Vector2(1, 0);
        v.pivot = new Vector2(0.5f, 0); v.sizeDelta = new Vector2(0, 120); v.anchoredPosition = new Vector2(0, 250);
        filaVisibles = UIRapida.Lista("Fila", zonaVisibles.transform, true, 16);
        UIRapida.Estirar((RectTransform)filaVisibles.parent.parent);

        // Barra de abajo: botones de animación que se deslizan de lado
        Image abajo = UIRapida.Panel("Barra abajo", pantallaAR, UIRapida.Barra);
        RectTransform ab = abajo.rectTransform;
        ab.anchorMin = new Vector2(0, 0); ab.anchorMax = new Vector2(1, 0);
        ab.pivot = new Vector2(0.5f, 0); ab.sizeDelta = new Vector2(0, 230); ab.anchoredPosition = Vector2.zero;
        listaAnimaciones = UIRapida.Lista("Animaciones", abajo.transform, true, 18);
        UIRapida.Estirar((RectTransform)listaAnimaciones.parent.parent, 0, 30, 0, 30);
    }

    private void Mostrar(RectTransform pantalla)
    {
        pantallaInicio.gameObject.SetActive(pantalla == pantallaInicio);
        pantallaEleccion.gameObject.SetActive(pantalla == pantallaEleccion);
        pantallaAR.gameObject.SetActive(pantalla == pantallaAR);
    }

    private void AjustarZonaSegura()
    {
        zonaSegura = Screen.safeArea;
        raizSegura.anchorMin = new Vector2(zonaSegura.xMin / Screen.width, zonaSegura.yMin / Screen.height);
        raizSegura.anchorMax = new Vector2(zonaSegura.xMax / Screen.width, zonaSegura.yMax / Screen.height);
        raizSegura.offsetMin = Vector2.zero;
        raizSegura.offsetMax = Vector2.zero;
    }

    // ================================================================ acciones
    private void Empezar(Modo m)
    {
        modo = m;
        cambiandoDesdeAR = false;
        if (m == Modo.Piso)
        {
            Mostrar(pantallaEleccion);
            return;
        }
        activo = null;
        tarjetas.Activar();
        botonCambiar.gameObject.SetActive(false);
        titulo.text = "Tarjetas";
        ActualizarVisibles();
        Mostrar(pantallaAR);
    }

    private void Elegir(DatosPersonaje d)
    {
        elegido = d;
        if (cambiandoDesdeAR)
            piso.CambiarPersonaje(d);
        else
            piso.Activar(d);
        cambiandoDesdeAR = false;
        botonCambiar.gameObject.SetActive(true);
        filaVisibles.parent.parent.gameObject.SetActive(false);
        titulo.text = d.nombre;
        LlenarAnimaciones(d, false);
        Mostrar(pantallaAR);
    }

    private void AtrasDesdeEleccion()
    {
        if (cambiandoDesdeAR)
        {
            cambiandoDesdeAR = false;
            Mostrar(pantallaAR);
        }
        else
        {
            Mostrar(pantallaInicio);
        }
    }

    private void AbrirDuelo()
    {
        if (duelo == null)
        {
            if (!TryGetComponent(out duelo))
                duelo = gameObject.AddComponent<ControladorDuelo>();
            duelo.catalogo = catalogo;
            duelo.piso = piso;
        }
        piso.Desactivar();
        tarjetas.Desactivar();
        Mostrar(null);
        duelo.Abrir(() => Mostrar(pantallaInicio));
    }

    private void AbrirEntrenamiento()
    {
        if (entrenamiento == null)
        {
            if (!TryGetComponent(out entrenamiento))
                entrenamiento = gameObject.AddComponent<ControladorEntrenamiento>();
            entrenamiento.catalogo = catalogo;
            entrenamiento.piso = piso;
        }
        piso.Desactivar();
        tarjetas.Desactivar();
        Mostrar(null);
        entrenamiento.Abrir(() => Mostrar(pantallaInicio));
    }

    private void VolverAlInicio()
    {
        piso.Desactivar();
        tarjetas.Desactivar();
        Mostrar(pantallaInicio);
    }

    // Botones de animación del personaje (o los que tienen en común todos, en modo tarjetas)
    private void LlenarAnimaciones(DatosPersonaje d, bool deTodos)
    {
        if (animacionesDe == d && animacionesDeTodos == deTodos && listaAnimaciones.childCount > 0)
            return;
        animacionesDe = d;
        animacionesDeTodos = deTodos;
        UIRapida.Vaciar(listaAnimaciones);

        IEnumerable<DatosPersonaje.Animacion> lista;
        if (deTodos)
        {
            List<DatosPersonaje> visibles = tarjetas.Visibles;
            lista = visibles.Count == 0
                ? Enumerable.Empty<DatosPersonaje.Animacion>()
                : visibles[0].animaciones.Where(a => visibles.All(o => o.animaciones.Any(x => x.estado == a.estado)));
        }
        else
        {
            lista = d != null ? d.animaciones : Enumerable.Empty<DatosPersonaje.Animacion>();
        }

        foreach (DatosPersonaje.Animacion a in lista)
        {
            string estado = a.estado;
            UIRapida.Boton(a.etiqueta, listaAnimaciones, UIRapida.Azul, () => Animar(estado), 160, 290, 40);
        }
    }

    private void Animar(string estado)
    {
        if (modo == Modo.Piso)
        {
            FabricaPersonajes.Reproducir(piso.Personaje, estado);
            return;
        }
        if (activo != null)
        {
            FabricaPersonajes.Reproducir(tarjetas.PersonajeDe(activo), estado);
            return;
        }
        foreach (DatosPersonaje d in tarjetas.Visibles)
            FabricaPersonajes.Reproducir(tarjetas.PersonajeDe(d), estado);
    }

    // ================================================================ modo tarjetas
    private void AlCambiarTarjetas(DatosPersonaje aparecio)
    {
        if (activo != null && !tarjetas.Visibles.Contains(activo))
            activo = null;
        ActualizarVisibles();
    }

    private void ActualizarVisibles()
    {
        UIRapida.Vaciar(filaVisibles);
        List<DatosPersonaje> visibles = tarjetas.Visibles;
        filaVisibles.parent.parent.gameObject.SetActive(visibles.Count > 1);
        if (visibles.Count > 1)
        {
            UIRapida.Boton("Todos", filaVisibles, activo == null ? UIRapida.Azul : UIRapida.Gris, () => ElegirTarjeta(null), 96, 220, 36);
            foreach (DatosPersonaje d in visibles)
            {
                DatosPersonaje este = d;
                UIRapida.Boton(d.nombre, filaVisibles, activo == d ? d.color : UIRapida.Gris, () => ElegirTarjeta(este), 96, 260, 36);
            }
        }

        if (visibles.Count == 1)
            LlenarAnimaciones(visibles[0], false);
        else if (activo != null)
            LlenarAnimaciones(activo, false);
        else
            LlenarAnimaciones(null, true);
        animacionesDe = null;   // la próxima vez se rehace (pudo cambiar quién se ve)
        titulo.text = visibles.Count == 1 ? visibles[0].nombre : activo != null ? activo.nombre : "Tarjetas";
    }

    private void ElegirTarjeta(DatosPersonaje d)
    {
        activo = d;
        ActualizarVisibles();
    }

    // ================================================================ cada cuadro
    private void Update()
    {
        if (raizSegura != null && Screen.safeArea != zonaSegura)
            AjustarZonaSegura();

        if (piso != null)
            piso.simular = Application.isEditor &&
                (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.Unsupported);

        if (pantallaAR != null && pantallaAR.gameObject.activeSelf)
            ayuda.text = TextoAyuda();
    }

    private string TextoAyuda()
    {
        bool simulando = piso != null && piso.simular;
        switch (ARSession.state)
        {
            case ARSessionState.Unsupported:
                if (!simulando)
                    return "Este teléfono no es compatible con AR (ARCore).";
                break;
            case ARSessionState.NeedsInstall:
            case ARSessionState.Installing:
                return "Instala o actualiza \"Google Play Services for AR\" y vuelve a abrir el juego.";
            case ARSessionState.CheckingAvailability:
            case ARSessionState.SessionInitializing:
                return "Iniciando la cámara... mueve el teléfono despacio.";
        }

        if (modo == Modo.Tarjetas)
        {
            if (!tarjetas.Activo)
                return "Falta la biblioteca de marcadores: corre Tools > UNPA Arena > 3.";
            if (tarjetas.Visibles.Count == 0)
                return "Apunta la cámara a una tarjeta impresa.";
            return tarjetas.Visibles.Count > 1
                ? "Elige abajo a quién animar, o \"Todos\"."
                : "Usa los botones de abajo para animarlo.";
        }

        string prefijo = simulando ? "(Prueba en PC) " : "";
        if (piso.Personaje == null)
        {
            return piso.VePiso || simulando
                ? prefijo + "Toca el piso para colocar a " + (elegido != null ? elegido.nombre : "tu personaje") + "."
                : "Apunta a una mesa o al piso y mueve el teléfono despacio.";
        }
        return prefijo + "Arrastra para moverlo. Dos dedos: tamaño y giro.";
    }
}
