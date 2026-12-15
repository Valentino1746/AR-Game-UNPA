using System;
using System.Collections;
using System.Linq;
using UnityEngine;

// Fase 3 de UNPA Arena: la pelea. Dos luchadores frente a frente, el jugador contra la IA.
//   Golpe, Patada y Especial quitan vida cuando la animación llega al "momento del impacto".
//   Bloquear reduce mucho el daño y evita el aturdimiento.
//   Quien recibe un golpe sin bloquear se aturde (RecibirGolpe) y pierde su ataque en curso.
//   Vida en 0 = K.O. (Caer) y el otro celebra (Victoria). Gana el duelo quien gane 2 rondas.
public class Duelo : MonoBehaviour
{
    public enum Accion { Golpe, Patada, Especial, Bloquear }
    public enum Dificultad { Facil, Normal, Dificil }
    public enum Estado { Libre, Atacando, Bloqueando, Aturdido, Caido, Celebrando }

    [Serializable]
    public class Ataque
    {
        public string estado;        // animación
        public float danio;
        [UnityEngine.Range(0, 1)] public float impacto;    // en qué parte de la animación pega
        [UnityEngine.Range(0, 1)] public float siBloquea;  // parte del daño que pasa si el rival bloquea
    }

    public class Luchador
    {
        public DatosPersonaje datos;
        public GameObject objeto;
        public Animator animador;
        public bool esJugador;
        public float vida;
        public int victorias;
        public Estado estado;
        public float finEstado;
        public Ataque ataque;
        public float momentoImpacto;
        public bool impactoHecho;
        public float especialListo;   // Time.time desde el que puede usar el Especial
        public Vector3 mirar;         // hacia dónde debe mirar, dentro de la arena

        public bool Tiene(string e) => animador != null && animador.HasState(0, Animator.StringToHash(e));
    }

    [Header("Ataques")]
    public Ataque golpe = new Ataque { estado = "Golpe", danio = 8, impacto = 0.40f, siBloquea = 0.15f };
    public Ataque patada = new Ataque { estado = "Patada", danio = 12, impacto = 0.45f, siBloquea = 0.15f };
    public Ataque especial = new Ataque { estado = "GolpeFuerte", danio = 22, impacto = 0.50f, siBloquea = 0.50f };

    [Header("Reglas")]
    public float vidaMaxima = 100f;
    public float segundosPorRonda = 60f;
    public int rondasParaGanar = 2;
    public float esperaEspecial = 6f;
    [Tooltip("Distancia entre los luchadores, en metros a tamaño real")]
    public float separacion = 1.1f;

    public Luchador Jugador { get; private set; }
    public Luchador Rival { get; private set; }
    public int Ronda { get; private set; }
    public float TiempoRestante { get; private set; }
    public bool Peleando { get; private set; }

    // Avisos para la interfaz
    public Action<string, float> AlMensaje;            // texto grande y cuánto dura
    public Action<Luchador, float, bool> AlRecibirGolpe; // quién, cuánto daño, si bloqueó
    public Action<bool> AlTerminar;                      // true = ganó el jugador

    private Dificultad dificultad;
    private float frente = 180f;
    private float proximaDecision;
    private bool iaReacciono;
    private Coroutine rutina;
    private Material matSombra, matAnillo;
    private Transform marcoArena;

    // ================================================================ preparar
    public void Configurar(DatosPersonaje jugador, DatosPersonaje rival, Dificultad dif, float frenteModelo,
        Material sombra, Material anillo)
    {
        Detener();
        Jugador = new Luchador { datos = jugador, esJugador = true, vida = vidaMaxima };
        Rival = new Luchador { datos = rival, vida = vidaMaxima };
        dificultad = dif;
        frente = frenteModelo;
        matSombra = sombra;
        matAnillo = anillo;
    }

