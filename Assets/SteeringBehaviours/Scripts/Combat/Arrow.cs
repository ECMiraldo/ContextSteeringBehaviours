using UnityEngine;

/// <summary>Flies straight along its local +X. Hurts the player, passes through units and stops at walls.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Arrow : MonoBehaviour
{
    [SerializeField, Min(0f)] private float speed = 9f;
    [SerializeField, Min(0f)] private float lifetime = 3f;

    private int damage;

    public void Launch(Vector2 direction, int damage)
    {
        this.damage = damage;
        transform.right = direction;
        GetComponent<Rigidbody2D>().linearVelocity = direction.normalized * speed;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger || other.TryGetComponent(out UnitContext _)) return;

        if (other.TryGetComponent(out HealthComponent health)) health.TakeDamage(damage);
        Destroy(gameObject);
    }
}
