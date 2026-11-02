using UnityEngine;

[CreateAssetMenu(fileName = "Anim_Clip", menuName = "Criaturas/Animaciones/Clip")]
public class SpriteAnimationData : ScriptableObject
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 12f;
    [SerializeField] private bool isLooping = true;

    public Sprite[] Frames => frames;
    public float FramesPerSecond => framesPerSecond;
    public bool IsLooping => isLooping;
    public int FrameCount => frames != null ? frames.Length : 0;
}