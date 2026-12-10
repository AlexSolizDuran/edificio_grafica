using UnityEngine;
using UnityEngine.AI;

public enum TamanioFuego { Pequeno, Grande }

// Un foco de fuego. Está apagado hasta que se enciende (por el GestorEmergencia
// en su tiempo programado). Quema al jugador que entra en su zona y va creciendo
// con el tiempo, por lo que también va cerrando el paso. Los fuegos pequeños se
// apagan con el extintor; los grandes, no.
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
    [SerializeField] NavMeshObstacle obstaculo;

    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;

    [Header("Crecimiento")]
    [SerializeField] float escalaFinal = 1.7f;
    [SerializeField] float segundosParaEscalaFinal = 50f;

    [Header("Apagado con extintor")]
    [SerializeField] TamanioFuego tamanio = TamanioFuego.Pequeno;
    [SerializeField] float vidaFuego = 100f;
    [SerializeField] float danoPorSegundoChorro = 60f;

    bool encendido;
    float vidaActual;
    float tiempoEncendido;
    Vector3 escalaInicial;
    SaludJugador jugadorDentro;

    public bool Encendido => encendido;
    public bool EsGrande => tamanio == TamanioFuego.Grande;

    void Awake()
    {
        if (luz != null)
            luz.enabled = false;
        if (obstaculo == null)
            obstaculo = GetComponent<NavMeshObstacle>();
        // Antes de encenderse no debe estorbar la navegación.
        if (obstaculo != null)
            obstaculo.enabled = false;
        escalaInicial = transform.localScale;
        vidaActual = vidaFuego;
    }

    public void Encender()
    {
        if (encendido)
            return;

        encendido = true;
        vidaActual = vidaFuego;
        tiempoEncendido = 0f;
        transform.localScale = escalaInicial;
        if (llamas != null) llamas.Play();
        if (humo != null) humo.Play();
        if (luz != null) luz.enabled = true;
        if (sonido != null) sonido.Play();
        if (obstaculo != null)
            obstaculo.enabled = true;
    }

    // Detiene llamas, humo, luz y sonido. Lo usa el extintor en fuegos pequeños.
    public void Apagar()
    {
        if (!encendido)
            return;

        encendido = false;
        if (llamas != null) llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (humo != null) humo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (luz != null) luz.enabled = false;
        if (sonido != null) sonido.Stop();
        if (obstaculo != null) obstaculo.enabled = false;
        transform.localScale = escalaInicial;
        jugadorDentro = null;
    }

    // Recibe el chorro del extintor durante dt segundos.
    // Devuelve true si el chorro surte efecto (fuego pequeño encendido).
    public bool RecibirChorro(float dt)
    {
        if (!encendido || tamanio == TamanioFuego.Grande)
            return false;

        vidaActual -= danoPorSegundoChorro * dt;
        if (vidaActual <= 0f)
            Apagar();
        return true;
    }

    void Update()
    {
        if (!encendido)
            return;

        // El fuego crece poco a poco: más llamas, más luz y un obstáculo mayor.
        tiempoEncendido += Time.deltaTime;
        float avance = segundosParaEscalaFinal > 0f
            ? Mathf.Clamp01(tiempoEncendido / segundosParaEscalaFinal)
            : 1f;
        transform.localScale = Vector3.Lerp(escalaInicial, escalaInicial * escalaFinal, avance);

        if (luz != null)
        {
            float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
            luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido) * (1f + 0.5f * avance);
            luz.range = 6f + 4f * avance;
        }

        if (jugadorDentro != null)
            jugadorDentro.Prender();
    }

    void OnTriggerEnter(Collider otro)
    {
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (salud != null)
        {
            jugadorDentro = salud;
            if (encendido)
                salud.Prender();
        }
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
            jugadorDentro = null;
    }
}
