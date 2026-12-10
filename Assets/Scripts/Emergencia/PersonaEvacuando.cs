using System;
using UnityEngine;
using UnityEngine.AI;

public enum TipoPersona { Normal, Rescatable, Desorientada }
public enum EstadoPersona { Paseando, Evacuando, EsperandoRescate, SiguiendoJugador, CaminandoCirculos, Salvada }

// Persona con NavMesh: antes de la alarma pasea por su piso; al sonar evacua
// al punto de encuentro. La rescatable espera herida hasta que el jugador la
// rescata con E y lo sigue. La desorientada camina en circulos hasta guiarla.
public class PersonaEvacuando : MonoBehaviour, IInteractuable
{
    [Header("Tipo y destino")]
    [SerializeField] TipoPersona tipoPersona = TipoPersona.Normal;
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    [Header("Patrulla pre-alarma")]
    [SerializeField] Transform[] puntosPatrulla;
    [SerializeField] float esperaEnPunto = 3f;

    [Header("Desorientada")]
    [SerializeField] float radioCirculo = 2f;
    [SerializeField] float velocidadAngularCirculo = 45f;

    [Header("Rescate")]
    [SerializeField] Transform objetivoSeguir;
    [SerializeField] float velocidadAgente = 0f;

    public static event Action<PersonaEvacuando> AlLlegarAlPatio;

    public TipoPersona Tipo => tipoPersona;
    public EstadoPersona Estado => estado;

    NavMeshAgent agente;
    EstadoPersona estado;
    Vector3 posicionCuerpo;
    Vector3 centroCirculo;
    int indicePatrulla;
    float temporizadorEspera;
    bool esperandoEnPunto;
    float temporizadorSeguir;
    float anguloCirculo;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        // El collider es solo para el raycast de interacción (E): como
        // trigger nunca empuja al jugador (CharacterController) cuando la
        // persona lo sigue de cerca.
        foreach (var col in GetComponentsInChildren<Collider>(true))
            col.isTrigger = true;
        if (cuerpo != null)
            posicionCuerpo = cuerpo.localPosition;

        if (velocidadAgente > 0f && agente != null)
            agente.speed = velocidadAgente;

