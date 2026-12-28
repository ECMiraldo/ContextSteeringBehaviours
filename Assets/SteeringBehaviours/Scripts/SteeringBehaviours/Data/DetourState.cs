using UnityEngine;

/// <summary>
/// What one agent remembers about getting around a wall: whether its target is blocked, and which way round it chose.
/// Without that memory it would dither in front of a long wall, because both ways look equally good.
/// </summary>
public class DetourState
{
    private const float BodyRadius = 0.35f;     // a bit slimmer than a unit, so hugging a wall doesn't count as blocked
    private const float BlendSpeed = 5f;        // full swap between Seek and Detour in 0.2 seconds
    private const float EngageDistance = 1.8f;  // walks up to the wall before choosing a side
    private const float ForgetDelay = 0.5f;     // a short glimpse past a corner doesn't reset the side
    private const float FirstPatience = 6f;

    private float clearTime;
    private float sideTime;
    private float patience = FirstPatience;

    /// <summary>A wall is between the agent and its target.</summary>
    public bool IsBlocked { get; private set; }
    /// <summary>0 when the way is clear, 1 when blocked, smooth in between. Solvers use it to shift weights.</summary>
    public float Blend { get; private set; }
    /// <summary>1 keeps the wall on the right, -1 on the left, 0 when not going around anything.</summary>
    public int Side { get; private set; }

    public void Update(CSAgent2D agent, float deltaTime)
    {
        RaycastHit2D wall = default;
        if (agent.desire != null)
        {
            Vector2 position = agent.transform.position;
            Vector2 toTarget = (Vector2)agent.desire.position - position;
            wall = Physics2D.CircleCast(position, BodyRadius, toTarget, toTarget.magnitude, agent.data.whatAreWalls);
        }

        IsBlocked = wall.collider != null;
        Blend = Mathf.MoveTowards(Blend, IsBlocked ? 1f : 0f, BlendSpeed * deltaTime);

        if (!IsBlocked)
        {
            clearTime += deltaTime;
            if (clearTime >= ForgetDelay) Side = 0;
            return;
        }

        clearTime = 0f;
        if (Side == 0)
        {
            if (wall.distance > EngageDistance) return;
            Side = ChooseSide(agent);
            sideTime = 0f;
            patience = FirstPatience;
            return;
        }

        sideTime += deltaTime;
        if (sideTime < patience) return;
        // This way isn't working. Try the other one, for longer, since it has to walk back first.
        Side = -Side;
        sideTime = 0f;
        patience *= 2f;
    }

    // The side with more open space towards the target; if they're even, the way the agent is already going.
    private static int ChooseSide(CSAgent2D agent)
    {
        Vector2 toTarget = (agent.desire.position - agent.transform.position).normalized;
        Vector2 left = Vector2.Perpendicular(toTarget);
        float balance = Vector2.Dot(agent.desiredDirection, left) * 0.5f;
        foreach (ContextMap cm in agent.contextMap)
        {
            if (Vector2.Dot(cm.direction, toTarget) <= 0f) continue;
            float open = cm.hit != null ? cm.hitDistance : agent.data.detectionDistance;
            balance += Vector2.Dot(cm.direction, left) * open;
        }
        return balance >= 0f ? 1 : -1;
    }
}
