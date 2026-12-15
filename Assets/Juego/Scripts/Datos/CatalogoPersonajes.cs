using System.Collections.Generic;
using UnityEngine;

// Lista de personajes del juego y ajustes generales de AR.
[CreateAssetMenu(menuName = "UNPA Arena/Catálogo de personajes", fileName = "Catalogo")]
public class CatalogoPersonajes : ScriptableObject
{
    public List<DatosPersonaje> personajes = new List<DatosPersonaje>();

    [Header("Modo piso (sin marcadores)")]
    [Tooltip("Alto del personaje al colocarlo, en metros. 0.5 queda bien sobre una mesa")]
    public float alturaEnPiso = 0.5f;

    [Tooltip("Lo más chico que se puede hacer con dos dedos, en metros")]
    public float alturaMinima = 0.1f;

    [Tooltip("Lo más grande que se puede hacer con dos dedos, en metros (1.8 = tamaño real)")]
    public float alturaMaxima = 2f;

    [Header("Modo tarjetas (con marcadores)")]
    [Tooltip("Alto del personaje sobre su tarjeta, en metros")]
    public float alturaEnTarjeta = 0.12f;

    [Tooltip("Ancho real de la tarjeta impresa, en metros. Se usa al crear la biblioteca de marcadores")]
    public float anchoTarjetaImpresa = 0.09f;

    [Header("Orientación")]
    [Tooltip("Hacia dónde mira el modelo sin girar: 180 = hacia -Z. Si los personajes salen de espaldas, prueba 0")]
    public float frenteModelo = 180f;
}
