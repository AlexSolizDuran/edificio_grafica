using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

// Secuencia de la emergencia:
//  - A los segundosAntesDeEmpezar (25 s) suena la alarma.
//  - Los fuegos de la lista se encienden a su segundo tras la alarma.
//  - A los segundosParaBloqueo (90 s) se bloquea la ruta principal.
[Serializable]
public class EntradaPropagacionFuego
{
    public Fuego fuego;
    public float segundosTrasAlarma;
}

public class GestorEmergencia : MonoBehaviour
{
    public static GestorEmergencia Instancia { get; private set; }

    [Header("Alarma")]
    [SerializeField] float segundosAntesDeEmpezar = 25f;
    [SerializeField] UnityEvent alIniciarEmergencia;

    [Header("Ruta bloqueada")]
    [SerializeField] float segundosParaBloqueo = 90f;
    [SerializeField] float segundosAvisoBloqueo = 80f;
    [SerializeField] GameObject rutaBloqueada;
    [SerializeField] UnityEvent alAvisarBloqueo;
    [SerializeField] UnityEvent alBloquearRuta;
    [Tooltip("Margen para que el NavMeshObstacle termine de recortar la malla antes de recalcular rutas.")]
    [SerializeField] float esperaCarve = 0.6f;

    [Header("Propagación del fuego")]
    [SerializeField] EntradaPropagacionFuego[] propagacion;

    public bool EmergenciaActiva { get; private set; }
    public float MomentoAlarma { get; private set; } = -1f;
    public float TiempoDesdeAlarma => EmergenciaActiva ? Time.time - MomentoAlarma : 0f;
    public GameObject RutaBloqueada => rutaBloqueada;
    public bool RutaBloqueadaActiva => rutaBloqueada != null && rutaBloqueada.activeSelf;

    void Awake()
    {
        Instancia = this;
    }

    void Start()
    {
        Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
    }

    public void IniciarEmergencia()
    {
        if (EmergenciaActiva)
            return;

        EmergenciaActiva = true;
        MomentoAlarma = Time.time;
        Debug.Log("¡Empezó la emergencia!");

        foreach (var persona in FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None))
            persona.Evacuar();

        alIniciarEmergencia.Invoke();
        StartCoroutine(SecuenciaPropagacion());
        StartCoroutine(SecuenciaBloqueo());
    }

    IEnumerator SecuenciaPropagacion()
    {
        if (propagacion == null)
            yield break;

        foreach (var entrada in propagacion)
        {
            if (entrada == null || entrada.fuego == null)
                continue;

            float falta = (MomentoAlarma + entrada.segundosTrasAlarma) - Time.time;
            if (falta > 0f)
                yield return new WaitForSeconds(falta);
            entrada.fuego.Encender();
        }
    }

    IEnumerator SecuenciaBloqueo()
    {
        if (segundosAvisoBloqueo > 0f)
        {
            yield return new WaitForSeconds(segundosAvisoBloqueo);
            alAvisarBloqueo.Invoke();
        }

        float resta = segundosParaBloqueo - segundosAvisoBloqueo;
        if (resta > 0f)
            yield return new WaitForSeconds(resta);

        yield return ActivarBloqueo();
    }

    IEnumerator ActivarBloqueo()
    {
        if (rutaBloqueada != null)
        {
            rutaBloqueada.SetActive(true);
            var obstaculo = rutaBloqueada.GetComponent<NavMeshObstacle>();
            if (obstaculo != null)
                obstaculo.enabled = true;
        }

        // El recorte de la malla de navegación tarda unos frames; si se
        // recalcula la ruta de inmediato, la gente seguiría yendo por el atajo.
        if (esperaCarve > 0f)
            yield return new WaitForSeconds(esperaCarve);

        alBloquearRuta.Invoke();

        foreach (var persona in FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None))
            persona.RefrescarDestino();
    }
}