        switch (tipoPersona)
        {
            case TipoPersona.Rescatable:
                estado = EstadoPersona.EsperandoRescate;
                if (agente != null)
                {
                    agente.isStopped = true;
                    agente.SetDestination(transform.position);
                }
                break;

            case TipoPersona.Desorientada:
                estado = EstadoPersona.CaminandoCirculos;
                centroCirculo = transform.position;
                anguloCirculo = UnityEngine.Random.value * 360f;
                break;

            default:
                estado = EstadoPersona.Paseando;
                IrAlSiguientePuntoPatrulla();
                break;
        }
    }

    void Update()
    {
        if (cuerpo != null && agente != null)
        {
            float rapidez = agente.velocity.magnitude / agente.speed;
            float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;
            cuerpo.localPosition = posicionCuerpo + Vector3.up * rebote;
        }

        switch (estado)
        {
            case EstadoPersona.Paseando:
                ActualizarPatrulla();
                break;
            case EstadoPersona.CaminandoCirculos:
                ActualizarCirculo();
                break;
            case EstadoPersona.SiguiendoJugador:
                ActualizarSeguimiento();
                break;
        }

        if ((estado == EstadoPersona.Evacuando || estado == EstadoPersona.SiguiendoJugador) && LlegoAlPatio())
            MarcarSalvada();
    }

    void ActualizarPatrulla()
    {
        if (agente == null || puntosPatrulla == null || puntosPatrulla.Length == 0)
            return;

        if (esperandoEnPunto)
        {
            temporizadorEspera -= Time.deltaTime;
            if (temporizadorEspera <= 0f)
            {
                esperandoEnPunto = false;
                agente.isStopped = false;
                IrAlSiguientePuntoPatrulla();
            }
            return;
        }

        if (!agente.pathPending && agente.remainingDistance < 0.7f)
        {
            esperandoEnPunto = true;
            temporizadorEspera = esperaEnPunto;
            agente.isStopped = true;
        }
    }

    void IrAlSiguientePuntoPatrulla()
    {
        if (agente == null || puntosPatrulla == null || puntosPatrulla.Length == 0)
            return;
        var destino = puntosPatrulla[indicePatrulla % puntosPatrulla.Length];
        indicePatrulla++;
        if (destino != null)
            agente.SetDestination(destino.position);
    }

    void ActualizarCirculo()
    {
        if (agente == null)
            return;
        anguloCirculo += velocidadAngularCirculo * Time.deltaTime;
        float rad = anguloCirculo * Mathf.Deg2Rad;
        Vector3 destino = centroCirculo + new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * radioCirculo;
        agente.SetDestination(destino);
    }

    void ActualizarSeguimiento()
    {
        temporizadorSeguir -= Time.deltaTime;
        if (temporizadorSeguir > 0f || agente == null)
            return;

        if (objetivoSeguir == null)
        {
            var jugador = FindObjectOfType<ControladorPrimeraPersona>();
            if (jugador != null)
                objetivoSeguir = jugador.transform;
        }

        if (objetivoSeguir != null)
        {
            // Zona muerta: cerca del jugador se detiene en vez de redestinar
            // a su posición cada 0.25 s y pisarle los talones.
            float distancia = Vector3.Distance(transform.position, objetivoSeguir.position);
            agente.isStopped = distancia < 1.0f;
            if (!agente.isStopped)
                agente.SetDestination(objetivoSeguir.position);
        }
        temporizadorSeguir = 0.25f;
    }

    bool LlegoAlPatio()
    {
        if (puntoEncuentro == null)
            return false;
        Vector3 a = transform.position;
        Vector3 b = puntoEncuentro.position;
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return dx * dx + dz * dz < 2.2f * 2.2f;
    }

    void MarcarSalvada()
    {
        estado = EstadoPersona.Salvada;
        if (agente != null)
        {
            agente.SetDestination(transform.position);
            agente.isStopped = true;
        }
        AlLlegarAlPatio?.Invoke(this);
    }

    public void Evacuar()
    {
        if (tipoPersona != TipoPersona.Normal || estado != EstadoPersona.Paseando)
            return;

        estado = EstadoPersona.Evacuando;
        esperandoEnPunto = false;
        if (agente != null)
        {
            agente.isStopped = false;
            if (puntoEncuentro != null)
                agente.SetDestination(puntoEncuentro.position);
        }
    }

    public void RefrescarDestino()
    {
        if (agente == null)
            return;
        if (estado == EstadoPersona.Evacuando && puntoEncuentro != null)
            agente.SetDestination(puntoEncuentro.position);
        else if (estado == EstadoPersona.SiguiendoJugador && objetivoSeguir != null)
            agente.SetDestination(objetivoSeguir.position);
    }

    // --- IInteractuable ---

    public bool PuedeInteractuar()
    {
        return (tipoPersona == TipoPersona.Rescatable && estado == EstadoPersona.EsperandoRescate)
            || (tipoPersona == TipoPersona.Desorientada && estado == EstadoPersona.CaminandoCirculos);
    }

    public string TextoPrompt
    {
        get
        {
            if (tipoPersona == TipoPersona.Rescatable)
                return "E: Ayudar a la persona herida";
            if (tipoPersona == TipoPersona.Desorientada)
                return "E: Guiar a la persona desorientada";
            return "";
        }
    }

    public void Interactuar()
    {
        if (tipoPersona == TipoPersona.Rescatable && estado == EstadoPersona.EsperandoRescate)
        {
            if (objetivoSeguir == null)
            {
                var jugador = FindObjectOfType<ControladorPrimeraPersona>();
                if (jugador != null)
                    objetivoSeguir = jugador.transform;
            }
            estado = EstadoPersona.SiguiendoJugador;
            if (agente != null)
            {
                agente.isStopped = false;
                // Se detiene a 0.9 m del jugador, no encima de él.
                agente.stoppingDistance = 0.9f;
            }
            temporizadorSeguir = 0f;
        }
        else if (tipoPersona == TipoPersona.Desorientada && estado == EstadoPersona.CaminandoCirculos)
        {
            estado = EstadoPersona.Evacuando;
            if (agente != null)
            {
                agente.isStopped = false;
                if (puntoEncuentro != null)
                    agente.SetDestination(puntoEncuentro.position);
            }
            if (GestorMisiones.Instancia != null)
                GestorMisiones.Instancia.RegistrarDesorientadaGuiada();
        }
    }
}
