using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

// La vida del jugador. El fuego lo prende (pierde vida poco a poco, pantalla
// roja y llamas en vista). El humo también daña: más rápido de pie que agachado.
// Si la vida llega a 0, pierde.
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 8f;
    [SerializeField] float segundosEnLlamas = 1f;

    [Header("Daño por humo")]
    [SerializeField] float danoHumoDePie = 2f;
    [SerializeField] float danoHumoAgachado = 0.35f;
    [Tooltip("El humo solo daña dentro del edificio; en el patio ya se está a salvo.")]
    [SerializeField] Bounds zonaHumo = new Bounds(new Vector3(27f, 4.5f, -6.25f), new Vector3(15f, 16f, 57f));

    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] TMP_Text textoVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;
    [SerializeField] HumoAmbiente humoAmbiente;

    public event Action AlMorir;
    public bool EstaVivo => !derrotado;

    float vida;
    float tiempoEnLlamas;
    bool derrotado;

    void Start()
    {
        vida = vidaMaxima;
        if (barraVida != null)
        {
            barraVida.maxValue = vidaMaxima;
            barraVida.value = vida;
        }
        if (mensajeFinal != null)
            mensajeFinal.SetActive(false);
        if (controlador == null)
            controlador = GetComponent<ControladorPrimeraPersona>();
        if (humoAmbiente == null)
            humoAmbiente = FindObjectOfType<HumoAmbiente>();
        if (textoVida == null)
        {
            var t = GameObject.Find("TextoVida");
            if (t != null) textoVida = t.GetComponent<TMP_Text>();
        }
        ActualizarTextoVida();
    }

    public void Prender()
    {
        tiempoEnLlamas = segundosEnLlamas;
    }

    void Update()
    {
        if (derrotado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        bool ardiendo = tiempoEnLlamas > 0f;
        if (ardiendo)
        {
            tiempoEnLlamas -= Time.deltaTime;
            AplicarDano(danoPorSegundo * Time.deltaTime);
            if (derrotado)
                return;
        }

        AplicarDanoHumo();
        if (derrotado)
            return;

        MostrarQuemadura(ardiendo || tiempoEnLlamas > 0f);
    }

    void AplicarDanoHumo()
    {
        var gestor = GestorEmergencia.Instancia;
        if (gestor == null || !gestor.EmergenciaActiva || humoAmbiente == null)
            return;

        // Una vez fuera del edificio el aire está limpio.
        if (!zonaHumo.Contains(transform.position))
            return;

        float maxima = Mathf.Max(0.0001f, humoAmbiente.DensidadMaxima);
        float factor = Mathf.Clamp01(humoAmbiente.DensidadActual / maxima);
        if (factor <= 0f)
            return;

        bool agachado = controlador != null && controlador.EstaAgachado;
        float dano = (agachado ? danoHumoAgachado : danoHumoDePie) * factor;
        AplicarDano(dano * Time.deltaTime);
    }

    void ActualizarTextoVida()
    {
        if (textoVida != null)
            textoVida.text = Mathf.Clamp(Mathf.CeilToInt(vida), 0, Mathf.CeilToInt(vidaMaxima)).ToString();
    }

    void AplicarDano(float dano)
    {
        if (derrotado)
            return;

        vida -= dano;
        if (barraVida != null)
            barraVida.value = vida;
        ActualizarTextoVida();
        if (vida <= 0f)
            Perder();
    }

    void MostrarQuemadura(bool ardiendo)
    {
        if (pantallaRoja == null)
            return;

        float alfa = (1f - vida / vidaMaxima) * 0.5f;
        if (ardiendo)
            alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);

        Color color = pantallaRoja.color;
        color.a = alfa;
        pantallaRoja.color = color;

        if (llamasEnVista == null)
            return;

        if (ardiendo && !llamasEnVista.isPlaying)
        {
            llamasEnVista.Play();
            if (sonidoQuemadura != null)
                sonidoQuemadura.Play();
        }
        else if (!ardiendo && llamasEnVista.isPlaying)
        {
            llamasEnVista.Stop();
            if (sonidoQuemadura != null)
                sonidoQuemadura.Stop();
        }
    }

    void Perder()
    {
        derrotado = true;
        vida = 0f;
        ActualizarTextoVida();
        if (barraVida != null)
            barraVida.value = 0f;
        if (controlador != null)
            controlador.enabled = false;
        if (llamasEnVista != null)
            llamasEnVista.Stop();
        if (sonidoQuemadura != null)
            sonidoQuemadura.Stop();
        if (mensajeFinal != null)
            mensajeFinal.SetActive(true);
        AlMorir?.Invoke();
        Debug.Log("El jugador se quemó.");
    }
}
