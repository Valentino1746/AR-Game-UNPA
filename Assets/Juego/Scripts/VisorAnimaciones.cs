using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Visor de prueba de la fase 1: eliges un personaje y reproduces sus animaciones con botones.
// La escena de prueba lo llena sola (Tools > UNPA Arena > 2 - Crear escena de prueba).
// Si la lista de animaciones viene vacía, la arma al iniciar con las animaciones del Animator.
// Funciona en la PC y en el teléfono. En la fase 2 se cambia por el menú definitivo.
public class VisorAnimaciones : MonoBehaviour
{
    [Serializable]
    public class Entrada
    {
        public string nombre;
        public Animator animador;
        public List<string> estados = new List<string>();
    }

    public List<Entrada> personajes = new List<Entrada>();

    [Tooltip("Segundos que tarda en mezclar una animación con la siguiente")]
    public float transicion = 0.15f;

    private const float AltoPantalla = 720f;
    private const float AltoBoton = 40f;

    private int elegido;
    private Vector2 desplazamiento;
    private string ultima = "";

    private void Start()
    {
        // Si no hay personajes asignados, buscar todos los Animator de la escena
        if (personajes.Count == 0)
        {
            foreach (Animator a in FindObjectsByType<Animator>(FindObjectsSortMode.None).OrderBy(x => x.transform.root.name))
                personajes.Add(new Entrada { nombre = a.transform.root.name, animador = a });
        }

        // Cada estado del Animator se llama igual que su animación, así que
        // si falta la lista, se arma con los nombres de las animaciones
        foreach (Entrada p in personajes)
        {
            if (p.estados.Count > 0 || p.animador == null || p.animador.runtimeAnimatorController == null)
                continue;
            p.estados = p.animador.runtimeAnimatorController.animationClips
                .Where(c => c != null)
                .Select(c => c.name)
                .Distinct()
                .OrderBy(n => n)
                .ToList();
        }
    }

    private void OnGUI()
    {
        // Escalar la interfaz para que se vea igual en la PC y en el teléfono
        float escala = Screen.height / AltoPantalla;
        GUI.matrix = Matrix4x4.Scale(new Vector3(escala, escala, 1f));
        GUI.skin.button.fontSize = 18;
        GUI.skin.label.fontSize = 18;

        GUILayout.BeginArea(new Rect(12f, 12f, 280f, AltoPantalla - 24f));

        if (personajes.Count == 0)
        {
            GUILayout.Label("No hay personajes en la escena.\nCorre Tools > UNPA Arena > 1 y luego 2.");
            GUILayout.EndArea();
            return;
        }

        GUILayout.Label("Personaje");
        for (int i = 0; i < personajes.Count; i++)
        {
            bool activo = GUILayout.Toggle(elegido == i, personajes[i].nombre, "Button", GUILayout.Height(AltoBoton));
            if (activo && elegido != i)
            {
                elegido = i;
                desplazamiento = Vector2.zero;
            }
        }

        GUILayout.Space(12f);
        Entrada p = personajes[elegido];
        GUILayout.Label("Animaciones (" + p.estados.Count + ")");
        if (ultima.Length > 0)
            GUILayout.Label(ultima);

        if (p.animador == null)
        {
            GUILayout.Label("Este personaje no tiene Animator.");
        }
        else if (p.estados.Count == 0)
        {
            GUILayout.Label("Sin animaciones. Revisa que haya\nFBX en Juego/Animaciones/Mixamo\ny vuelve a correr el menú 1.");
        }
        else
        {
            // Alto fijo para la lista: sin él, la lista puede quedar con alto 0 y no verse
            float usado = 12f + 30f + personajes.Count * (AltoBoton + 4f) + 12f + 30f + (ultima.Length > 0 ? 30f : 0f);
            float altoLista = Mathf.Max(AltoBoton * 3f, AltoPantalla - 24f - usado - 10f);
            desplazamiento = GUILayout.BeginScrollView(desplazamiento, GUILayout.Height(altoLista));
            foreach (string estado in p.estados)
            {
                if (GUILayout.Button(estado, GUILayout.Height(AltoBoton)))
                    Reproducir(p, estado);
            }
            GUILayout.EndScrollView();
        }

        GUILayout.EndArea();
    }

    // Pública para usarla también desde botones de UI
    public void Reproducir(Entrada p, string estado)
    {
        if (p.animador == null)
            return;
        p.animador.CrossFadeInFixedTime(estado, transicion);
        ultima = p.nombre + ": " + estado;
    }
}