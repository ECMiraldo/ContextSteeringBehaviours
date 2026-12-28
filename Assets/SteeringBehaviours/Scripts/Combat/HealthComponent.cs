using System;
using UnityEngine;

/// <summary>
/// Hit points for anything that can be damaged. Destroys the object when they run out,
/// unless something listening to <see cref="Died"/> restores them.
/// </summary>
public class HealthComponent : MonoBehaviour
{
    [Tooltip("With 1, any hit kills.")]
    [SerializeField, Min(1)] private int maxHealth = 1;

    public int MaxHealth => maxHealth;
    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;

    public event Action<HealthComponent> Died;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        if (!IsDead) return;

        Died?.Invoke(this);
        if (IsDead) Destroy(gameObject);
    }

    public void RestoreFullHealth()
    {
        CurrentHealth = maxHealth;
    }
}
