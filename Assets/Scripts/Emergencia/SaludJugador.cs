using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// La vida del jugador. El fuego lo prende (pierde vida poco a poco, pantalla
// roja y llamas en vista). El humo también daña: más rápido de pie que agachado.
// Si la vida llega a 0, pierde.
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 20f;
    [SerializeField] float segundosEnLlamas = 2f;

    [Header("Daño por humo")]
    [SerializeField] float danoHumoDePie = 6f;
    [SerializeField] float danoHumoAgachado = 2f;

    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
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

        float maxima = Mathf.Max(0.0001f, humoAmbiente.DensidadMaxima);
        float factor = Mathf.Clamp01(humoAmbiente.DensidadActual / maxima);
        if (factor <= 0f)
            return;

        bool agachado = controlador != null && controlador.EstaAgachado;
        float dano = (agachado ? danoHumoAgachado : danoHumoDePie) * factor;
        AplicarDano(dano * Time.deltaTime);
    }

    void AplicarDano(float dano)
    {
        if (derrotado)
            return;

        vida -= dano;
        if (barraVida != null)
            barraVida.value = vida;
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
