using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Toque = UnityEngine.InputSystem.EnhancedTouch.Touch;
using FaseToque = UnityEngine.InputSystem.TouchPhase;
#endif

// Lee los dedos (o el mouse en la PC) y los convierte en gestos simples:
//   toque corto, arrastrar con un dedo, pellizcar y girar con dos dedos.
// Los dedos que empiezan encima de un botón se ignoran.
// En la PC: clic = toque, arrastrar con clic izquierdo = mover,
//           rueda = tamaño, arrastrar con clic derecho = girar.
public class Gestos
{
    public bool HuboToque { get; private set; }
    public Vector2 PosicionToque { get; private set; }

    public bool Arrastrando { get; private set; }
    public Vector2 PosicionArrastre { get; private set; }

    // 1 = sin cambio. 1.1 = 10 % más grande en este cuadro
    public float FactorTamano { get; private set; } = 1f;

    // Grados girados en este cuadro (positivo = sentido del reloj visto desde arriba)
    public float Giro { get; private set; }

    private const float TiempoToque = 0.35f;
    private readonly List<RaycastResult> resultadosUI = new List<RaycastResult>();

#if !ENABLE_INPUT_SYSTEM
    private float inicioMouse;
    private Vector2 posInicioMouse;
    private bool mouseSobreUI;
    private Vector2 mouseAnterior;
#endif

    private static float Umbral => Mathf.Max(12f, Screen.height * 0.02f);

    public void Activar()
    {
#if ENABLE_INPUT_SYSTEM
        EnhancedTouchSupport.Enable();
#endif
    }

    public void Desactivar()
    {
#if ENABLE_INPUT_SYSTEM
        EnhancedTouchSupport.Disable();
#endif
    }

    public bool SobreInterfaz(Vector2 pantalla)
    {
        EventSystem es = EventSystem.current;
        if (es == null)
            return false;
        resultadosUI.Clear();
        es.RaycastAll(new PointerEventData(es) { position = pantalla }, resultadosUI);
        return resultadosUI.Count > 0;
    }

    // Llamar una vez por cuadro, antes de leer los gestos
    public void Actualizar()
    {
        HuboToque = false;
        Arrastrando = false;
        FactorTamano = 1f;
        Giro = 0f;

#if ENABLE_INPUT_SYSTEM
        var dedos = Toque.activeTouches;
        if (dedos.Count > 0)
        {
            LeerDedos(dedos);
            return;
        }
        LeerMouse();
#else
        LeerMouseAntiguo();
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private void LeerDedos(UnityEngine.InputSystem.Utilities.ReadOnlyArray<Toque> dedos)
    {
        if (dedos.Count == 1)
        {
            Toque t = dedos[0];
            if (SobreInterfaz(t.startScreenPosition))
                return;

            float movido = (t.screenPosition - t.startScreenPosition).magnitude;
            if (t.phase == FaseToque.Ended)
            {
                if (t.time - t.startTime < TiempoToque && movido < Umbral)
                {
                    HuboToque = true;
                    PosicionToque = t.screenPosition;
                }
            }
            else if (movido >= Umbral || t.time - t.startTime >= TiempoToque)
            {
                Arrastrando = true;
                PosicionArrastre = t.screenPosition;
            }
            return;
        }

        // Dos dedos: pellizcar y girar
        Toque a = dedos[0], b = dedos[1];
        if (SobreInterfaz(a.startScreenPosition) || SobreInterfaz(b.startScreenPosition))
            return;
        Vector2 ahora = b.screenPosition - a.screenPosition;
        Vector2 antes = (b.screenPosition - b.delta) - (a.screenPosition - a.delta);
        if (antes.sqrMagnitude < 1f || ahora.sqrMagnitude < 1f)
            return;
        FactorTamano = ahora.magnitude / antes.magnitude;
        Giro = -Vector2.SignedAngle(antes, ahora);
    }

    private float inicioMouse;
    private Vector2 posInicioMouse;
    private bool mouseSobreUI;

    private void LeerMouse()
    {
        Mouse m = Mouse.current;
        if (m == null)
            return;
        Vector2 pos = m.position.ReadValue();

        if (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)
        {
            inicioMouse = Time.unscaledTime;
            posInicioMouse = pos;
            mouseSobreUI = SobreInterfaz(pos);
        }
        if (mouseSobreUI)
        {
            if (!m.leftButton.isPressed && !m.rightButton.isPressed)
                mouseSobreUI = false;
            return;
        }

        float movido = (pos - posInicioMouse).magnitude;
        if (m.leftButton.wasReleasedThisFrame && Time.unscaledTime - inicioMouse < TiempoToque && movido < Umbral)
        {
            HuboToque = true;
            PosicionToque = pos;
        }
        else if (m.leftButton.isPressed && (movido >= Umbral || Time.unscaledTime - inicioMouse >= TiempoToque))
        {
            Arrastrando = true;
            PosicionArrastre = pos;
        }

        if (m.rightButton.isPressed)
            Giro = m.delta.ReadValue().x * 0.5f;

        float rueda = m.scroll.ReadValue().y;
        if (!SobreInterfaz(pos) && Mathf.Abs(rueda) > 0.01f)
            FactorTamano = rueda > 0f ? 1.08f : 1f / 1.08f;   // cada paso de la rueda: 8 %
    }
#else
    private void LeerMouseAntiguo()
    {
        Vector2 pos = Input.mousePosition;
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
        {
            inicioMouse = Time.unscaledTime;
            posInicioMouse = pos;
            mouseSobreUI = SobreInterfaz(pos);
        }
        if (mouseSobreUI)
        {
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1))
                mouseSobreUI = false;
            mouseAnterior = pos;
            return;
        }

        float movido = (pos - posInicioMouse).magnitude;
        if (Input.GetMouseButtonUp(0) && Time.unscaledTime - inicioMouse < TiempoToque && movido < Umbral)
        {
            HuboToque = true;
            PosicionToque = pos;
        }
        else if (Input.GetMouseButton(0) && (movido >= Umbral || Time.unscaledTime - inicioMouse >= TiempoToque))
        {
            Arrastrando = true;
            PosicionArrastre = pos;
        }

        if (Input.GetMouseButton(1))
            Giro = (pos.x - mouseAnterior.x) * 0.5f;
        mouseAnterior = pos;

        float rueda = Input.mouseScrollDelta.y;
        if (!SobreInterfaz(pos) && Mathf.Abs(rueda) > 0.01f)
            FactorTamano = rueda > 0f ? 1.08f : 1f / 1.08f;   // cada paso de la rueda: 8 %
    }
#endif
}
