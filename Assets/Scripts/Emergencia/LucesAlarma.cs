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
        // Al empezar: luces normales encendidas, balizas y luces de
        // emergencia apagadas hasta que suene la alarma.
        if (luces != null)
        {
            foreach (Light luz in luces)
                if (luz != null) luz.enabled = false;
        }
        if (lucesEmergencia != null)
        {
            foreach (Light luz in lucesEmergencia)
                if (luz != null) luz.enabled = false;
        }
    }

    public void Activar()
    {
        activas = true;
        if (sol != null)
            sol.intensity = intendidadSolEmergencia;

        RenderSettings.ambientIntensity = intensidadCieloEmergencia;
        DynamicGI.UpdateEnvironment();

        if (luces != null)
        {
            foreach (Light luz in luces)
                if (luz != null) luz.enabled = true;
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
        if (luces == null)
            return;
        foreach (Light luz in luces)
        {
            if (luz != null)
                luz.intensity = latido * intensidadMaxima;
        }
    }
}
