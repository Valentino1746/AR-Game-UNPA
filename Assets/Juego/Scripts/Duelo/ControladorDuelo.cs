using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Pantallas del modo Duelo vs IA:
//   Elegir luchador -> Elegir rival -> Dificultad -> Tocar la mesa -> Pelea -> Resultado
// ControladorJuego lo agrega solo y lo abre con el botón "Duelo vs IA".
public class ControladorDuelo : MonoBehaviour
{
    public CatalogoPersonajes catalogo;
    public ColocadorPiso piso;

    private Duelo duelo;
    private Action alSalir;

    private DatosPersonaje miLuchador, miRival;
    private Duelo.Dificultad dificultad = Duelo.Dificultad.Normal;

    // Interfaz
    private Canvas canvas;
    private RectTransform raiz, pantallaEleccion, pantallaPelea, pantallaFin;
    private Text tituloEleccion, ayuda, mensaje, reloj, textoFin;
    private RectTransform listaEleccion;
    private Barra barraJugador, barraRival;
    private Button botonEspecial;
    private Image cargaEspecial;
    private readonly List<Button> botonesAccion = new List<Button>();
    private float finMensaje;
    private Rect zonaSegura;

    private class Barra
    {
        public Text nombre, rondas, danio;
        public RectTransform relleno;
        public Image colorRelleno;
        public float finDanio;
    }

    // ================================================================ entrar y salir
    public void Abrir(Action volverAlMenu)
    {
        alSalir = volverAlMenu;
        if (duelo == null)
        {
            duelo = gameObject.GetComponent<Duelo>();
            if (duelo == null)
                duelo = gameObject.AddComponent<Duelo>();
            duelo.AlMensaje = Mensaje;
            duelo.AlRecibirGolpe = AlRecibirGolpe;
            duelo.AlTerminar = AlTerminar;
        }
        if (canvas == null)
            ConstruirInterfaz();
        canvas.gameObject.SetActive(true);
        PedirLuchador();
    }

