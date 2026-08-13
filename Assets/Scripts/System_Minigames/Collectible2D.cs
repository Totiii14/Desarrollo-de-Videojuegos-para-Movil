using UnityEngine;
using DG.Tweening;

public class Collectible2D : MonoBehaviour
{
    [Header("Valor y Tipo")]
    [SerializeField] private int coinValue = 1;

    [Header("Game Feel / Juice")]
    [SerializeField] private GameObject collectionVfxPrefab;
    [SerializeField] private float rotationDuration = 2f;

    Tween idleRotateTween;

    void OnEnable()
    {
        transform.localScale = Vector3.one;

        // Animación pasiva continua de rotación
        idleRotateTween = transform.DORotate(new Vector3(0f, 360f, 0f), rotationDuration, RotateMode.FastBeyond360)
            .SetLoops(-1, LoopType.Restart)
            .SetEase(Ease.Linear);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        Debug.Log("HOLAAAAA");

        ICollectibleCollector targetCollector = null;

        if (!other.TryGetComponent(out targetCollector))
        {
            targetCollector = other.GetComponentInParent<ICollectibleCollector>();
        }

        if (targetCollector != null)
        {
            targetCollector.CollectCoin(coinValue);

            if (collectionVfxPrefab != null && PoolManager.Instance != null)
            {
                PoolManager.Instance.Spawn(collectionVfxPrefab, transform.position, Quaternion.identity);
            }

            // Game Feel: La moneda se encoge e infla (Pop) antes de ocultarse
            transform.DOKill();
            transform.DOScale(Vector3.zero, 0.15f)
                .SetEase(Ease.InBack)
                .OnComplete(DespawnSelf);
        }
    }

    void DespawnSelf()
    {
        gameObject.SetActive(false);
    }

    void OnDisable()
    {
        transform.DOKill(); // Blindaje de seguridad para objetos pooleados
    }
}