using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Estado del extintor en manos del jugador: capacidad, chorro con particulas
// y raycast contra los fuegos. Solo apaga fuegos pequenos (Fuego.RecibirChorro).
public class ExtintorJugador : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Material materialChorro;
    [SerializeField] Transform camara;
    [SerializeField] Transform soporte;
    [SerializeField] Slider barraCapacidad;

    [Header("Capacidad")]
    [SerializeField] float capacidadMaxima = 8f;
    [SerializeField] float distanciaMaxima = 15f;

    public bool TieneExtintor { get; private set; }
    public float CapacidadRestante => capacidad;

    float capacidad;
    ParticleSystem chorro;
    SaludJugador salud;

    void Awake()
    {
        if (camara == null && Camera.main != null)
            camara = Camera.main.transform;

        if (soporte == null && camara != null)
        {
            var soporteGo = new GameObject("SoporteExtintor");
            soporte = soporteGo.transform;
            soporte.SetParent(camara, false);
            soporte.localPosition = new Vector3(0.35f, -0.35f, 0.65f);
            soporte.localEulerAngles = Vector3.zero;
        }

        salud = GetComponent<SaludJugador>();
        if (salud == null)
            salud = FindObjectOfType<SaludJugador>();
    }

    public void Recoger(GameObject extintorEnMundo)
    {
        if (TieneExtintor || extintorEnMundo == null || soporte == null)
            return;

        TieneExtintor = true;
        capacidad = capacidadMaxima;

        extintorEnMundo.transform.SetParent(soporte, false);
        extintorEnMundo.transform.localPosition = Vector3.zero;
        extintorEnMundo.transform.localEulerAngles = Vector3.zero;
        extintorEnMundo.transform.localScale = Vector3.one;

        foreach (var col in extintorEnMundo.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        CrearChorroSiFalta();
        if (barraCapacidad != null)
        {
            barraCapacidad.gameObject.SetActive(true);
            barraCapacidad.maxValue = capacidadMaxima;
            barraCapacidad.value = capacidad;
        }
    }

    void Update()
    {
        if (!TieneExtintor)
            return;

        bool vivo = salud == null || salud.EstaVivo;

        // R recarga el extintor (solo si el jugador sigue vivo; si murio, R reinicia).
        if (vivo && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            capacidad = capacidadMaxima;

        bool pulsando = Mouse.current != null && Mouse.current.leftButton.isPressed;
        bool usando = vivo && pulsando && capacidad > 0f;

        if (usando)
        {
            capacidad = Mathf.Max(0f, capacidad - Time.deltaTime);
            if (chorro != null && !chorro.isPlaying)
                chorro.Play();
            AplicarChorro(Time.deltaTime);
        }
        else if (chorro != null && chorro.isPlaying)
        {
            chorro.Stop();
        }

        if (barraCapacidad != null)
            barraCapacidad.value = capacidad;
    }

    void AplicarChorro(float dt)
    {
        Transform origen = camara != null ? camara : transform;
        Vector3 direccion = camara != null ? camara.forward : transform.forward;

        if (Physics.Raycast(origen.position, direccion, out RaycastHit hit, distanciaMaxima))
        {
            var fuego = hit.collider.GetComponentInParent<Fuego>();
            if (fuego != null)
                fuego.RecibirChorro(dt);
        }
    }

    void CrearChorroSiFalta()
    {
        if (chorro != null || soporte == null)
            return;

        var go = new GameObject("ChorroExtintor");
        go.transform.SetParent(soporte, false);
        go.transform.localPosition = new Vector3(0f, 0.05f, 0.2f);
        go.transform.localEulerAngles = Vector3.zero;

        chorro = go.AddComponent<ParticleSystem>();
        var main = chorro.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = 0.7f;
        main.startSpeed = 9f;
        main.startSize = 0.09f;
        main.startColor = new Color(0.95f, 0.97f, 1f, 0.85f);
        main.maxParticles = 300;

        var emission = chorro.emission;
        emission.rateOverTime = 90f;

        var shape = chorro.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 13f;
        shape.radius = 0.04f;

        // Material propio (partículas Unlit): sin él el renderer usa el
        // material por defecto, que en URP se ve morado/magenta.
        var renderer = chorro.GetComponent<ParticleSystemRenderer>();
        if (renderer != null && materialChorro != null)
            renderer.material = materialChorro;

        chorro.Stop();
    }
}
