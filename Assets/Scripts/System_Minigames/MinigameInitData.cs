using System;
using UnityEngine;

/// <summary>
/// Payload de inicialización que el MinigameManager entrega al controlador del
/// minijuego. Es un readonly struct: se pasa por valor, sin allocation en heap,
/// y es inmutable una vez construido.
/// </summary>
[Serializable]
public readonly struct MinigameInitData
{
    public readonly string MinigameID;
    public readonly float DifficultyMultiplier;
    public readonly GameObject VisualPuppetPrefab;

    public MinigameInitData(string minigameID, float difficultyMultiplier, GameObject visualPuppetPrefab)
    {
        MinigameID = minigameID;
        DifficultyMultiplier = difficultyMultiplier;
        VisualPuppetPrefab = visualPuppetPrefab;
    }
}