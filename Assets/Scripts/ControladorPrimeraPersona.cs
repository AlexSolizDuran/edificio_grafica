using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float velocidadSalto = 6f;
    [SerializeField] float gravedad = -20f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    [Header("Agacharse (mantener C)")]
    [SerializeField] float factorVelocidadAgachado = 0.5f;
    [SerializeField] float alturaCamaraAgachado = 0.85f;
    [SerializeField] float alturaControladorAgachado = 1.1f;

    public bool EstaAgachado { get; private set; }

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    float alturaCamaraInicial = 1.6f;
    float alturaControladorInicial = 2f;
    float centroControladorInicial = 1f;

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        if (controlador != null)
        {
            alturaControladorInicial = controlador.height;
            centroControladorInicial = controlador.center.y;
        }
        if (camara != null)
            alturaCamaraInicial = camara.localPosition.y;
    }

    void OnEnable()
    {
        accionMover.action.Enable();
        accionMirar.action.Enable();
        accionCorrer.action.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Mirar();
        Mover();
    }

    void Mirar()
    {
        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void ActualizarAgachado()
    {
        EstaAgachado = Keyboard.current != null && Keyboard.current.cKey.isPressed;

        float alturaObjetivo = EstaAgachado ? alturaCamaraAgachado : alturaCamaraInicial;
        if (camara != null)
        {
            Vector3 pos = camara.localPosition;
            pos.y = Mathf.MoveTowards(pos.y, alturaObjetivo, 5f * Time.deltaTime);
            camara.localPosition = pos;
        }

        if (controlador != null)
        {
            float altoObjetivo = EstaAgachado ? alturaControladorAgachado : alturaControladorInicial;
            float centroObjetivo = EstaAgachado ? altoObjetivo * 0.5f : centroControladorInicial;
            controlador.height = Mathf.MoveTowards(controlador.height, altoObjetivo, 5f * Time.deltaTime);
            Vector3 centro = controlador.center;
            centro.y = Mathf.MoveTowards(centro.y, centroObjetivo, 5f * Time.deltaTime);
            controlador.center = centro;
        }
    }

    void Mover()
    {
        ActualizarAgachado();

        Vector2 entrada = accionMover.action.ReadValue<Vector2>();
        float velocidad = accionCorrer.action.IsPressed() ? velocidadCorrer : velocidadCaminar;
        if (EstaAgachado)
            velocidad *= factorVelocidadAgachado;

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // Salto con espacio, solo impulsando desde el suelo.
        if (controlador.isGrounded && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            velocidadVertical = velocidadSalto;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}