    // La llama ColocadorPiso al tocar la mesa: crea la arena con los dos luchadores
    public GameObject CrearArena(Transform escenario)
    {
        var raiz = new GameObject("Arena");
        raiz.transform.SetParent(escenario, false);
        // Marco interno donde -Z siempre apunta hacia el teléfono
        var marco = new GameObject("Marco").transform;
        marco.SetParent(raiz.transform, false);
        marco.localRotation = Quaternion.Euler(0f, 180f - frente, 0f);
        marcoArena = marco;

        Marca("Anillo", marco, Vector3.zero, separacion * 2.4f, matAnillo);
        PonerLuchador(Jugador, marco, -1);
        PonerLuchador(Rival, marco, 1);
        return raiz;
    }

    private void PonerLuchador(Luchador l, Transform marco, int lado)
    {
        l.objeto = FabricaPersonajes.Crear(l.datos, marco, 1.75f);
        l.objeto.transform.localPosition = new Vector3(lado * separacion / 2f, 0f, 0f);
        // Se miran entre sí, un poco girados hacia el teléfono para verles la cara
        l.objeto.transform.localRotation = FabricaPersonajes.MirarHacia(new Vector3(-lado, 0f, -0.35f), frente);
        l.mirar = new Vector3(-lado, 0f, -0.35f);
        FabricaPersonajes.Orientar(l.objeto, marco.TransformDirection(l.mirar));
        l.animador = l.objeto.GetComponentInChildren<Animator>();
        Marca("Sombra", marco, l.objeto.transform.localPosition, 0.95f, matSombra);
    }

    private static void Marca(string nombre, Transform padre, Vector3 pos, float tam, Material mat)
    {
        if (mat == null)
            return;
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = nombre;
        Destroy(q.GetComponent<Collider>());
        var r = q.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        q.transform.SetParent(padre, false);
        q.transform.localPosition = pos + Vector3.up * 0.003f;
        q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        q.transform.localScale = Vector3.one * tam;
    }

    // ================================================================ rondas
    public void Comenzar()
    {
        Detener();
        Jugador.victorias = Rival.victorias = 0;
        Ronda = 0;
        rutina = StartCoroutine(NuevaRonda());
    }

    public void Detener()
    {
        if (rutina != null)
            StopCoroutine(rutina);
        rutina = null;
        Peleando = false;
    }

    private IEnumerator NuevaRonda()
    {
        Peleando = false;
        Ronda++;
        foreach (Luchador l in new[] { Jugador, Rival })
        {
            if (l.estado == Estado.Caido && l.Tiene("Levantarse"))
            {
                Animar(l, "Levantarse");
                yield return new WaitForSeconds(Duracion(l, "Levantarse") * 0.9f);
            }
        }
        foreach (Luchador l in new[] { Jugador, Rival })
        {
            l.vida = vidaMaxima;
            l.estado = Estado.Libre;
            l.ataque = null;
            l.especialListo = Time.time + esperaEspecial;
            Animar(l, Guardia(l));
        }
        TiempoRestante = segundosPorRonda;

        AlMensaje?.Invoke("Ronda " + Ronda, 1.1f);
        SonidosDuelo.Tocar(SonidosDuelo.Campana);
        yield return new WaitForSeconds(0.3f);
        // Ya animados en guardia: que se miren de frente
        foreach (Luchador l in new[] { Jugador, Rival })
        {
            if (marcoArena != null)
                FabricaPersonajes.Orientar(l.objeto, marcoArena.TransformDirection(l.mirar));
        }
        yield return new WaitForSeconds(0.9f);
        for (int i = 3; i >= 1; i--)
        {
            AlMensaje?.Invoke(i.ToString(), 0.6f);
            yield return new WaitForSeconds(0.65f);
        }
        AlMensaje?.Invoke("¡A pelear!", 0.8f);
        SonidosDuelo.Tocar(SonidosDuelo.Campana);
        proximaDecision = Time.time + 1f;
        Peleando = true;
        rutina = null;
    }

