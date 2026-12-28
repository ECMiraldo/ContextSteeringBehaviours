using System;
using UnityEngine;

/// <summary>Stays around a distance from the target: approaches when too far, backs off when too close.</summary>
[Serializable]
public class KeepDistanceBehaviour2D : SteeringBehaviour2D
{
    [Min(0f)] public float preferredDistance = 5f;
    [Tooltip("The further off the preferred distance, the stronger the pull. It is at full strength this far off.")]
    [Min(0.01f)] public float softness = 1f;

    public override void AddSteering(CSAgent2D agent, SteeringMap map)
    {
        if (agent.desire == null) return;

        Vector2 toTarget = agent.desire.position - agent.transform.position;
        float error = toTarget.magnitude - preferredDistance;
        float strength = Mathf.Clamp01(Mathf.Abs(error) / softness);
        Vector2 wanted = toTarget.normalized * Mathf.Sign(error);

        for (int i = 0; i < agent.contextMap.Length; i++)
            map.AddInterest(i, Vector2.Dot(agent.contextMap[i].direction, wanted) * strength);
    }
}
