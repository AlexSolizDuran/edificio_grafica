/// <summary>
/// Algo con lo que el jugador puede interactuar con E (puertas, extintor,
/// personas rescatables). Lo busca InteractuadorJugador por raycast.
/// </summary>
public interface IInteractuable
{
    bool PuedeInteractuar();
    string TextoPrompt { get; }
    void Interactuar();
}
