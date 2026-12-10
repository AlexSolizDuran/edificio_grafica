using System;
using UnityEngine;

public class LucesAlarma : MonoBehaviour
{
    [SerializeField] Light[] luces;
    [Header("Iluminación de emergencia")]
    [SerializeField] Light[] lucesNormales;
    [SerializeField] Light[] lucesEmergencia;
    [SerializeField] Light sol;
    [SerializeField] float intensidadMaxima = 4f;
    [SerializeField] float velocidad = 2f;
    [SerializeField] float intendidadSolEmergencia = 0.4f;
    [SerializeField] float intensidadCieloEmergencia = 0.3f;

    bool activas;

    void Awake()
    {
        foreach (Light luz in luces)
        {
            luz.enabled = false;
        }
    }

    public void Activar()
    {
        activas = true;
        sol.intensity = intendidadSolEmergencia;

        RenderSettings.ambientIntensity = intensidadCieloEmergencia;
        DynamicGI.UpdateEnvironment();

        foreach (Light luz in luces)
        {
            luz.enabled = true;
        }

        // Se cortan las luces normales y quedan solo las de emergencia.
        if (lucesNormales != null)
        {
            foreach (Light luz in lucesNormales)
            {
                if (luz != null) luz.enabled = false;
            }
        }
        if (lucesEmergencia != null)
        {
            foreach (Light luz in lucesEmergencia)
            {
                if (luz != null) luz.enabled = true;
            }
        }
    }

    void Update()
    {
        if (!activas)
        {
            return;
        }

        float latido = Mathf.PingPong(Time.time * velocidad, 1f);
        foreach (Light luz in luces)
        {
            luz.intensity = latido * intensidadMaxima;
        }
    }
}
