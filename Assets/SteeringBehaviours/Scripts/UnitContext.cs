using System.Collections.Generic;
using UnityEngine;

public class UnitContext : MonoBehaviour 
{
    private static readonly List<UnitContext> active = new();
    /// <summary>Every enabled unit in the loaded scenes.</summary>
    public static IReadOnlyList<UnitContext> Active => active;

    public CSAgent2D agent;

    public float attackCooldown = 2;
    public float movementSpeed = 5;

    public float timeToNextAttack = 2;

    [Tooltip("Distance between centres at which the unit attacks. Two touching units are 1 apart.")]
    [Min(0f)] public float attackRange = 1.4f;
    [Tooltip("0 for units that don't attack.")]
    [Min(0)] public int attackDamage = 1;
    [Tooltip("Optional. With an arrow the unit shoots it; without one it hits the target directly.")]
    public Arrow arrowPrefab;
    public bool AttackReady => timeToNextAttack <= 0f;

    [Header("Aggro")]
    [Tooltip("The unit starts chasing its target within this distance.")]
    [Min(0f)] public float aggroRange = 6f;
    [Tooltip("The unit gives up once the target is further than this. Never less than the aggro range.")]
    [Min(0f)] public float loseAggroRange = 9f;

    public bool IsAggroed { get; private set; }

    private Rigidbody2D body;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    private void OnValidate()
    {
        loseAggroRange = Mathf.Max(loseAggroRange, aggroRange);
    }

    public void FixedUpdate()
    {
        agent.DetectContext();
        UpdateAggro();

        if (IsAggroed)
        {
            agent.desiredDirection = agent.data.contextSolver.SolveContext(this);
            transform.position += agent.desiredDirection * Time.deltaTime * movementSpeed;
        }
        else
        {
            StandStill();
        }

        if (!AttackReady) timeToNextAttack -= Time.deltaTime;
        else if (IsAggroed && !agent.Detour.IsBlocked && DistanceToTarget() <= attackRange) Attack();
    }

    private void Attack()
    {
        if (attackDamage <= 0) return;
        timeToNextAttack = attackCooldown;

        if (arrowPrefab != null)
        {
            Arrow arrow = Instantiate(arrowPrefab, transform.position, Quaternion.identity);
            arrow.Launch(agent.desire.position - transform.position, attackDamage);
        }
        else if (agent.desire.TryGetComponent(out HealthComponent health))
        {
            health.TakeDamage(attackDamage);
        }
    }

    private float DistanceToTarget() => Vector2.Distance(transform.position, agent.desire.position);

    private void UpdateAggro()
    {
        if (agent.desire == null)
        {
            IsAggroed = false;
            return;
        }

        // Two ranges, so a target standing on the edge doesn't make the unit flicker on and off.
        float range = IsAggroed ? loseAggroRange : aggroRange;
        IsAggroed = DistanceToTarget() <= range;
    }

    private void StandStill()
    {
        agent.ClearDesires();
        // The body has no damping, so a bump would otherwise send an idle unit drifting away.
        if (body == null) return;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, loseAggroRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
