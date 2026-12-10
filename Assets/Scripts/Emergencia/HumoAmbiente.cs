using UnityEngine;

public class HumoAmbiente : MonoBehaviour
{

    [SerializeField] Color colorHumo = new Color(0.35f, 0.35f, 0.35f);
    [SerializeField] float densidadMaxima = 0.055f;
    [SerializeField] float segundosHastaMaximo = 90f;

    bool activo;
    float factorVelocidad = 1f;

    public float DensidadMaxima => densidadMaxima;
    public float DensidadActual => RenderSettings.fogDensity;

    // Al cerrar la puerta de salida, el humo se frena (crece mas lento).
    public void FrenarHumo()
    {
        factorVelocidad = 0.35f;
    }

    public void Activar()
    {
        activo = true;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = colorHumo;
        RenderSettings.fogDensity = 0f;
    }

    void Update()
    {
        if (!activo)
        {
            return;
        }

        float paso = densidadMaxima / segundosHastaMaximo * factorVelocidad * Time.deltaTime;
        RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, densidadMaxima, paso);
    }
}
