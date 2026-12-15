using UnityEngine;

// Sonidos cortos hechos con código (no necesitan archivos de audio).
public static class SonidosDuelo
{
    private const int Frecuencia = 22050;
    private static AudioSource fuente;
    private static AudioClip golpe, bloqueo, ko, campana;

    public static AudioClip Golpe => golpe ? golpe : golpe = Crear("Golpe", 0.16f, (t, r) =>
        (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 28f) * 0.9f + Mathf.Sin(2 * Mathf.PI * 90f * t) * Mathf.Exp(-t * 18f) * 0.7f);

    public static AudioClip Bloqueo => bloqueo ? bloqueo : bloqueo = Crear("Bloqueo", 0.18f, (t, r) =>
        (Mathf.Sin(2 * Mathf.PI * 820f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 1230f * t) * 0.3f) * Mathf.Exp(-t * 22f));

    public static AudioClip KO => ko ? ko : ko = Crear("KO", 0.7f, (t, r) =>
        Mathf.Sin(2 * Mathf.PI * (220f - 150f * t) * t) * Mathf.Exp(-t * 3f) * 0.8f);

    public static AudioClip Campana => campana ? campana : campana = Crear("Campana", 0.9f, (t, r) =>
        (Mathf.Sin(2 * Mathf.PI * 1180f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 2360f * t) * 0.2f) * Mathf.Exp(-t * 4f));

    public static void Tocar(AudioClip clip, float volumen = 0.8f)
    {
        if (fuente == null)
        {
            var go = new GameObject("Sonidos del duelo");
            Object.DontDestroyOnLoad(go);
            fuente = go.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
        }
        fuente.PlayOneShot(clip, volumen);
    }

    private static AudioClip Crear(string nombre, float segundos, System.Func<float, System.Random, float> onda)
    {
        int n = Mathf.CeilToInt(segundos * Frecuencia);
        var datos = new float[n];
        var r = new System.Random(7);
        for (int i = 0; i < n; i++)
            datos[i] = Mathf.Clamp(onda(i / (float)Frecuencia, r), -1f, 1f);
        AudioClip c = AudioClip.Create(nombre, n, 1, Frecuencia, false);
        c.SetData(datos, 0);
        return c;
    }
}
