using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class DeckViewportAnchor : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private Camera targetCamera;

    [Header("Alineación con Viewport")]
    [Tooltip("Distancia en unidades de mundo desde el borde inferior absoluto de la pantalla hacia arriba.")]
    [SerializeField] private float marginFromBottom = 1.5f;

    [Tooltip("Espaciado horizontal uniforme entre los slots.")]
    [SerializeField] private float slotSpacing = 2.2f;

    [Header("Slots")]
    [SerializeField] private Transform[] slots;

    private Coroutine alignRoutine;

    void Start()
    {
        // Fuerza una sincronización limpia al inicio esperando a que el viewport esté listo
        ForceSyncWithViewport();
    }

    public void ForceSyncWithViewport()
    {
        if (alignRoutine != null) StopCoroutine(alignRoutine);
        alignRoutine = StartCoroutine(DeferredAlignRoutine());
    }

    private IEnumerator DeferredAlignRoutine()
    {
        // Espera a que termine el frame de renderizado actual para garantizar que el aspect ratio y la cámara estén calculados
        yield return new WaitForEndOfFrame();
        AlignDeckToViewport();
        alignRoutine = null;
    }

    public void AlignDeckToViewport()
    {
        if (!ValidateDependencies()) return;

        float camY = targetCamera.transform.position.y;
        float orthoSize = targetCamera.orthographicSize;
        float bottomEdgeY = camY - orthoSize;

        Vector3 deckPos = transform.position;
        deckPos.x = targetCamera.transform.position.x;
        deckPos.y = bottomEdgeY + marginFromBottom;
        transform.position = deckPos;

        int count = slots.Length;
        float startX = -(count - 1) * slotSpacing * 0.5f;

        for (int i = 0; i < count; i++)
        {
            if (slots[i] == null) continue;
            slots[i].localPosition = new Vector3(startX + (i * slotSpacing), 0f, 0f);
        }
    }

    private bool ValidateDependencies()
    {
        if (targetCamera == null || !targetCamera.orthographic) return false;
        if (slots == null || slots.Length == 0) return false;
        return true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (targetCamera != null && targetCamera.orthographic)
        {
            AlignDeckToViewport();
        }
    }
#endif
}