[System.Serializable]
public struct CreatureSaveState
{
    public float hunger;
    public float energy;
    public float affinity;
    public bool isSleeping;

    public static CreatureSaveState Default => new CreatureSaveState
    {
        hunger = 80f,
        energy = 80f,
        affinity = 50f,
        isSleeping = false
    };
}
