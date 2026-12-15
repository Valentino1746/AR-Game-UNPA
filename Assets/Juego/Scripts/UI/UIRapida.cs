using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Crea piezas de interfaz (paneles, textos, botones, listas) desde código,
// para que el menú se arme solo con los personajes del catálogo.
// Los botones son de UI normal (Canvas), así que funcionan con el dedo en el teléfono.
public static class UIRapida
{
    public static Font Fuente;
    public static Sprite Redondeado;

    public static readonly Color Fondo = new Color(0.07f, 0.08f, 0.12f, 0.96f);
    public static readonly Color Barra = new Color(0.05f, 0.06f, 0.09f, 0.78f);
    public static readonly Color Azul = new Color(0.16f, 0.36f, 0.86f);
    public static readonly Color Gris = new Color(0.24f, 0.26f, 0.32f);
    public static readonly Color TextoClaro = new Color(0.95f, 0.96f, 0.98f);
    public static readonly Color TextoTenue = new Color(0.72f, 0.75f, 0.82f);

    public static RectTransform Crear(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.layer = 5;   // capa UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        return rt;
    }

    // Ocupa todo el padre (con márgenes opcionales)
    public static RectTransform Estirar(RectTransform rt, float izq = 0, float abajo = 0, float der = 0, float arriba = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(izq, abajo);
        rt.offsetMax = new Vector2(-der, -arriba);
        return rt;
    }

    public static Image Panel(string nombre, Transform padre, Color color, bool redondo = false)
    {
        RectTransform rt = Crear(nombre, padre);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (redondo && Redondeado != null)
        {
            img.sprite = Redondeado;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.35f;   // esquinas más redondas
        }
        return img;
    }

    public static Text Texto(string nombre, Transform padre, string contenido, int tamano,
        Color color, TextAnchor alineacion = TextAnchor.MiddleCenter, FontStyle estilo = FontStyle.Normal)
    {
        RectTransform rt = Crear(nombre, padre);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Fuente;
        t.text = contenido;
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.color = color;
        t.alignment = alineacion;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static Button Boton(string texto, Transform padre, Color color, UnityAction alPulsar,
        float alto = 120f, float ancho = -1f, int tamano = 42)
    {
        Image img = Panel("Boton " + texto, padre, color, true);
        var b = img.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.selectedColor = Color.white;
        b.colors = cb;
        b.onClick.AddListener(alPulsar);

        Text t = Texto("Texto", img.transform, texto, tamano, TextoClaro, TextAnchor.MiddleCenter, FontStyle.Bold);
        Estirar(t.rectTransform, 16, 6, 16, 6);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 20;
        t.resizeTextMaxSize = tamano;
        t.verticalOverflow = VerticalWrapMode.Truncate;

        var le = img.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = alto;
        le.minHeight = alto;
        if (ancho > 0f)
        {
            le.preferredWidth = ancho;
            le.minWidth = ancho;
        }
        return b;
    }

    public static VerticalLayoutGroup Columna(Transform obj, float espacio, int margen)
    {
        var v = obj.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = espacio;
        v.padding = new RectOffset(margen, margen, margen, margen);
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        v.childAlignment = TextAnchor.UpperCenter;
        return v;
    }

    public static LayoutElement Alto(Component c, float alto)
    {
        if (!c.gameObject.TryGetComponent(out LayoutElement le))
            le = c.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = alto;
        le.minHeight = alto;
        return le;
    }

    // Lista que se desliza con el dedo. Devuelve el contenedor donde van los botones.
    public static RectTransform Lista(string nombre, Transform padre, bool horizontal, float espacio)
    {
        RectTransform raiz = Crear(nombre, padre);
        var scroll = raiz.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30f;

        Image fondo = raiz.gameObject.AddComponent<Image>();
        fondo.color = new Color(0, 0, 0, 0);   // invisible, pero recibe el dedo para deslizar

        RectTransform vista = Estirar(Crear("Vista", raiz));
        vista.gameObject.AddComponent<RectMask2D>();

        RectTransform contenido = Crear("Contenido", vista);
        var ajuste = contenido.gameObject.AddComponent<ContentSizeFitter>();
        if (horizontal)
        {
            contenido.anchorMin = new Vector2(0, 0);
            contenido.anchorMax = new Vector2(0, 1);
            contenido.pivot = new Vector2(0, 0.5f);
            contenido.offsetMin = Vector2.zero;
            contenido.offsetMax = Vector2.zero;
            var h = contenido.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = espacio;
            h.padding = new RectOffset(24, 24, 12, 12);
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            ajuste.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        else
        {
            contenido.anchorMin = new Vector2(0, 1);
            contenido.anchorMax = new Vector2(1, 1);
            contenido.pivot = new Vector2(0.5f, 1);
            contenido.offsetMin = Vector2.zero;
            contenido.offsetMax = Vector2.zero;
            var v = contenido.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = espacio;
            v.padding = new RectOffset(0, 0, 8, 8);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        scroll.viewport = vista;
        scroll.content = contenido;
        return contenido;
    }

    public static void Vaciar(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
            Object.Destroy(t.GetChild(i).gameObject);
    }
}
