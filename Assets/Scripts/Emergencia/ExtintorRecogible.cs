using UnityEngine;

// El extintor colocado en el mundo. Con E pasa a manos del jugador.
public class ExtintorRecogible : MonoBehaviour, IInteractuable
{
    bool recogido;

    public bool PuedeInteractuar() => !recogido;
    public string TextoPrompt => "E: Recoger extintor";

    public void Interactuar()
    {
        var jugador = FindObjectOfType<ExtintorJugador>();
        if (jugador == null)
            return;

        recogido = true;
        jugador.Recoger(gameObject);
    }
}
