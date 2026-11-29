using UnityEngine;

[CreateAssetMenu(fileName = "AnimSet_Especie", menuName = "Criaturas/Animaciones/Animation Set")]
public class CreatureAnimationSet : ScriptableObject
{
    [Header("Estados de la Base")]
    public SpriteAnimationData idle;
    [Tooltip("Idle alternativo cuando la criatura tiene los stats bajos.")]
    public SpriteAnimationData idleHurt;
    public SpriteAnimationData eat;
    public SpriteAnimationData sleep;
    public SpriteAnimationData pet;

    [Header("Estados de Locomoción")]
    public SpriteAnimationData run;
    public SpriteAnimationData jump;
    public SpriteAnimationData fly;
}