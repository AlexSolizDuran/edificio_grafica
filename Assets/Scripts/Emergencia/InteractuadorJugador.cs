using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Busca objetos interactuables con un raycast desde la camara y, al pulsar E,
// ejecuta su accion. Muestra el texto de ayuda en el HUD.
public class InteractuadorJugador : MonoBehaviour
{
    [SerializeField] Transform camara;
    [SerializeField] float distanciaInteractuar = 5.5f;
    [SerializeField] TMP_Text textoPrompt;

    IInteractuable interactuableActual;

    void Awake()
    {
        if (camara == null && Camera.main != null)
            camara = Camera.main.transform;
    }

    void Update()
    {
        interactuableActual = BuscarInteractuable();

        if (textoPrompt != null)
        {
            bool mostrar = interactuableActual != null;
            if (textoPrompt.gameObject.activeSelf != mostrar)
                textoPrompt.gameObject.SetActive(mostrar);
            if (mostrar)
                textoPrompt.text = interactuableActual.TextoPrompt;
        }

        if (interactuableActual != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            interactuableActual.Interactuar();
    }

    IInteractuable BuscarInteractuable()
    {
        Transform origen = camara != null ? camara : transform;
        Vector3 direccion = camara != null ? camara.forward : transform.forward;

        if (Physics.Raycast(origen.position, direccion, out RaycastHit hit, distanciaInteractuar))
        {
            var interactuable = hit.collider.GetComponentInParent<IInteractuable>();
            if (interactuable != null && interactuable.PuedeInteractuar())
                return interactuable;
        }
        return null;
    }
}
