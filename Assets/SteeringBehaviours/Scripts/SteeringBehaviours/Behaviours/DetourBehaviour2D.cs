using System;
using UnityEngine;

/// <summary>Goes around a wall that blocks the target by following it, on the side the agent remembers.</summary>
[Serializable]
public class DetourBehaviour2D : SteeringBehaviour2D
{
    [Tooltip("Distance to keep from the wall while following it.")]
    [Min(0f)] public float wallDistance = 1f;

    public override void AddSteering(CSAgent2D agent, SteeringMap map)
    {
        if (agent.desire == null) return;

        Vector2 heading = (agent.desire.position - agent.transform.position).normalized;
        // Until a side is chosen, just walk up to the wall.
        if (agent.Detour.Side != 0 && agent.TryFindNearestWall(out Vector2 toWall, out float distance))
        {
            Vector2 along = Vector2.Perpendicular(toWall) * agent.Detour.Side;
            // Also pulls back in when drifting off, which is what carries the agent around the end of a wall.
            heading = (along + toWall * Mathf.Clamp(distance - wallDistance, -1f, 1f)).normalized;
        }

        for (int i = 0; i < agent.contextMap.Length; i++)
            map.AddInterest(i, Vector2.Dot(agent.contextMap[i].direction, heading));
    }
}
