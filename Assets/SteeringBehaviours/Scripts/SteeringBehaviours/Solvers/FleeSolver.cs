using System.Collections.Generic;
using UnityEngine;

/// <summary>Only ever runs away from the target.</summary>
[CreateAssetMenu(menuName = "SteeringBehaviours/ContextSolver/FleeSolver")]
public class FleeSolver : SteeringContextSolver
{
    public FleeBehaviour2D fleeBehaviour = new() { safeDistance = 8f };
    public float fleeWeight = 1f;
    public SeparationBehaviour2D separationBehaviour = new();
    public float separationWeight = 0.4f;

    public override List<ActiveBehaviour> GetBehaviours(UnitContext context)
    {
        return new()
        {
            new ActiveBehaviour(fleeBehaviour, fleeWeight),
            new ActiveBehaviour(separationBehaviour, separationWeight)
        };
    }
}