    private IEnumerator TerminarRonda(Luchador ganador, string titulo)
    {
        Peleando = false;
        AlMensaje?.Invoke(titulo, 1.6f);
        yield return new WaitForSeconds(0.9f);

        if (ganador != null)
        {
            ganador.victorias++;
            ganador.estado = Estado.Celebrando;
            Animar(ganador, ganador.Tiene("Victoria") ? "Victoria" : Guardia(ganador));
        }
        yield return new WaitForSeconds(2.2f);

        if (ganador != null && ganador.victorias >= rondasParaGanar)
        {
            AlMensaje?.Invoke(ganador.esJugador ? "¡Ganaste el duelo!" : "Perdiste el duelo", 2f);
            yield return new WaitForSeconds(1.5f);
            rutina = null;
            AlTerminar?.Invoke(ganador.esJugador);
            yield break;
        }
        rutina = StartCoroutine(NuevaRonda());
    }

    // ================================================================ acciones
    public bool PuedeActuar(Luchador l) => Peleando && l != null && l.estado == Estado.Libre;

    public float EsperaEspecial(Luchador l) => l == null ? 0f : Mathf.Max(0f, l.especialListo - Time.time);

    // Botones del jugador
    public void AccionJugador(Accion a) => Hacer(Jugador, a);

    private void Hacer(Luchador l, Accion a)
    {
        if (!PuedeActuar(l))
            return;
        switch (a)
        {
            case Accion.Golpe: Atacar(l, golpe); break;
            case Accion.Patada: Atacar(l, patada); break;
            case Accion.Especial:
                if (EsperaEspecial(l) > 0f)
                    return;
                l.especialListo = Time.time + esperaEspecial;
                // El héroe usa su ataque con sables si lo tiene
                Ataque e = especial;
                if (l.Tiene("Especial_Attack"))
                    e = new Ataque { estado = "Especial_Attack", danio = especial.danio, impacto = especial.impacto, siBloquea = especial.siBloquea };
                Atacar(l, e);
                break;
            case Accion.Bloquear:
                l.estado = Estado.Bloqueando;
                l.finEstado = Time.time + Mathf.Clamp(Duracion(l, "Bloqueo") * 0.8f, 0.5f, 1.0f);
                Animar(l, "Bloqueo");
                break;
        }
    }

    private void Atacar(Luchador l, Ataque a)
    {
        if (!l.Tiene(a.estado))
            a = golpe;
        float dur = Duracion(l, a.estado);
        l.estado = Estado.Atacando;
        l.ataque = a;
        l.impactoHecho = false;
        l.momentoImpacto = Time.time + dur * a.impacto;
        l.finEstado = Time.time + dur * 0.85f;
        Animar(l, a.estado);
        if (l.esJugador)
            iaReacciono = false;
    }

    private void Resolver(Luchador atacante, Luchador defensor)
    {
        atacante.impactoHecho = true;
        if (defensor.estado == Estado.Caido || defensor.estado == Estado.Celebrando)
            return;

        bool bloqueo = defensor.estado == Estado.Bloqueando;
        float danio = atacante.ataque.danio * (bloqueo ? atacante.ataque.siBloquea : 1f);
        defensor.vida = Mathf.Max(0f, defensor.vida - danio);
        AlRecibirGolpe?.Invoke(defensor, danio, bloqueo);
        SonidosDuelo.Tocar(bloqueo ? SonidosDuelo.Bloqueo : SonidosDuelo.Golpe);

        if (defensor.vida <= 0f)
        {
            defensor.estado = Estado.Caido;
            Animar(defensor, defensor.Tiene("Caer") ? "Caer" : "RecibirGolpe");
            SonidosDuelo.Tocar(SonidosDuelo.KO);
            rutina = StartCoroutine(TerminarRonda(atacante, "¡K.O.!"));
            return;
        }
        if (!bloqueo)
        {
            // Aturdido: pierde su ataque si todavía no había pegado
            defensor.estado = Estado.Aturdido;
            defensor.ataque = null;
            defensor.finEstado = Time.time + Mathf.Clamp(Duracion(defensor, "RecibirGolpe") * 0.7f, 0.35f, 0.8f);
            Animar(defensor, "RecibirGolpe");
        }
    }

