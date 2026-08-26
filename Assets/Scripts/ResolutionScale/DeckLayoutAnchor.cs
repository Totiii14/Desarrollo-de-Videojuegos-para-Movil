using UnityEngine;

[DisallowMultipleComponent]
public class DeckLayoutAnchor : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform boardTransform;

    [Header("Alineación Relativa")]
    [Tooltip("Distancia en unidades locales por debajo del borde inferior del tablero.")]
    [SerializeField] private float verticalOffset = 1.8f;
    [Tooltip("Espaciado horizontal entre slots.")]
    [SerializeField] private float slotSpacing = 2.4f;

    [SerializeField] private Transform[] slots;

    public void AlignDeck()
    {
        if (boardTransform == null || slots == null || slots.Length == 0) return;

        // Posicionar el Deck_Root debajo del tablero
        Vector3 deckPos = boardTransform.position;
        deckPos.y -= verticalOffset;
        transform.position = deckPos;

        // Distribuir los slots de forma simétrica
        int count = slots.Length;
        float startX = -(count - 1) * slotSpacing * 0.5f;

        for (int i = 0; i < count; i++)
        {
            if (slots[i] == null) continue;
            slots[i].localPosition = new Vector3(startX + (i * slotSpacing), 0f, 0f);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        AlignDeck();
    }
#endif
}