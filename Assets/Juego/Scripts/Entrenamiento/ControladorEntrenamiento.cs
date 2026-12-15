using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Pantallas del modo Entrenamiento físico:
//   Elegir luchador -> Modo (libre / reflejos) -> Fuerza del movimiento -> Tocar la mesa -> Entrenar -> Resultado
// ControladorJuego lo agrega solo y lo abre con el botón "Entrenamiento físico".
public class ControladorEntrenamiento : MonoBehaviour
{
    public CatalogoPersonajes catalogo;
    public ColocadorPiso piso;

    private Entrenamiento entrenamiento;
    private readonly DetectorGestos detector = new DetectorGestos();
    private Action alSalir;

    private DatosPersonaje luchador;
    private Entrenamiento.Modo modo;

    // Interfaz
    private Canvas canvas;
    private RectTransform raiz, pantallaEleccion, pantallaJuego, pantallaFin;
    private Text tituloEleccion, ayuda, mensaje, puntos, tiempo, combo, ganados, textoFin, pedido, instrucciones;
    private RectTransform listaEleccion, barraMovimiento, barraPedido, botonesPrueba;
    private Image colorMovimiento;
    private float finMensaje, finGanados;
    private Rect zonaSegura;
    private Action alAtras;

    // ================================================================ entrar y salir
    public void Abrir(Action volverAlMenu)
    {
        alSalir = volverAlMenu;
        if (entrenamiento == null)
        {
            entrenamiento = GetComponent<Entrenamiento>();
            if (entrenamiento == null)
                entrenamiento = gameObject.AddComponent<Entrenamiento>();
            entrenamiento.AlMensaje = Mensaje;
            entrenamiento.AlPuntos = p =>
            {
                ganados.text = "+" + p;
                finGanados = Time.time + 0.7f;
            };
            entrenamiento.AlTerminar = AlTerminar;
        }
        if (canvas == null)
            ConstruirInterfaz();
        canvas.gameObject.SetActive(true);
        PedirLuchador();
    }

    private void Salir()
    {
        entrenamiento.Detener();
        detector.Desactivar();
        LimpiarPiso();
        canvas.gameObject.SetActive(false);
        alSalir?.Invoke();
    }

    private void LimpiarPiso()
    {
        piso.Desactivar();
        piso.crearContenido = null;
        piso.alColocar = null;
        piso.sombraCentral = true;
        piso.soloTamanoYGiro = false;
    }

    // ================================================================ elegir
    private void PedirLuchador()
    {
        Mostrar(pantallaEleccion);
        tituloEleccion.text = "¿Quién entrena?";
        var lista = catalogo != null ? catalogo.personajes.Where(d => d != null && d.prefab != null) : Enumerable.Empty<DatosPersonaje>();
        LlenarEleccion(lista.Select(d => (d.nombre, d.descripcion, d.color, (Action)(() =>
        {
            luchador = d;
            PedirModo();
        }))), Salir);
    }

    private void PedirModo()
    {
        tituloEleccion.text = "Elige el entrenamiento";
        LlenarEleccion(new List<(string, string, Color, Action)>
        {
            ("Golpe libre", "30 s para pegarle al costal lo más fuerte y seguido posible. Récord: " + Record(Entrenamiento.Modo.Libre),
                UIRapida.Azul, () => { modo = Entrenamiento.Modo.Libre; PedirFuerza(); }),
            ("Reto de reflejos", "Haz el golpe que te pidan antes de que se acabe la barra. Récord: " + Record(Entrenamiento.Modo.Reflejos),
                new Color(0.80f, 0.45f, 0.10f), () => { modo = Entrenamiento.Modo.Reflejos; PedirFuerza(); }),
        }, PedirLuchador);
    }

    private void PedirFuerza()
    {
        tituloEleccion.text = "¿Qué tan fuerte hay que moverlo?";
        LlenarEleccion(new List<(string, string, Color, Action)>
        {
            ("Suave", "Movimientos cortos. Bueno para probar sentado.", new Color(0.18f, 0.55f, 0.32f), () => Preparar(0.75f)),
            ("Normal", "Un empujón decidido.", UIRapida.Azul, () => Preparar(1f)),
            ("Fuerte", "Hay que moverlo con ganas. Sujeta bien el teléfono.", new Color(0.75f, 0.22f, 0.20f), () => Preparar(1.35f)),
        }, PedirModo);
    }

