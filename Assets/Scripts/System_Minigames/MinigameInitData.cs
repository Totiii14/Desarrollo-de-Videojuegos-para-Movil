using System;
using UnityEngine;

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