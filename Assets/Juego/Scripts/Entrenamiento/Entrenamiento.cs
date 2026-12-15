using System;
using System.Collections;
using System.Linq;
using UnityEngine;

// Fase 4 de UNPA Arena: entrenamiento físico contra un costal.
//   Golpe libre: 30 s para pegarle lo más fuerte y seguido que puedas.
//   Reto de reflejos: el juego pide GOLPE o PATADA y tienes poco tiempo para hacerlo.
// Los gestos llegan de DetectorGestos (moviendo el teléfono) o de los botones de prueba.
public class Entrenamiento : MonoBehaviour
{
    public enum Modo { Libre, Reflejos }

    [Header("Tiempos")]
    public float segundosLibre = 30f;
    public float segundosReflejos = 45f;
    [Tooltip("Tiempo para responder al inicio del reto; se acorta hasta 'ventanaMinima'")]
    public float ventanaInicial = 1.8f;
    public float ventanaMinima = 1.0f;

    [Header("Posición (metros a tamaño real)")]
    public float xPersonaje = -0.45f;
    public float xCostal = 0.32f;

    public Modo ModoActual { get; private set; }
    public int Puntos { get; private set; }
    public int Combo { get; private set; }
    public int MejorCombo { get; private set; }
    public int Aciertos { get; private set; }
    public float TiempoRestante { get; private set; }
    public bool Jugando { get; private set; }
    public DetectorGestos.Gesto Pedido { get; private set; }   // modo reflejos
    public float FraccionPedido => Pedido == DetectorGestos.Gesto.Ninguno ? 0f : Mathf.Clamp01((finPedido - Time.time) / ventanaActual);

    public Action<string, float, Color> AlMensaje;
    public Action<int> AlPuntos;      // puntos ganados en ese golpe
    public Action AlTerminar;

    private DatosPersonaje datos;
    private float frente = 180f;
    private Material matSombra;
    private GameObject personaje;
    private Animator animador;
    private Transform marco, pivoteCostal, costal;
    private Vector3 mirar = Vector3.right;

    private float ocupadoHasta, momentoImpacto = -1f, fuerzaPendiente;
    private DetectorGestos.Gesto gestoPendiente;
    private float ultimoImpacto = -10f;
    private float anguloCostal, velocidadCostal;
    private float finPedido, proximoPedido, inicioPedido, ventanaActual;
    private Coroutine rutina;

    // ================================================================ preparar
    public void Configurar(DatosPersonaje d, Modo m, float frenteModelo, Material sombra)
    {
        Detener();
        datos = d;
        ModoActual = m;
        frente = frenteModelo;
        matSombra = sombra;
    }

    // La llama ColocadorPiso al tocar la mesa
    public GameObject CrearArena(Transform escenario)
    {
        var raiz = new GameObject("Gimnasio");
        raiz.transform.SetParent(escenario, false);
        marco = new GameObject("Marco").transform;
        marco.SetParent(raiz.transform, false);
        marco.localRotation = Quaternion.Euler(0f, 180f - frente, 0f);

        personaje = FabricaPersonajes.Crear(datos, marco, 1.75f);
        personaje.transform.localPosition = new Vector3(xPersonaje, 0f, 0f);
        mirar = new Vector3(1f, 0f, -0.3f);
        personaje.transform.localRotation = FabricaPersonajes.MirarHacia(mirar, frente);
        FabricaPersonajes.Orientar(personaje, marco.TransformDirection(mirar));
        animador = personaje.GetComponentInChildren<Animator>();
        Marca("Sombra", new Vector3(xPersonaje, 0f, 0f), 0.95f);

        CrearCostal();
        Marca("Sombra costal", new Vector3(xCostal, 0f, 0f), 0.8f);
        return raiz;
    }

    private void CrearCostal()
    {
        // Mismo shader que los personajes, para que se vea igual de iluminado
        Shader shader = Shader.Find("Juego/ColorLuz");
        if (shader == null)
        {
            Renderer r = personaje.GetComponentInChildren<Renderer>();
            shader = r != null && r.sharedMaterial != null ? r.sharedMaterial.shader : Shader.Find("Universal Render Pipeline/Unlit");
        }
        Material Mat(Color c)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", c);
            return m;
        }
        Material rojo = Mat(new Color(0.75f, 0.12f, 0.12f));
        Material negro = Mat(new Color(0.10f, 0.10f, 0.11f));
        Material gris = Mat(new Color(0.55f, 0.56f, 0.58f));

        costal = new GameObject("Costal").transform;
        costal.SetParent(marco, false);
        costal.localPosition = new Vector3(xCostal, 0f, 0f);
        Pieza(PrimitiveType.Cylinder, costal, new Vector3(0, 0.04f, 0), new Vector3(0.50f, 0.04f, 0.50f), negro);