    private static string ClaveRecord(Entrenamiento.Modo m) => "UNPA_Record_" + m;
    private static int Record(Entrenamiento.Modo m) => PlayerPrefs.GetInt(ClaveRecord(m), 0);

    // ================================================================ colocar y entrenar
    private void Preparar(float sensibilidad)
    {
        detector.sensibilidad = sensibilidad;
        detector.Activar();
        float frente = catalogo != null ? catalogo.frenteModelo : 180f;
        entrenamiento.Configurar(luchador, modo, frente, piso.MaterialSombra);

        LimpiarPiso();
        piso.crearContenido = entrenamiento.CrearArena;
        piso.sombraCentral = false;
        piso.alColocar = _ =>
        {
            piso.soloTamanoYGiro = true;
            entrenamiento.Comenzar();
        };
        piso.Activar(luchador);

        instrucciones.text = detector.HaySensores
            ? "Empuja el teléfono hacia adelante = GOLPE\nGíralo rápido como una perilla = PATADA"
            : "Sin sensores de movimiento (PC): usa los botones de prueba.";
        botonesPrueba.gameObject.SetActive(!detector.HaySensores);
        mensaje.text = "";
        Mostrar(pantallaJuego);
    }

    private void OtraVez()
    {
        Mostrar(pantallaJuego);
        if (piso.Personaje != null)
            entrenamiento.Comenzar();
        else
            Preparar(detector.sensibilidad);
    }

    private void AlTerminar()
    {
        int record = Record(modo);
        bool nuevo = entrenamiento.Puntos > record;
        if (nuevo)
        {
            PlayerPrefs.SetInt(ClaveRecord(modo), entrenamiento.Puntos);
            PlayerPrefs.Save();
        }
        textoFin.text = (nuevo ? "¡Nuevo récord!\n" : "") +
            entrenamiento.Puntos + " puntos\n" +
            "<size=44>" + entrenamiento.Aciertos + " golpes · mejor combo x" + entrenamiento.MejorCombo +
            "\nRécord: " + Mathf.Max(record, entrenamiento.Puntos) + "</size>";
        Invoke(nameof(MostrarFin), 1.2f);
    }

    private void MostrarFin()
    {
        if (!canvas.gameObject.activeSelf)
            return;
        pantallaFin.gameObject.SetActive(true);
        pantallaFin.SetAsLastSibling();
    }

    private void Mensaje(string texto, float segundos, Color color)
    {
        mensaje.text = texto;
        mensaje.color = color;
        finMensaje = Time.time + segundos;
    }

    // ================================================================ cada cuadro
    private void Update()
    {
        if (canvas == null || !canvas.gameObject.activeSelf)
            return;
        if (Screen.safeArea != zonaSegura)
            AjustarZonaSegura();
        if (!pantallaJuego.gameObject.activeSelf)
            return;

        // Gestos con el teléfono
        DetectorGestos.Gesto g = detector.Leer(out float fuerza);
        if (g != DetectorGestos.Gesto.Ninguno && piso.Personaje != null)
            entrenamiento.Gesto(g, fuerza);

        if (Time.time > finMensaje)
            mensaje.text = "";
        if (Time.time > finGanados)
            ganados.text = "";

        bool colocado = piso.Personaje != null;
        ayuda.transform.parent.gameObject.SetActive(!colocado);
        if (!colocado)
        {
            ayuda.text = piso.VePiso || piso.simular
                ? (piso.simular ? "(Prueba en PC) " : "") + "Toca la mesa para poner el costal."
                : "Apunta a una mesa y mueve el teléfono despacio.";
        }

        puntos.text = entrenamiento.Puntos.ToString();
        tiempo.text = colocado ? Mathf.CeilToInt(entrenamiento.TiempoRestante) + " s" : "";
        combo.text = entrenamiento.Combo > 1 ? "Combo x" + entrenamiento.Combo : "";

        // Barra de movimiento: cuánto se está moviendo el teléfono (lleno = ya cuenta como golpe)
        float m = Mathf.Clamp01(detector.Intensidad);
        barraMovimiento.anchorMax = new Vector2(m, 1f);
        colorMovimiento.color = m >= 0.99f ? new Color(1f, 0.8f, 0.2f) : new Color(0.35f, 0.7f, 1f);
        barraMovimiento.parent.gameObject.SetActive(detector.HaySensores);

        // Reto de reflejos: qué pide y cuánto tiempo queda
        bool hayPedido = entrenamiento.Pedido != DetectorGestos.Gesto.Ninguno;
        pedido.transform.parent.gameObject.SetActive(hayPedido);
        if (hayPedido)
        {
            pedido.text = entrenamiento.Pedido == DetectorGestos.Gesto.Golpe ? "¡GOLPE!" : "¡PATADA!";
            pedido.color = entrenamiento.Pedido == DetectorGestos.Gesto.Golpe ? new Color(0.45f, 0.75f, 1f) : new Color(1f, 0.65f, 0.25f);
            barraPedido.anchorMax = new Vector2(entrenamiento.FraccionPedido, 1f);
        }
    }

