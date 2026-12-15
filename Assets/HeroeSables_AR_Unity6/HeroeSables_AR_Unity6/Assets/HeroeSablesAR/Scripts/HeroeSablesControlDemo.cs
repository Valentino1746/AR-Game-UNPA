// Control de prueba para el héroe (solo para escenas normales, no para AR).
//   WASD / flechas : caminar        Shift : correr
//   Espacio        : saltar         Clic izquierdo o J : atacar con el sable
//   K              : morir          R : revivir
// Funciona con el Input System nuevo y con el Input Manager clásico.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class HeroeSablesControlDemo : MonoBehaviour
{
    public float velocidadCaminar = 1.5f;   // m/s (coincide con el blend tree)
    public float velocidadCorrer = 4.5f;
    public float velocidadGiro = 720f;      // grados por segundo
    public float gravedad = -15f;

    CharacterController controlador;
    Animator animator;
    float velocidadVertical = 0f;
    bool muerto = false;

    void Start()
    {
        controlador = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();   // el Animator está en el modelo (hijo)
    }

    void Update()
    {
        // Gravedad siempre, para que el personaje se quede en el piso
        if (controlador.isGrounded && velocidadVertical < 0f) velocidadVertical = -2f;
        velocidadVertical += gravedad * Time.deltaTime;

        if (muerto)
        {
            controlador.Move(new Vector3(0f, velocidadVertical, 0f) * Time.deltaTime);
            if (TeclaRevivir())
            {
                muerto = false;
                animator.Rebind();   // regresa al estado inicial (Idle)
            }
            return;
        }

        // 1. Dirección según las teclas, relativa a la cámara
        Vector2 entrada = LeerMovimiento();
        Vector3 direccion = new Vector3(entrada.x, 0f, entrada.y);
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 frente = cam.transform.forward;
            frente.y = 0f;
            frente.Normalize();
            Vector3 derecha = cam.transform.right;
            derecha.y = 0f;
            derecha.Normalize();
            direccion = derecha * entrada.x + frente * entrada.y;
        }
        if (direccion.magnitude > 1f) direccion.Normalize();

        // 2. Velocidad: caminar o correr
        float velocidad = TeclaCorrer() ? velocidadCorrer : velocidadCaminar;
        Vector3 movimiento = direccion * velocidad;

        // 3. Girar hacia donde se mueve
        if (direccion.magnitude > 0.01f)
        {
            Quaternion objetivo = Quaternion.LookRotation(direccion);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, objetivo, velocidadGiro * Time.deltaTime);
        }

        // 4. Mover
        movimiento.y = velocidadVertical;
        controlador.Move(movimiento * Time.deltaTime);

        // 5. Avisar al Animator
        animator.SetFloat("Speed", direccion.magnitude * velocidad, 0.1f, Time.deltaTime);
        if (TeclaSaltar()) animator.SetTrigger("Jump");     // el salto viene dentro de la animación
        if (TeclaAtacar()) animator.SetTrigger("Attack");
        if (TeclaMorir())
        {
            muerto = true;
            animator.SetFloat("Speed", 0f);
            animator.SetTrigger("Die");
        }
    }

    // ------------------------------------------------------------ lectura de teclas
#if ENABLE_INPUT_SYSTEM
    Vector2 LeerMovimiento()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = 0f, y = 0f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
        return new Vector2(x, y);
    }
    bool TeclaCorrer()   { return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed; }
    bool TeclaSaltar()   { return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame; }
    bool TeclaMorir()    { return Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame; }
    bool TeclaRevivir()  { return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame; }
    bool TeclaAtacar()
    {
        bool clic = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool tecla = Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
        return clic || tecla;
    }
#else
    Vector2 LeerMovimiento() { return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); }
    bool TeclaCorrer()   { return Input.GetKey(KeyCode.LeftShift); }
    bool TeclaSaltar()   { return Input.GetKeyDown(KeyCode.Space); }
    bool TeclaMorir()    { return Input.GetKeyDown(KeyCode.K); }
    bool TeclaRevivir()  { return Input.GetKeyDown(KeyCode.R); }
    bool TeclaAtacar()   { return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J); }
#endif
}
