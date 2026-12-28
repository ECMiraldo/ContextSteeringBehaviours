using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>Swings the sword on left click and damages whatever is in front of the player during the slash.</summary>
public class SwordAttack : MonoBehaviour
{
    private static readonly int AttackTrigger = Animator.StringToHash("Attack");

    public Animator swordAnimator;
    [Tooltip("Seconds between swings. Keep it at least as long as the swing animation.")]
    [SerializeField, Min(0f)] private float cooldown = 0.4f;

    [Header("Damage")]
    [SerializeField, Min(1)] private int damage = 1;
    [Tooltip("Reach from the player's centre. The sword tip is at 1.6.")]
    [SerializeField, Min(0f)] private float range = 1.6f;
    [Tooltip("Width of the slash in degrees, centred on where the player is facing.")]
    [SerializeField, Range(0f, 360f)] private float arc = 170f;
    [Tooltip("When the slash starts and ends, in seconds from the click. Matches the swing animation.")]
    [SerializeField] private Vector2 slashTime = new Vector2(0.07f, 0.2f);

    private readonly List<Collider2D> overlaps = new();
    private readonly HashSet<HealthComponent> alreadyHit = new();
    private float nextAttackTime;

    private void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (swordAnimator == null || Time.time < nextAttackTime) return;
        // Clicking a UI button is not an attack.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        nextAttackTime = Time.time + cooldown;
        swordAnimator.SetTrigger(AttackTrigger);
        StartCoroutine(Slash());
    }

    private IEnumerator Slash()
    {
        alreadyHit.Clear();
        float start = Time.time;
        yield return new WaitForSeconds(slashTime.x);

        // Always checks at least once, even if a slow frame skips the whole slash.
        do
        {
            DamageTargetsInArc();
            yield return null;
        } while (Time.time < start + slashTime.y);
    }

    private void DamageTargetsInArc()
    {
        Vector2 origin = transform.position;
        ContactFilter2D everything = new ContactFilter2D().NoFilter();
        Physics2D.OverlapCircle(origin, range, everything, overlaps);

        foreach (Collider2D target in overlaps)
        {
            if (target.gameObject == gameObject) continue;
            if (!target.TryGetComponent(out HealthComponent health)) continue;

            Vector2 toTarget = (Vector2)target.bounds.center - origin;
            if (Vector2.Angle(transform.right, toTarget) > arc * 0.5f) continue;

            if (alreadyHit.Add(health)) health.TakeDamage(damage);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 from = Quaternion.Euler(0f, 0f, -arc * 0.5f) * transform.right * range;
        Vector3 to = Quaternion.Euler(0f, 0f, arc * 0.5f) * transform.right * range;
        Gizmos.DrawLine(transform.position, transform.position + from);
        Gizmos.DrawLine(transform.position, transform.position + to);
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
