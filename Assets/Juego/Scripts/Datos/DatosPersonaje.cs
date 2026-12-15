using System;
using System.Collections.Generic;
using UnityEngine;

// Ficha de un personaje: lo que muestra el menú y qué animaciones tienen botón.
// Las crea solo el menú Tools > UNPA Arena > 3. Después puedes editarlas a mano
// (descripción, foto, orden y texto de los botones).
[CreateAssetMenu(menuName = "UNPA Arena/Datos de personaje", fileName = "NuevoPersonaje")]
public class DatosPersonaje : ScriptableObject
{
    [Serializable]
    public class Animacion
    {
        [Tooltip("Texto del botón")]
        public string etiqueta;

        [Tooltip("Nombre del estado en el Animator (igual que el archivo de la animación)")]
        public string estado;
    }

    public string nombre;

    [TextArea(2, 4)]
    public string descripcion;

    [Tooltip("Foto para la tarjeta del menú (opcional)")]
    public Sprite foto;

    [Tooltip("Prefab de Juego/Generado/Prefabs")]
    public GameObject prefab;

    [Tooltip("Alto del modelo dentro del prefab, en metros. Lo mide el menú 3")]
    public float alturaModelo = 1.8f;

    [Tooltip("Nombre de su imagen en la biblioteca de marcadores (modo tarjetas)")]
    public string nombreMarcador;

    [Tooltip("Color de su tarjeta en el menú")]
    public Color color = new Color(0.16f, 0.36f, 0.86f);

    [Tooltip("Botones de animación, en este orden")]
    public List<Animacion> animaciones = new List<Animacion>();
}
