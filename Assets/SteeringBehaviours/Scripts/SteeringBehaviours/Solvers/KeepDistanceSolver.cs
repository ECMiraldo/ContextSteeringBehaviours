using System.Collections.Generic;
using UnityEngine;

/// <summary>Holds a distance from the target. Meant for units that shoot.</summary>
[CreateAssetMenu(menuName = "SteeringBehaviours/ContextSolver/KeepDistanceSolver")]
public class KeepDistanceSolver : SteeringContextSolver
{
    public KeepDistanceBehaviour2D keepDistanceBehaviour = new();
    public float keepDistanceWeight = 1f;
    public DetourBehaviour2D detourBehaviour = new();
    public float detourWeight = 1f;
    public SeparationBehaviour2D separationBehaviour = new();
    public float separationWeight = 0.2f;

    public override List<ActiveBehaviour> GetBehaviours(UnitContext context)
    {
        float blocked = context.agent.Detour.Blend;
        return new()
        {
            new ActiveBehaviour(keepDistanceBehaviour, keepDistanceWeight * (1f - blocked)),
            new ActiveBehaviour(detourBehaviour, detourWeight * blocked),
            new ActiveBehaviour(separationBehaviour, separationWeight)                    
        };
    }
}
