using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using Acelerometro = UnityEngine.InputSystem.Accelerometer;
using Giroscopio = UnityEngine.InputSystem.Gyroscope;
#endif

// Convierte el movimiento del teléfono en gestos de pelea:
//   Empujón rápido (acelerómetro)  -> Golpe
//   Giro rápido de muñeca (giroscopio) -> Patada
// Espera unas centésimas después de pasar el umbral para quedarse con el pico del movimiento
// y decidir cuál de los dos sensores se movió más.
public class DetectorGestos
{
    public enum Gesto { Ninguno, Golpe, Patada }

    [Tooltip("Multiplica los umbrales: 0.75 = suave, 1 = normal, 1.35 = fuerte")]
    public float sensibilidad = 1f;

    public float umbralEmpujon = 1.3f;   // en g (1 g = la gravedad)
    public float umbralGiro = 6.0f;      // en radianes por segundo (≈ 340° por segundo)
    public float ventana = 0.10f;        // segundos para medir el pico
    public float descanso = 0.40f;       // segundos mínimos entre gestos

    public bool HaySensores { get; private set; }
    public float Intensidad { get; private set; }   // 0 = quieto, 1 = justo en el umbral (para la barra)

    private Vector3 gravedad;
    private bool primera = true;
    private float inicioVentana = -1f, picoEmpujon, picoGiro;
    private float libreDesde;

    public void Activar()
    {
        primera = true;
        inicioVentana = -1f;
        libreDesde = Time.time + 0.5f;
#if ENABLE_INPUT_SYSTEM
        if (Acelerometro.current != null && !Acelerometro.current.enabled)
            InputSystem.EnableDevice(Acelerometro.current);
        if (Giroscopio.current != null && !Giroscopio.current.enabled)
            InputSystem.EnableDevice(Giroscopio.current);
        HaySensores = Acelerometro.current != null && Acelerometro.current.enabled;
#else
        Input.gyro.enabled = true;
        HaySensores = SystemInfo.supportsAccelerometer;
#endif
        if (Application.isEditor)
            HaySensores = false;   // la PC no tiene sensores: se usan los botones de prueba
    }

    public void Desactivar()
    {
#if ENABLE_INPUT_SYSTEM
        if (Giroscopio.current != null && Giroscopio.current.enabled)
            InputSystem.DisableDevice(Giroscopio.current);
#endif
    }

    // Llamar cada cuadro. Devuelve el gesto cuando termina de medirlo.
    public Gesto Leer(out float fuerza)
    {
        fuerza = 0f;
        if (!HaySensores)
            return Gesto.Ninguno;

        Vector3 a = Vector3.zero, w = Vector3.zero;
#if ENABLE_INPUT_SYSTEM
        if (Acelerometro.current != null)
            a = Acelerometro.current.acceleration.ReadValue();
        if (Giroscopio.current != null && Giroscopio.current.enabled)
            w = Giroscopio.current.angularVelocity.ReadValue();
#else
        a = Input.acceleration;
        w = Input.gyro.rotationRateUnbiased;
#endif
        // Quitar la gravedad con un filtro lento; lo que queda es el movimiento de la mano
        if (primera)
        {
            gravedad = a;
            primera = false;
        }
        gravedad = Vector3.Lerp(gravedad, a, 1f - Mathf.Exp(-Time.deltaTime / 0.25f));
        float escala = gravedad.magnitude > 4f ? 1f / 9.81f : 1f;   // algunos teléfonos dan m/s² en vez de g
        float empujon = (a - gravedad).magnitude * escala / (umbralEmpujon * sensibilidad);
        float giro = w.magnitude / (umbralGiro * sensibilidad);
        Intensidad = Mathf.Lerp(Intensidad, Mathf.Max(empujon, giro), 0.35f);

        if (Time.time < libreDesde)
            return Gesto.Ninguno;

        if (inicioVentana < 0f)
        {
            if (empujon >= 1f || giro >= 1f)
            {
                inicioVentana = Time.time;
                picoEmpujon = empujon;
                picoGiro = giro;
            }
            return Gesto.Ninguno;
        }

        picoEmpujon = Mathf.Max(picoEmpujon, empujon);
        picoGiro = Mathf.Max(picoGiro, giro);
        if (Time.time - inicioVentana < ventana)
            return Gesto.Ninguno;

        inicioVentana = -1f;
        libreDesde = Time.time + descanso;
        fuerza = Mathf.Max(picoEmpujon, picoGiro);
        return picoGiro > picoEmpujon ? Gesto.Patada : Gesto.Golpe;
    }
}
