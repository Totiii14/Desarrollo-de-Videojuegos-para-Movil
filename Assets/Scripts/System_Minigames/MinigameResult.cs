using System;

// Se construye una sola vez, al morir/terminar el minijuego -- funciona mediante evento
[Serializable]
public readonly struct MinigameResult
{
    public readonly string MinigameID;
    public readonly int FinalScore;
    public readonly int CoinsCollected;
    public readonly float DurationInSeconds;
    public readonly bool WasSuccess;

    public MinigameResult(string minigameID, int finalScore, int coinsCollected, float durationInSeconds, bool wasSuccess)
    {
        MinigameID = minigameID;
        FinalScore = finalScore;
        CoinsCollected = coinsCollected;
        DurationInSeconds = durationInSeconds;
        WasSuccess = wasSuccess;
    }
}