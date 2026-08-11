using System;

/// <summary>
/// Resultado inmutable de una partida. Se construye una sola vez, al morir/terminar
/// el minijuego, y se propaga vía evento — nunca se allocan resultados intermedios.
/// </summary>
[Serializable]
public readonly struct MinigameResult
{
    public readonly string MinigameID;
    public readonly int FinalScore;
    public readonly float DurationInSeconds;
    public readonly bool WasSuccess;

    public MinigameResult(string minigameID, int finalScore, float durationInSeconds, bool wasSuccess)
    {
        MinigameID = minigameID;
        FinalScore = finalScore;
        DurationInSeconds = durationInSeconds;
        WasSuccess = wasSuccess;
    }
}