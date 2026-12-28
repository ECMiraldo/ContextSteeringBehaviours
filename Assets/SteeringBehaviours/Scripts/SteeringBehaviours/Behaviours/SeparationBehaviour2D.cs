using UnityEngine;

/// <summary>Away from other agents (anything on the agent's own layer), more so the closer they are.</summary>
public class SeparationBehaviour2D : SteeringBehaviour2D
{
    // Pushes slightly to one side, so agents slide around things instead of bouncing straight back.
    private const int AngularOffset = 2;

    public override void AddSteering(CSAgent2D agent, SteeringMap map)
    {
        int resolution = agent.contextMap.Length;
        for (int i = 0; i < resolution; i++)
        {
            ContextMap cm = agent.contextMap[i];
            if (cm.hit == null || cm.hit.layer != agent.gameObject.layer) continue;

            int awayIndex = (i + resolution / 2 + AngularOffset) % resolution;
            map.AddInterest(awayIndex, 1f - cm.hitDistance / agent.data.detectionDistance);
        }
    }
}