    private void Salir()
    {
        duelo.Detener();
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
    private List<DatosPersonaje> Disponibles() =>
        catalogo != null ? catalogo.personajes.Where(d => d != null && d.prefab != null).ToList() : new List<DatosPersonaje>();

    private void PedirLuchador()
    {
        Mostrar(pantallaEleccion);
        tituloEleccion.text = "Elige tu luchador";
        LlenarEleccion(Disponibles().Select(d => (d.nombre, d.descripcion, d.color, (Action)(() =>
        {
            miLuchador = d;
            PedirRival();
        }))), Salir);
    }

    private void PedirRival()
    {
        tituloEleccion.text = "Elige a tu rival";
        List<DatosPersonaje> rivales = Disponibles().Where(d => d != miLuchador).ToList();
        if (rivales.Count == 0)
            rivales = Disponibles();   // si solo hay uno, pelea contra sí mismo
        var opciones = new List<(string, string, Color, Action)>
        {
            ("Al azar", "Que el juego elija por ti.", UIRapida.Gris, () =>
            {
                miRival = rivales[UnityEngine.Random.Range(0, rivales.Count)];
                PedirDificultad();
            }),
        };
        opciones.AddRange(rivales.Select(d => (d.nombre, d.descripcion, d.color, (Action)(() =>
        {
            miRival = d;
            PedirDificultad();
        }))));
        LlenarEleccion(opciones, PedirLuchador);
    }

    private void PedirDificultad()
    {
        tituloEleccion.text = miLuchador.nombre + "  vs  " + miRival.nombre;
        LlenarEleccion(new List<(string, string, Color, Action)>
        {
            ("Fácil", "El rival casi no bloquea y ataca despacio.", new Color(0.18f, 0.55f, 0.32f), () => Preparar(Duelo.Dificultad.Facil)),
            ("Normal", "Un reto justo.", UIRapida.Azul, () => Preparar(Duelo.Dificultad.Normal)),
            ("Difícil", "Bloquea seguido y ataca rápido.", new Color(0.75f, 0.22f, 0.20f), () => Preparar(Duelo.Dificultad.Dificil)),
        }, PedirRival);
    }

    // ================================================================ colocar y pelear
    private void Preparar(Duelo.Dificultad dif)
    {
        dificultad = dif;
        float frente = catalogo != null ? catalogo.frenteModelo : 180f;
        duelo.Configurar(miLuchador, miRival, dif, frente, piso.MaterialSombra, piso.MaterialIndicador);

        LimpiarPiso();
        piso.crearContenido = duelo.CrearArena;
        piso.sombraCentral = false;
        piso.alColocar = _ =>
        {
            piso.soloTamanoYGiro = true;
            duelo.Comenzar();
        };
        piso.Activar(miLuchador);

        barraJugador.nombre.text = miLuchador.nombre;
        barraRival.nombre.text = miRival.nombre;
        mensaje.text = "";
        Mostrar(pantallaPelea);
    }

    private void Revancha()
    {
        Mostrar(pantallaPelea);
        if (piso.Personaje != null)
        {
            duelo.Comenzar();
        }
        else
        {
            Preparar(dificultad);
        }
    }

    private void AlTerminar(bool gane)
    {
        textoFin.text = gane ? "¡Ganaste!\n" + miLuchador.nombre + " es el campeón" : "Perdiste\n" + miRival.nombre + " ganó esta vez";
        Mostrar(pantallaFin);
        pantallaPelea.gameObject.SetActive(true);   // se siguen viendo las barras detrás
        pantallaFin.SetAsLastSibling();
    }

    private void AlRecibirGolpe(Duelo.Luchador quien, float danio, bool bloqueo)
    {
        Barra b = quien.esJugador ? barraJugador : barraRival;
        b.danio.text = bloqueo ? "Bloqueo  -" + Mathf.RoundToInt(danio) : "-" + Mathf.RoundToInt(danio);
        b.danio.color = bloqueo ? new Color(0.6f, 0.85f, 1f) : new Color(1f, 0.85f, 0.3f);
        b.finDanio = Time.time + 0.8f;
#if UNITY_ANDROID || UNITY_IOS
        if (quien.esJugador && !bloqueo)
            Handheld.Vibrate();
#endif
    }

    private void Mensaje(string texto, float segundos)
    {
        mensaje.text = texto;
        finMensaje = Time.time + segundos;
    }

    // ================================================================ cada cuadro
    private void Update()
    {
        if (canvas == null || !canvas.gameObject.activeSelf)
            return;
        if (Screen.safeArea != zonaSegura)
            AjustarZonaSegura();
        if (!pantallaPelea.gameObject.activeSelf)
            return;

        if (Time.time > finMensaje)
            mensaje.text = "";

        bool colocado = piso.Personaje != null;
        ayuda.transform.parent.gameObject.SetActive(!colocado);
        if (!colocado)
        {
            ayuda.text = piso.VePiso || piso.simular
                ? (piso.simular ? "(Prueba en PC) " : "") + "Toca la mesa para poner la arena."
                : "Apunta a una mesa y mueve el teléfono despacio.";
        }

        if (duelo.Jugador != null)
        {
            Pintar(barraJugador, duelo.Jugador);
            Pintar(barraRival, duelo.Rival);
            reloj.text = colocado ? Mathf.CeilToInt(duelo.TiempoRestante).ToString() : "";

            bool puede = duelo.PuedeActuar(duelo.Jugador);
            foreach (Button b in botonesAccion)
                b.interactable = puede;
            float espera = duelo.EsperaEspecial(duelo.Jugador);
            botonEspecial.interactable = puede && espera <= 0f;
            cargaEspecial.rectTransform.anchorMax = new Vector2(1f, 1f - Mathf.Clamp01(espera / duelo.esperaEspecial));
        }
    }

    private void Pintar(Barra b, Duelo.Luchador l)
    {
        float v = Mathf.Clamp01(l.vida / duelo.vidaMaxima);
        b.relleno.anchorMax = new Vector2(v, 1f);
        b.colorRelleno.color = Color.Lerp(new Color(0.85f, 0.2f, 0.2f), new Color(0.25f, 0.8f, 0.35f), v);
        b.rondas.text = new string('●', l.victorias) + new string('○', Mathf.Max(0, duelo.rondasParaGanar - l.victorias));
        if (Time.time > b.finDanio)
            b.danio.text = "";
    }

    // ================================================================ interfaz
    private void Mostrar(RectTransform p)
    {
        pantallaEleccion.gameObject.SetActive(p == pantallaEleccion);
        pantallaPelea.gameObject.SetActive(p == pantallaPelea);
        pantallaFin.gameObject.SetActive(p == pantallaFin);
    }

    private void ConstruirInterfaz()
    {
        canvas = new GameObject("Interfaz Duelo", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var escala = canvas.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1080, 1920);
        escala.matchWidthOrHeight = 0.5f;
        raiz = UIRapida.Crear("Zona segura", canvas.transform);
        AjustarZonaSegura();

        ConstruirEleccion();
        ConstruirPelea();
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
    private Button botonAtras;
    private Action alAtras;

    private void ConstruirEleccion()
    {
        pantallaEleccion = UIRapida.Estirar(UIRapida.Panel("Eleccion duelo", raiz, UIRapida.Fondo).rectTransform);
        tituloEleccion = UIRapida.Texto("Titulo", pantallaEleccion, "", 66, UIRapida.TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
        Arriba(tituloEleccion.rectTransform, 160, 30, 40);
        tituloEleccion.resizeTextForBestFit = true;
        tituloEleccion.resizeTextMinSize = 30;
        tituloEleccion.resizeTextMaxSize = 66;

        listaEleccion = UIRapida.Lista("Opciones", pantallaEleccion, false, 28);
        UIRapida.Estirar((RectTransform)listaEleccion.parent.parent, 60, 220, 60, 200);

        botonAtras = UIRapida.Boton("Atrás", pantallaEleccion, UIRapida.Gris, () => alAtras?.Invoke(), 130);
        Abajo((RectTransform)botonAtras.transform, 130, 50, 60);
    }

    private void LlenarEleccion(IEnumerable<(string titulo, string detalle, Color color, Action accion)> opciones, Action atras)
    {
        alAtras = atras;
        UIRapida.Vaciar(listaEleccion);
        foreach (var o in opciones)
        {
            Action accion = o.accion;
            Button b = UIRapida.Boton(o.titulo, listaEleccion, o.color, () => accion(), 200, -1, 56);
            Text t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.UpperLeft;
            UIRapida.Estirar(t.rectTransform, 40, 100, 40, 22);
            Text d = UIRapida.Texto("Detalle", b.transform, o.detalle, 32, UIRapida.TextoClaro, TextAnchor.LowerLeft);
            UIRapida.Estirar(d.rectTransform, 40, 22, 40, 100);
        }
    }

    // ---------------------------------------------------------------- pelea
    private void ConstruirPelea()
    {
        pantallaPelea = UIRapida.Estirar(UIRapida.Crear("Pelea", raiz));

        // Barras de vida arriba
        Image arriba = UIRapida.Panel("Barras", pantallaPelea, UIRapida.Barra);
        Arriba(arriba.rectTransform, 210, 0);
        barraJugador = CrearBarra(arriba.transform, true);
        barraRival = CrearBarra(arriba.transform, false);
        reloj = UIRapida.Texto("Reloj", arriba.transform, "", 64, UIRapida.TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
        RectTransform r = reloj.rectTransform;
        r.anchorMin = new Vector2(0.5f, 0); r.anchorMax = new Vector2(0.5f, 1); r.sizeDelta = new Vector2(150, -40); r.anchoredPosition = new Vector2(0, -20);

        Button salir = UIRapida.Boton("Salir", pantallaPelea, UIRapida.Gris, Salir, 90, 190, 34);
        RectTransform s = (RectTransform)salir.transform;
        s.anchorMin = s.anchorMax = new Vector2(0, 1); s.pivot = new Vector2(0, 1);
        s.sizeDelta = new Vector2(190, 90); s.anchoredPosition = new Vector2(24, -230);

        // Ayuda mientras no se coloca la arena
        Image caja = UIRapida.Panel("Ayuda", pantallaPelea, new Color(0, 0, 0, 0.45f), true);
        caja.raycastTarget = false;
        Arriba(caja.rectTransform, 120, 340, 40);
        ayuda = UIRapida.Texto("Texto", caja.transform, "", 38, UIRapida.TextoClaro);
        UIRapida.Estirar(ayuda.rectTransform, 24, 8, 24, 8);

        // Mensaje grande al centro (Ronda 1, 3, 2, 1, K.O.)
        mensaje = UIRapida.Texto("Mensaje", pantallaPelea, "", 120, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        RectTransform m = mensaje.rectTransform;
        m.anchorMin = new Vector2(0, 0.5f); m.anchorMax = new Vector2(1, 0.5f); m.sizeDelta = new Vector2(-40, 300); m.anchoredPosition = new Vector2(0, 150);
        var sombra = mensaje.gameObject.AddComponent<Outline>();
        sombra.effectColor = new Color(0, 0, 0, 0.8f);
        sombra.effectDistance = new Vector2(4, -4);

        // Botones de pelea abajo: dos filas
        Image abajo = UIRapida.Panel("Acciones", pantallaPelea, UIRapida.Barra);
        Abajo(abajo.rectTransform, 400, 0);
        var rejilla = abajo.gameObject.AddComponent<GridLayoutGroup>();
        rejilla.padding = new RectOffset(30, 30, 30, 30);
        rejilla.spacing = new Vector2(24, 24);
        rejilla.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        rejilla.constraintCount = 2;
        rejilla.cellSize = new Vector2(498, 158);

        botonesAccion.Add(UIRapida.Boton("Golpe", abajo.transform, UIRapida.Azul, () => duelo.AccionJugador(Duelo.Accion.Golpe), 158, -1, 50));
        botonesAccion.Add(UIRapida.Boton("Patada", abajo.transform, UIRapida.Azul, () => duelo.AccionJugador(Duelo.Accion.Patada), 158, -1, 50));
        botonesAccion.Add(UIRapida.Boton("Bloquear", abajo.transform, new Color(0.25f, 0.45f, 0.55f), () => duelo.AccionJugador(Duelo.Accion.Bloquear), 158, -1, 50));
        botonEspecial = UIRapida.Boton("Especial", abajo.transform, new Color(0.80f, 0.45f, 0.10f), () => duelo.AccionJugador(Duelo.Accion.Especial), 158, -1, 50);
        // Sombra que baja mientras se recarga el Especial
        cargaEspecial = UIRapida.Panel("Recarga", botonEspecial.transform, new Color(0, 0, 0, 0.45f), true);
        cargaEspecial.raycastTarget = false;
        UIRapida.Estirar(cargaEspecial.rectTransform);
        cargaEspecial.transform.SetSiblingIndex(0);
    }

    private Barra CrearBarra(Transform padre, bool izquierda)
    {
        var b = new Barra();
        RectTransform zona = UIRapida.Crear(izquierda ? "Jugador" : "Rival", padre);
        zona.anchorMin = new Vector2(izquierda ? 0f : 0.5f, 0f);
        zona.anchorMax = new Vector2(izquierda ? 0.5f : 1f, 1f);
        zona.offsetMin = new Vector2(izquierda ? 24 : 80, 20);
        zona.offsetMax = new Vector2(izquierda ? -80 : -24, -20);

        TextAnchor al = izquierda ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        b.nombre = UIRapida.Texto("Nombre", zona, "", 40, UIRapida.TextoClaro, al, FontStyle.Bold);
        Arriba(b.nombre.rectTransform, 56, 0);

        Image fondo = UIRapida.Panel("Fondo", zona, new Color(0, 0, 0, 0.6f), true);
        Arriba(fondo.rectTransform, 46, 62);
        b.colorRelleno = UIRapida.Panel("Vida", fondo.transform, Color.green, true);
        b.relleno = b.colorRelleno.rectTransform;
        b.relleno.anchorMin = Vector2.zero;
        b.relleno.anchorMax = Vector2.one;
        b.relleno.offsetMin = new Vector2(4, 4);
        b.relleno.offsetMax = new Vector2(-4, -4);
        if (!izquierda)
        {
            // La del rival se vacía hacia la derecha
            fondo.rectTransform.localScale = new Vector3(-1, 1, 1);
        }

        b.rondas = UIRapida.Texto("Rondas", zona, "", 36, new Color(1f, 0.85f, 0.3f), al);
        Arriba(b.rondas.rectTransform, 50, 114);
        b.danio = UIRapida.Texto("Daño", zona, "", 36, Color.white, izquierda ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, FontStyle.Bold);
        Arriba(b.danio.rectTransform, 50, 114);
        return b;
    }

    // ---------------------------------------------------------------- resultado
    private void ConstruirFin()
    {
        Image fondo = UIRapida.Panel("Fin", raiz, new Color(0.05f, 0.06f, 0.09f, 0.85f));
        pantallaFin = UIRapida.Estirar(fondo.rectTransform);
        UIRapida.Columna(pantallaFin, 30, 90).childAlignment = TextAnchor.MiddleCenter;
        textoFin = UIRapida.Texto("Resultado", pantallaFin, "", 72, UIRapida.TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIRapida.Alto(textoFin, 300);
        UIRapida.Boton("Revancha", pantallaFin, UIRapida.Azul, Revancha, 150, -1, 50);
        UIRapida.Boton("Elegir otros luchadores", pantallaFin, UIRapida.Gris, () =>
        {
            duelo.Detener();
            LimpiarPiso();
            PedirLuchador();
        }, 150, -1, 46);
        UIRapida.Boton("Menú principal", pantallaFin, UIRapida.Gris, Salir, 150, -1, 46);
    }
}