    // ================================================================ interfaz
    private void Mostrar(RectTransform p)
    {
        pantallaEleccion.gameObject.SetActive(p == pantallaEleccion);
        pantallaJuego.gameObject.SetActive(p == pantallaJuego);
        pantallaFin.gameObject.SetActive(p == pantallaFin);
    }

    private void ConstruirInterfaz()
    {
        canvas = new GameObject("Interfaz Entrenamiento", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var escala = canvas.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1080, 1920);
        escala.matchWidthOrHeight = 0.5f;
        raiz = UIRapida.Crear("Zona segura", canvas.transform);
        AjustarZonaSegura();

        ConstruirEleccion();
        ConstruirJuego();
        ConstruirFin();
    }

    private void AjustarZonaSegura()
    {
        zonaSegura = Screen.safeArea;
        raiz.anchorMin = new Vector2(zonaSegura.xMin / Screen.width, zonaSegura.yMin / Screen.height);
        raiz.anchorMax = new Vector2(zonaSegura.xMax / Screen.width, zonaSegura.yMax / Screen.height);
        raiz.offsetMin = raiz.offsetMax = Vector2.zero;
    }

    private static RectTransform Arriba(RectTransform rt, float alto, float y, float margen = 0f)
    {
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1); rt.sizeDelta = new Vector2(-margen * 2, alto); rt.anchoredPosition = new Vector2(0, -y);
        return rt;
    }

    private static RectTransform Abajo(RectTransform rt, float alto, float y, float margen = 0f)
    {
        rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0);
        rt.pivot = new Vector2(0.5f, 0); rt.sizeDelta = new Vector2(-margen * 2, alto); rt.anchoredPosition = new Vector2(0, y);
        return rt;
    }

    // ---------------------------------------------------------------- elegir
    private void ConstruirEleccion()
    {
        pantallaEleccion = UIRapida.Estirar(UIRapida.Panel("Eleccion entrenamiento", raiz, UIRapida.Fondo).rectTransform);
        tituloEleccion = UIRapida.Texto("Titulo", pantallaEleccion, "", 62, UIRapida.TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
        Arriba(tituloEleccion.rectTransform, 160, 30, 40);
        tituloEleccion.resizeTextForBestFit = true;
        tituloEleccion.resizeTextMinSize = 30;
        tituloEleccion.resizeTextMaxSize = 62;

        listaEleccion = UIRapida.Lista("Opciones", pantallaEleccion, false, 28);
        UIRapida.Estirar((RectTransform)listaEleccion.parent.parent, 60, 220, 60, 200);

        Button atras = UIRapida.Boton("Atrás", pantallaEleccion, UIRapida.Gris, () => alAtras?.Invoke(), 130);
        Abajo((RectTransform)atras.transform, 130, 50, 60);
    }

    private void LlenarEleccion(IEnumerable<(string titulo, string detalle, Color color, Action accion)> opciones, Action atras)
    {
        alAtras = atras;
        UIRapida.Vaciar(listaEleccion);
        foreach (var o in opciones)
        {
            Action accion = o.accion;
            Button b = UIRapida.Boton(o.titulo, listaEleccion, o.color, () => accion(), 220, -1, 56);
            Text t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.UpperLeft;
            UIRapida.Estirar(t.rectTransform, 40, 120, 40, 22);
            Text d = UIRapida.Texto("Detalle", b.transform, o.detalle, 32, UIRapida.TextoClaro, TextAnchor.LowerLeft);
            UIRapida.Estirar(d.rectTransform, 40, 20, 40, 96);
        }
    }

    // ---------------------------------------------------------------- entrenar
    private void ConstruirJuego()
    {
        pantallaJuego = UIRapida.Estirar(UIRapida.Crear("Entrenar", raiz));

        // Arriba: Salir | puntos | tiempo
        Image barra = UIRapida.Panel("Marcador", pantallaJuego, UIRapida.Barra);
        Arriba(barra.rectTransform, 190, 0);
        Button salir = UIRapida.Boton("Salir", barra.transform, UIRapida.Gris, Salir, 110, 200, 36);
        RectTransform s = (RectTransform)salir.transform;
        s.anchorMin = s.anchorMax = new Vector2(0, 0.5f); s.pivot = new Vector2(0, 0.5f);
        s.sizeDelta = new Vector2(200, 110); s.anchoredPosition = new Vector2(24, 0);

        puntos = UIRapida.Texto("Puntos", barra.transform, "0", 84, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIRapida.Estirar(puntos.rectTransform, 240, 40, 240, 0);
        Text etiqueta = UIRapida.Texto("Etiqueta", barra.transform, "PUNTOS", 28, UIRapida.TextoTenue);
        UIRapida.Estirar(etiqueta.rectTransform, 240, 8, 240, 140);
        tiempo = UIRapida.Texto("Tiempo", barra.transform, "", 52, UIRapida.TextoClaro, TextAnchor.MiddleRight, FontStyle.Bold);
        UIRapida.Estirar(tiempo.rectTransform, 780, 0, 30, 0);

        combo = UIRapida.Texto("Combo", pantallaJuego, "", 56, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Bold);
        Arriba(combo.rectTransform, 80, 200);
        ganados = UIRapida.Texto("Ganados", pantallaJuego, "", 56, new Color(0.6f, 1f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
        Arriba(ganados.rectTransform, 80, 280);

        // Ayuda mientras no se coloca
        Image caja = UIRapida.Panel("Ayuda", pantallaJuego, new Color(0, 0, 0, 0.45f), true);
        caja.raycastTarget = false;
        Arriba(caja.rectTransform, 120, 380, 40);
        ayuda = UIRapida.Texto("Texto", caja.transform, "", 38, UIRapida.TextoClaro);
        UIRapida.Estirar(ayuda.rectTransform, 24, 8, 24, 8);

        // Lo que pide el reto de reflejos, con su barra de tiempo
        Image cajaPedido = UIRapida.Panel("Pedido", pantallaJuego, new Color(0, 0, 0, 0.55f), true);
        cajaPedido.raycastTarget = false;
        RectTransform cp = cajaPedido.rectTransform;
        cp.anchorMin = new Vector2(0.5f, 0.5f); cp.anchorMax = new Vector2(0.5f, 0.5f);
        cp.sizeDelta = new Vector2(760, 230); cp.anchoredPosition = new Vector2(0, 330);
        pedido = UIRapida.Texto("Texto", cajaPedido.transform, "", 110, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIRapida.Estirar(pedido.rectTransform, 10, 50, 10, 10);
        Image fondoPedido = UIRapida.Panel("Barra", cajaPedido.transform, new Color(1, 1, 1, 0.15f));
        RectTransform fp = fondoPedido.rectTransform;
        fp.anchorMin = new Vector2(0, 0); fp.anchorMax = new Vector2(1, 0); fp.pivot = new Vector2(0.5f, 0);
        fp.sizeDelta = new Vector2(-60, 22); fp.anchoredPosition = new Vector2(0, 24);
        barraPedido = UIRapida.Estirar(UIRapida.Panel("Relleno", fondoPedido.transform, Color.white).rectTransform);

        // Mensaje grande
        mensaje = UIRapida.Texto("Mensaje", pantallaJuego, "", 110, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        RectTransform m = mensaje.rectTransform;
        m.anchorMin = new Vector2(0, 0.5f); m.anchorMax = new Vector2(1, 0.5f); m.sizeDelta = new Vector2(-40, 260); m.anchoredPosition = new Vector2(0, 90);
        var borde = mensaje.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(0, 0, 0, 0.8f);
        borde.effectDistance = new Vector2(4, -4);

        // Abajo: instrucciones, barra de movimiento y botones de prueba
        Image abajo = UIRapida.Panel("Abajo", pantallaJuego, UIRapida.Barra);
        Abajo(abajo.rectTransform, 330, 0);
        instrucciones = UIRapida.Texto("Instrucciones", abajo.transform, "", 36, UIRapida.TextoClaro);
        Arriba(instrucciones.rectTransform, 110, 20, 30);

        Image fondoMov = UIRapida.Panel("Movimiento", abajo.transform, new Color(0, 0, 0, 0.5f), true);
        Arriba(fondoMov.rectTransform, 44, 150, 60);
        Image relleno = UIRapida.Panel("Relleno", fondoMov.transform, Color.cyan, true);
        colorMovimiento = relleno;
        barraMovimiento = relleno.rectTransform;
        barraMovimiento.anchorMin = Vector2.zero; barraMovimiento.anchorMax = new Vector2(0, 1);
        barraMovimiento.offsetMin = new Vector2(4, 4); barraMovimiento.offsetMax = new Vector2(-4, -4);
        Text et = UIRapida.Texto("Etiqueta", fondoMov.transform, "movimiento", 26, Color.white);
        UIRapida.Estirar(et.rectTransform);

        botonesPrueba = UIRapida.Crear("Botones de prueba", abajo.transform);
        Abajo(botonesPrueba, 130, 30, 30);
        var fila = botonesPrueba.gameObject.AddComponent<HorizontalLayoutGroup>();
        fila.spacing = 24;
        fila.childControlWidth = fila.childControlHeight = true;
        fila.childForceExpandWidth = fila.childForceExpandHeight = true;
        UIRapida.Boton("Golpe (prueba)", botonesPrueba, UIRapida.Azul, () => entrenamiento.Gesto(DetectorGestos.Gesto.Golpe, UnityEngine.Random.Range(1f, 2.5f)), 130, -1, 40);
        UIRapida.Boton("Patada (prueba)", botonesPrueba, new Color(0.80f, 0.45f, 0.10f), () => entrenamiento.Gesto(DetectorGestos.Gesto.Patada, UnityEngine.Random.Range(1f, 2.5f)), 130, -1, 40);
    }

    // ---------------------------------------------------------------- resultado
    private void ConstruirFin()
    {
        Image fondo = UIRapida.Panel("Fin", raiz, new Color(0.05f, 0.06f, 0.09f, 0.88f));
        pantallaFin = UIRapida.Estirar(fondo.rectTransform);
        UIRapida.Columna(pantallaFin, 30, 90).childAlignment = TextAnchor.MiddleCenter;
        textoFin = UIRapida.Texto("Resultado", pantallaFin, "", 80, UIRapida.TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
        textoFin.supportRichText = true;
        UIRapida.Alto(textoFin, 420);
        UIRapida.Boton("Otra vez", pantallaFin, UIRapida.Azul, OtraVez, 150, -1, 50);
        UIRapida.Boton("Cambiar entrenamiento", pantallaFin, UIRapida.Gris, () =>
        {
            entrenamiento.Detener();
            LimpiarPiso();
            Mostrar(pantallaEleccion);
            PedirModo();
        }, 150, -1, 46);
        UIRapida.Boton("Menú principal", pantallaFin, UIRapida.Gris, Salir, 150, -1, 46);
    }
}
