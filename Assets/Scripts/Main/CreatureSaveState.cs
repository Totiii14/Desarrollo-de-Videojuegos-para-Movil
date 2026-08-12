[System.Serializable]
public struct CreatureSaveState
{
    public float hunger;
    public float energy;
    public float affinity;
    public bool isSleeping;
    public int level;
    public float xp;

    public static CreatureSaveState Default => new CreatureSaveState
    {
        hunger = 80f,
        energy = 80f,
        affinity = 50f,
        isSleeping = false,
        level = 1,
        xp = 0f
    };
}
