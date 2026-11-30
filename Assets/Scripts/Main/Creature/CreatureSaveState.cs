// La "foto" de los stats de una mascota. La colección guarda una por especie
// y el SaveManager las escribe en el archivo de guardado.
[System.Serializable]
public struct CreatureSaveState
{
    public float hunger;
    public float energy;
    public float affinity;
    public int level;
    public float xp;

    // Cómo arranca una mascota nueva
    public static CreatureSaveState Default => new CreatureSaveState
    {
        hunger = 80f,
        energy = 80f,
        affinity = 50f,
        level = 1,
        xp = 0f
    };
}
