using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pantalla final: tiempo de evacuacion, personas salvadas, misiones y
// exito/fracaso. Termina al morir el jugador o al llegar al patio.
public class GestorResultados : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] GameObject panelResultados;
    [SerializeField] TMP_Text textoTitulo;
    [SerializeField] TMP_Text textoTiempo;
    [SerializeField] TMP_Text textoSalvadas;
    [SerializeField] TMP_Text textoMisiones;
    [SerializeField] TMP_Text textoDetalle;

    [Header("Referencias (se buscan si estan vacias)")]
    [SerializeField] ControladorPrimeraPersona controladorJugador;
    [SerializeField] SaludJugador salud;
    [SerializeField] Transform jugador;
    [SerializeField] Transform puntoEncuentroPatio;

    [Header("Llegada")]
    [SerializeField] float radioLlegada = 3f;
    [Tooltip("Tiempo de gracia dentro del área segura esperando a que los rescatados alcancen a registrarse.")]
    [SerializeField] float segundosEsperaRescates = 12f;

    float tiempoEnPatio;

    public bool Terminado { get; private set; }

    void Awake()
    {
        if (controladorJugador == null)
            controladorJugador = FindObjectOfType<ControladorPrimeraPersona>();
        if (salud == null)
            salud = FindObjectOfType<SaludJugador>();
        if (jugador == null && controladorJugador != null)
            jugador = controladorJugador.transform;
        if (puntoEncuentroPatio == null)
        {
            var punto = GameObject.Find("PuntoEncuentro");
            if (punto != null)
                puntoEncuentroPatio = punto.transform;
        }
        if (panelResultados != null)
            panelResultados.SetActive(false);
    }

    void OnEnable()
    {
        if (salud != null)
            salud.AlMorir += AlMorirJugador;
    }

    void OnDisable()
    {
        if (salud != null)
            salud.AlMorir -= AlMorirJugador;
    }

    void Update()
    {
        if (Terminado)
            return;

        var gestor = GestorEmergencia.Instancia;
        if (gestor == null || !gestor.EmergenciaActiva || jugador == null || puntoEncuentroPatio == null)
            return;

        Vector3 a = jugador.position;
        Vector3 b = puntoEncuentroPatio.position;
        float distanciaXZ = Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
        if (distanciaXZ > radioLlegada)
        {
            tiempoEnPatio = 0f;
            return;
        }

        // Adentro del área segura no se termina al instante: los rescatados
        // vienen detrás del jugador y tardan unos segundos en registrarse.
        var misiones = GestorMisiones.Instancia;
        if (misiones != null && misiones.Rescatadas >= 3)
        {
            Terminar(true);
            return;
        }

        tiempoEnPatio += Time.deltaTime;
        if (tiempoEnPatio >= segundosEsperaRescates)
            Terminar(true);
    }

    void AlMorirJugador()
    {
        if (!Terminado)
            Terminar(false);
    }

    public void Terminar(bool llegoAlPatio)
    {
        if (Terminado)
            return;
        Terminado = true;

        var gestor = GestorEmergencia.Instancia;
        var misiones = GestorMisiones.Instancia;
        float tiempo = gestor != null ? gestor.TiempoDesdeAlarma : 0f;
        int rescatadas = misiones != null ? misiones.Rescatadas : 0;
        bool puertaCerrada = misiones != null && misiones.PuertaSalidaCerrada;
        bool vivo = salud == null || salud.EstaVivo;

        bool exito = llegoAlPatio && vivo && rescatadas >= 3;

        if (textoTitulo != null)
            textoTitulo.text = exito ? "¡SIMULACRO EXITOSO!" : "SIMULACRO FALLIDO";

        if (textoTiempo != null)
        {
            var ts = TimeSpan.FromSeconds(tiempo);
            textoTiempo.text = $"Tiempo de evacuación: {ts.Minutes:00}:{ts.Seconds:00}";
        }

        if (textoSalvadas != null)
            textoSalvadas.text = $"Personas salvadas: {(misiones != null ? misiones.PersonasSalvadas : 0)}";

        if (textoMisiones != null)
            textoMisiones.text = $"Misiones cumplidas: {(misiones != null ? misiones.MisionesCumplidas : 0)}/{(misiones != null ? misiones.TotalMisiones : 4)}";

        if (textoDetalle != null)
        {
            string detalle = "";
            if (!vivo) detalle += "El jugador murió.\n";
            if (!llegoAlPatio && vivo) detalle += "No llegaste al punto de encuentro.\n";
            if (rescatadas < 3) detalle += $"Faltan rescates: {3 - rescatadas}.\n";
            if (exito && !puertaCerrada) detalle = "Evacuación completa. Misión extra pendiente: cierra la puerta del aula incendiada.";
            else if (exito) detalle = "Evacuación completa. Punto de encuentro alcanzado.";
            textoDetalle.text = detalle;
        }

        if (panelResultados != null)
            panelResultados.SetActive(true);

        if (controladorJugador != null)
            controladorJugador.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