        // El costal se mece desde la base
        pivoteCostal = new GameObject("Pivote").transform;
        pivoteCostal.SetParent(costal, false);
        pivoteCostal.localPosition = new Vector3(0, 0.08f, 0);
        Pieza(PrimitiveType.Cylinder, pivoteCostal, new Vector3(0, 0.32f, 0), new Vector3(0.07f, 0.32f, 0.07f), gris);
        Pieza(PrimitiveType.Cylinder, pivoteCostal, new Vector3(0, 1.07f, 0), new Vector3(0.36f, 0.42f, 0.36f), rojo);
        Pieza(PrimitiveType.Cylinder, pivoteCostal, new Vector3(0, 1.48f, 0), new Vector3(0.37f, 0.03f, 0.37f), negro);
        Pieza(PrimitiveType.Cylinder, pivoteCostal, new Vector3(0, 0.66f, 0), new Vector3(0.37f, 0.03f, 0.37f), negro);
        Pieza(PrimitiveType.Cylinder, pivoteCostal, new Vector3(0, 1.07f, 0), new Vector3(0.365f, 0.05f, 0.365f), negro);
    }

    private static void Pieza(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void Marca(string nombre, Vector3 pos, float tam)
    {
        if (matSombra == null)
            return;
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = nombre;
        Destroy(q.GetComponent<Collider>());
        q.GetComponent<MeshRenderer>().sharedMaterial = matSombra;
        q.transform.SetParent(marco, false);
        q.transform.localPosition = pos + Vector3.up * 0.003f;
        q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        q.transform.localScale = Vector3.one * tam;
    }

    // ================================================================ partida
    public void Comenzar()
    {
        Detener();
        rutina = StartCoroutine(CuentaRegresiva());
    }

    public void Detener()
    {
        if (rutina != null)
            StopCoroutine(rutina);
        rutina = null;
        Jugando = false;
        Pedido = DetectorGestos.Gesto.Ninguno;
    }

    private IEnumerator CuentaRegresiva()
    {
        Puntos = Combo = MejorCombo = Aciertos = 0;
        TiempoRestante = ModoActual == Modo.Libre ? segundosLibre : segundosReflejos;
        Pedido = DetectorGestos.Gesto.Ninguno;
        Animar(Guardia());
        yield return new WaitForSeconds(0.3f);
        if (marco != null)
            FabricaPersonajes.Orientar(personaje, marco.TransformDirection(mirar));

        AlMensaje?.Invoke(ModoActual == Modo.Libre ? "¡Golpe libre!" : "Reto de reflejos", 1.2f, Color.white);
        yield return new WaitForSeconds(1.3f);
        for (int i = 3; i >= 1; i--)
        {
            AlMensaje?.Invoke(i.ToString(), 0.6f, Color.white);
            yield return new WaitForSeconds(0.65f);
        }
        AlMensaje?.Invoke("¡Ya!", 0.6f, Color.white);
        SonidosDuelo.Tocar(SonidosDuelo.Campana);
        proximoPedido = Time.time + 0.8f;
        Jugando = true;
        rutina = null;
    }

    private void Terminar()
    {
        Jugando = false;
        Pedido = DetectorGestos.Gesto.Ninguno;
        SonidosDuelo.Tocar(SonidosDuelo.Campana);
        AlMensaje?.Invoke("¡Tiempo!", 1.5f, Color.white);
        if (Tiene("Victoria"))
            Animar("Victoria");
        AlTerminar?.Invoke();
    }

    // ================================================================ gestos
    public void Gesto(DetectorGestos.Gesto g, float fuerza)
    {
        if (!Jugando || g == DetectorGestos.Gesto.Ninguno || Time.time < ocupadoHasta)
            return;

        string estado = g == DetectorGestos.Gesto.Golpe ? "Golpe" : "Patada";
        float dur = Duracion(estado);
        Animar(estado);
        ocupadoHasta = Time.time + dur * 0.55f;   // se puede encadenar antes de que acabe
        momentoImpacto = Time.time + dur * (g == DetectorGestos.Gesto.Golpe ? 0.40f : 0.45f);
        gestoPendiente = g;
        fuerzaPendiente = Mathf.Clamp(fuerza, 1f, 3f);

        if (ModoActual == Modo.Reflejos)
            Responder(g);
    }

    private void Responder(DetectorGestos.Gesto g)
    {
        if (Pedido == DetectorGestos.Gesto.Ninguno)
            return;   // en reflejos, pegar sin que te lo pidan no suma (pero tampoco resta)
        if (g == Pedido)
        {
            float reaccion = Time.time - inicioPedido;
            Combo++;
            MejorCombo = Mathf.Max(MejorCombo, Combo);
            Aciertos++;
            int pts = Mathf.RoundToInt((100 + 100 * Mathf.Clamp01(1f - reaccion / ventanaActual)) * (1f + Combo * 0.1f));
            Puntos += pts;
            AlPuntos?.Invoke(pts);
            AlMensaje?.Invoke(reaccion < 0.6f ? "¡Perfecto!" : "¡Bien!", 0.5f, new Color(0.5f, 1f, 0.6f));
        }
        else
        {
            Combo = 0;
            AlMensaje?.Invoke("¡Ese no!", 0.6f, new Color(1f, 0.5f, 0.4f));
        }
        Pedido = DetectorGestos.Gesto.Ninguno;
        proximoPedido = Time.time + UnityEngine.Random.Range(0.6f, 1.2f);
    }

    // ================================================================ cada cuadro
    private void Update()
    {
        MecerCostal();
        if (!Jugando)
            return;

        // Impacto en el costal
        if (momentoImpacto > 0f && Time.time >= momentoImpacto)
        {
            momentoImpacto = -1f;
            velocidadCostal += (gestoPendiente == DetectorGestos.Gesto.Patada ? 260f : 180f) * (0.6f + 0.4f * fuerzaPendiente);
            SonidosDuelo.Tocar(SonidosDuelo.Golpe, 0.6f + 0.15f * fuerzaPendiente);
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
            if (ModoActual == Modo.Libre)
            {
                Combo = Time.time - ultimoImpacto < 1.5f ? Combo + 1 : 1;
                MejorCombo = Mathf.Max(MejorCombo, Combo);
                Aciertos++;
                float tipo = gestoPendiente == DetectorGestos.Gesto.Patada ? 1.5f : 1f;
                int pts = Mathf.RoundToInt(10f * fuerzaPendiente * tipo * (1f + Combo * 0.1f));
                Puntos += pts;
                AlPuntos?.Invoke(pts);
            }
            ultimoImpacto = Time.time;
        }

        // Volver a guardia
        if (ocupadoHasta > 0f && Time.time >= ocupadoHasta + 0.2f && momentoImpacto < 0f)
        {
            ocupadoHasta = 0f;
            Animar(Guardia());
        }

        if (ModoActual == Modo.Reflejos)
            Reflejos();

        TiempoRestante -= Time.deltaTime;
        if (TiempoRestante <= 0f)
        {
            TiempoRestante = 0f;
            Terminar();
        }
    }

    private void Reflejos()
    {
        if (Pedido == DetectorGestos.Gesto.Ninguno)
        {
            if (Time.time < proximoPedido)
                return;
            // Cada vez hay menos tiempo para responder
            float avance = 1f - TiempoRestante / segundosReflejos;
            ventanaActual = Mathf.Lerp(ventanaInicial, ventanaMinima, avance);
            Pedido = UnityEngine.Random.value < 0.5f ? DetectorGestos.Gesto.Golpe : DetectorGestos.Gesto.Patada;
            inicioPedido = Time.time;
            finPedido = Time.time + ventanaActual;
            return;
        }
        if (Time.time > finPedido)
        {
            Combo = 0;
            Pedido = DetectorGestos.Gesto.Ninguno;
            AlMensaje?.Invoke("¡Tarde!", 0.6f, new Color(1f, 0.5f, 0.4f));
            proximoPedido = Time.time + UnityEngine.Random.Range(0.6f, 1.0f);
        }
    }

    // Resorte: el costal se inclina alejándose del personaje y regresa
    private void MecerCostal()
    {
        if (pivoteCostal == null)
            return;
        float dt = Time.deltaTime;
        velocidadCostal += (-90f * anguloCostal - 5f * velocidadCostal) * dt;
        anguloCostal = Mathf.Clamp(anguloCostal + velocidadCostal * dt, -25f, 25f);
        pivoteCostal.localRotation = Quaternion.Euler(0f, 0f, -anguloCostal);
    }

    // ================================================================ utilidades
    private bool Tiene(string e) => animador != null && animador.HasState(0, Animator.StringToHash(e));

    private string Guardia() => Tiene("PeleaIdle") ? "PeleaIdle" : "Idle";

    private void Animar(string estado)
    {
        if (!Tiene(estado))
            return;
        int hash = Animator.StringToHash(estado);
        if (animador.GetCurrentAnimatorStateInfo(0).shortNameHash == hash && !animador.IsInTransition(0))
            animador.Play(hash, 0, 0f);
        else
            animador.CrossFadeInFixedTime(hash, 0.08f);
    }

    private float Duracion(string estado)
    {
        if (animador == null || animador.runtimeAnimatorController == null)
            return 0.8f;
        AnimationClip c = animador.runtimeAnimatorController.animationClips.FirstOrDefault(x => x != null && x.name == estado);
        return c != null ? Mathf.Max(0.2f, c.length) : 0.8f;
    }
}