    // ================================================================ cada cuadro
    private void Update()
    {
        if (!Peleando || Jugador == null || Rival == null)
            return;

        TiempoRestante -= Time.deltaTime;
        foreach (Luchador l in new[] { Jugador, Rival })
        {
            Luchador otro = l == Jugador ? Rival : Jugador;
            if (l.estado == Estado.Atacando && !l.impactoHecho && Time.time >= l.momentoImpacto)
            {
                Resolver(l, otro);
                if (!Peleando)
                    return;
            }
            if ((l.estado == Estado.Atacando || l.estado == Estado.Bloqueando || l.estado == Estado.Aturdido) &&
                Time.time >= l.finEstado)
            {
                l.estado = Estado.Libre;
                Animar(l, Guardia(l));
            }
        }

        PensarIA();

        if (TiempoRestante <= 0f)
        {
            TiempoRestante = 0f;
            Luchador ganador = Jugador.vida > Rival.vida ? Jugador : Rival.vida > Jugador.vida ? Rival : null;
            rutina = StartCoroutine(TerminarRonda(ganador, ganador == null ? "¡Empate!" : "¡Tiempo!"));
        }
    }

    // ================================================================ inteligencia del rival
    private void PensarIA()
    {
        Luchador ia = Rival, j = Jugador;
        float pBloqueo, minEspera, maxEspera;
        switch (dificultad)
        {
            case Dificultad.Facil: pBloqueo = 0.20f; minEspera = 1.3f; maxEspera = 2.0f; break;
            case Dificultad.Dificil: pBloqueo = 0.70f; minEspera = 0.45f; maxEspera = 0.9f; break;
            default: pBloqueo = 0.45f; minEspera = 0.8f; maxEspera = 1.4f; break;
        }

        if (ia.estado != Estado.Libre)
            return;

        // Reaccionar cuando el jugador empieza un ataque
        if (j.estado == Estado.Atacando && !j.impactoHecho && !iaReacciono)
        {
            iaReacciono = true;
            if (UnityEngine.Random.value < pBloqueo)
            {
                Hacer(ia, Accion.Bloquear);
                return;
            }
        }

        if (Time.time < proximaDecision)
            return;
        proximaDecision = Time.time + UnityEngine.Random.Range(minEspera, maxEspera);

        float r = UnityEngine.Random.value;
        if (EsperaEspecial(ia) <= 0f && r < 0.25f) Hacer(ia, Accion.Especial);
        else if (r < 0.60f) Hacer(ia, Accion.Golpe);
        else if (r < 0.92f) Hacer(ia, Accion.Patada);
        else Hacer(ia, Accion.Bloquear);
    }

    // ================================================================ utilidades
    private static string Guardia(Luchador l) => l.Tiene("PeleaIdle") ? "PeleaIdle" : "Idle";

    private static void Animar(Luchador l, string estado)
    {
        if (!l.Tiene(estado))
            return;
        int hash = Animator.StringToHash(estado);
        // Si ya está en esa animación (dos golpes seguidos), la reinicia desde el principio
        if (l.animador.GetCurrentAnimatorStateInfo(0).shortNameHash == hash && !l.animador.IsInTransition(0))
            l.animador.Play(hash, 0, 0f);
        else
            l.animador.CrossFadeInFixedTime(hash, 0.1f);
    }

    private static float Duracion(Luchador l, string estado)
    {
        if (l.animador == null || l.animador.runtimeAnimatorController == null)
            return 1f;
        AnimationClip c = l.animador.runtimeAnimatorController.animationClips.FirstOrDefault(x => x != null && x.name == estado);
        return c != null ? Mathf.Max(0.2f, c.length) : 1f;
    }
}
