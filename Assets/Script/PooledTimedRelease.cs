using UnityEngine;

public class PooledTimedRelease : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.05f;
    private float timer;

    private void OnEnable()
    {
        timer = lifetime;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
            PoolManager.Instance.Release(gameObject);
    }
}
