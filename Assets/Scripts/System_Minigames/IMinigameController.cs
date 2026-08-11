using System;

/// <summary>
/// Contrato que debe implementar el controlador raíz de CUALQUIER minijuego
/// (Flappy Bird, futuros minijuegos, etc). El MinigameManager sólo conoce esta
/// interfaz: nunca referencia tipos concretos de gameplay -> desacoplamiento total.
/// </summary>
public interface IMinigameController
{
    /// <summary>
    /// Se dispara UNA vez, cuando la partida termina (muerte, victoria, timeout...).
    /// El MinigameManager se suscribe a este evento tras la carga de la escena.
    /// </summary>
    event Action<MinigameResult> OnMinigameCompleted;

    /// <summary>Prepara el estado interno del minijuego (score, timers, física) sin arrancarlo.</summary>
    void Initialize(MinigameInitData data);

    /// <summary>Arranca la simulación/gameplay (spawn de obstáculos, input habilitado, etc).</summary>
    void StartMinigame();

    /// <summary>Detiene toda la simulación (spawners, input) de forma segura antes del descarte de escena.</summary>
    void EndMinigame();
}