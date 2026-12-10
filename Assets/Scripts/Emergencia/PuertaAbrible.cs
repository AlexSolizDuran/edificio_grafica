using UnityEngine;

// Puerta con bisagra en el pivot del prefab.
// La hoja cuelga del borde inicial (+Z local) y al abrir gira hacia el
// interior del aula (-X local), con la bisagra pegada al lado de la pared.
// Interactuable con E a traves de InteractuadorJugador.
public class PuertaAbrible : MonoBehaviour, IInteractuable
{
    [SerializeField] float anguloAbierta = -95f;
    [SerializeField] float velocidadRotacion = 160f;

    [Header("Misión: puerta de salida")]
    [SerializeField] bool esPuertaPrincipal;

    public bool EstaAbierta { get; private set; }
    public bool EsPuertaPrincipal => esPuertaPrincipal;

    float anguloActual;
    float anguloObjetivo;

    void Update()
    {
        anguloActual = Mathf.MoveTowards(anguloActual, anguloObjetivo, velocidadRotacion * Time.deltaTime);
        transform.localRotation = Quaternion.Euler(0f, anguloActual, 0f);
    }

    public void AlternarPuerta()
    {
        if (EstaAbierta) Cerrar(); else Abrir();
    }

    public void Abrir()
    {
        EstaAbierta = true;
        anguloObjetivo = anguloAbierta;
    }

    public void Cerrar()
    {
        EstaAbierta = false;
        anguloObjetivo = 0f;
        if (esPuertaPrincipal && GestorMisiones.Instancia != null)
            GestorMisiones.Instancia.RegistrarPuertaCerrada();
    }

    // --- IInteractuable ---

    public bool PuedeInteractuar() => true;
    public string TextoPrompt => EstaAbierta ? "E: Cerrar puerta" : "E: Abrir puerta";
    public void Interactuar() => AlternarPuerta();
}
