using UnityEngine;

// Cambia el estado de una señal de salida en su material Shader Graph:
// 0 normal (verde), 1 emergencia (parpadea), 2 salida bloqueada (roja).
public class SenalSalidaEstado : MonoBehaviour
{
    public const int EstadoNormal = 0;
    public const int EstadoEmergencia = 1;
    public const int EstadoBloqueada = 2;

    [SerializeField] Renderer panelRenderer;

    Material materialInstancia;

    void Awake()
    {
        if (panelRenderer == null)
        {
            var panel = transform.Find("Panel");
            if (panel != null)
                panelRenderer = panel.GetComponent<Renderer>();
        }

        if (panelRenderer != null && panelRenderer.sharedMaterial != null)
        {
            materialInstancia = new Material(panelRenderer.sharedMaterial);
            panelRenderer.sharedMaterial = materialInstancia;
        }
    }

    public void CambiarEstado(int estado)
    {
        if (materialInstancia != null && materialInstancia.HasProperty("_Estado"))
            materialInstancia.SetFloat("_Estado", estado);
    }

    public void PonerEnEmergencia() => CambiarEstado(EstadoEmergencia);
    public void PonerBloqueada() => CambiarEstado(EstadoBloqueada);
    public void PonerNormal() => CambiarEstado(EstadoNormal);
}
