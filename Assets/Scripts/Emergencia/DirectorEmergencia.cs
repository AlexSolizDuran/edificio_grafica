using UnityEngine;

// Coordina la puesta en escena de la emergencia sin depender de UnityEvents:
//  - Al sonar la alarma activa el humo, las luces de emergencia y pone las
//    señales en modo emergencia (parpadeo).
//  - Cuando la ruta principal está por bloquearse, pone en rojo las señales
//    que llevaban a la salida sur; la señal de la salida de emergencia sigue
//    guiando a la gente.
public class DirectorEmergencia : MonoBehaviour
{
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] HumoAmbiente humo;
    [SerializeField] LucesAlarma luces;
    [SerializeField] SenalSalidaEstado[] senales;
    [SerializeField] SenalSalidaEstado[] senalesRutaPrincipal;
    [SerializeField] float segundosAvisoRuta = 80f;

    bool emergenciaAplicada;
    bool rutaMarcada;

    void Awake()
    {
        if (gestor == null) gestor = GestorEmergencia.Instancia;
        if (humo == null) humo = FindObjectOfType<HumoAmbiente>();
        if (luces == null) luces = FindObjectOfType<LucesAlarma>();
        if (senales == null || senales.Length == 0)
            senales = FindObjectsByType<SenalSalidaEstado>(FindObjectsSortMode.None);
    }

    void Start()
    {
        if (senales == null)
            return;
        foreach (var senal in senales)
            if (senal != null) senal.PonerNormal();
    }

    void Update()
    {
        if (gestor == null)
        {
            gestor = GestorEmergencia.Instancia;
            if (gestor == null)
                return;
        }

        if (!emergenciaAplicada && gestor.EmergenciaActiva)
        {
            emergenciaAplicada = true;
            if (humo != null) humo.Activar();
            if (luces != null) luces.Activar();
            if (senales != null)
            {
                foreach (var senal in senales)
                    if (senal != null) senal.PonerEnEmergencia();
            }
            Debug.Log("Director: alarma activada (humo, luces y señales).");
        }

        if (emergenciaAplicada && !rutaMarcada && gestor.TiempoDesdeAlarma >= segundosAvisoRuta)
        {
            rutaMarcada = true;
            if (senalesRutaPrincipal != null)
            {
                foreach (var senal in senalesRutaPrincipal)
                    if (senal != null) senal.PonerBloqueada();
            }
            Debug.Log("Director: ruta principal marcada como bloqueada.");
        }
    }
}
