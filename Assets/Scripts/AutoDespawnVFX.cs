using UnityEngine;

public class AutoDespawnVFX : MonoBehaviour
{
    [SerializeField] private ParticleSystem particleSys;

    void OnEnable()
    {
        if (particleSys != null) particleSys.Play();
    }

    void Update()
    {
        // Se auto-devuelve al pool cuando la partícula termina de emitir
        if (particleSys != null && !particleSys.IsAlive(true))
        {
            if (PoolManager.Instance != null)
                PoolManager.Instance.Despawn(gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}