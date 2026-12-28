using UnityEngine;

/// <summary>Towards the target, skipping directions where something stands in the way.</summary>
public class SeekBehaviour2D : SteeringBehaviour2D
{
    public override void AddSteering(CSAgent2D agent, SteeringMap map)
    {
        if (agent.desire == null) return;

        Vector2 toTarget = agent.desire.position - agent.transform.position;
        float targetDistance = toTarget.magnitude;
        Vector2 targetDirection = toTarget.normalized;

        for (int i = 0; i < agent.contextMap.Length; i++)
        {
            ContextMap cm = agent.contextMap[i];
            // A wall behind the target doesn't block the way to it.
            bool blocked = cm.hit != null && cm.hit != agent.desire.gameObject && cm.hitDistance < targetDistance;
            if (!blocked) map.AddInterest(i, Vector2.Dot(cm.direction, targetDirection));
        }
    }
}
