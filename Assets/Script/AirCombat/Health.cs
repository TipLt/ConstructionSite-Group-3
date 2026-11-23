using UnityEngine;

/// <summary>
/// Simple health pool. Fires events on damage and death, spawns an explosion
/// and destroys the owning root GameObject when health reaches zero.
/// </summary>
public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;

    public float MaxHealth    => maxHealth;
    public float CurrentHealth { get; private set; }
    public bool  IsAlive       => CurrentHealth > 0f;

    /// <summary>Invoked with (currentHealth, maxHealth) after every hit.</summary>
    public event System.Action<float, float> Damaged;

    /// <summary>Invoked once when this object dies, with the damaging source (may be null).</summary>
    public event System.Action<GameObject> Died;

    private bool deathHandled;

    private void Start()
    {
        CurrentHealth = maxHealth;
    }

    // IDamageable implementation (no source)
    public void TakeDamage(float amount) => TakeDamage(amount, null);

    public void TakeDamage(float amount, GameObject source = null)
    {
        if (!IsAlive || amount <= 0f) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        Damaged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0f)
            Die(source);
    }

    private void Die(GameObject source)
    {
        if (deathHandled) return;
        deathHandled = true;

        Died?.Invoke(source);
        ExplosionHelper.Spawn(transform.position, 1.8f);
        Destroy(transform.root.gameObject);
    }
}
