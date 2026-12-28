using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(menuName = "SteeringBehaviours/ContextSolver/BasicSolver")]
public class BasicSolver : SteeringContextSolver
{
    public SeekBehaviour2D seekBehaviour = new();
    public float seekWeight;
    public DetourBehaviour2D detourBehaviour = new();
    public float detourWeight = 1f;
    public SeparationBehaviour2D separationBehaviour = new();
    [FormerlySerializedAs("fleeWeight")] public float separationWeight;

    public override List<ActiveBehaviour> GetBehaviours(UnitContext context)
    {
        float blocked = context.agent.Detour.Blend;
        return new()
        {
            new ActiveBehaviour(seekBehaviour, seekWeight * (1f - blocked)),
            new ActiveBehaviour(detourBehaviour, detourWeight * blocked),
            new ActiveBehaviour(separationBehaviour, separationWeight)
        };
    }
}
