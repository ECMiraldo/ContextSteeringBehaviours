using System.Collections.Generic;
using UnityEngine;

/// <summary>Closes in while the attack is ready and backs off while it is on cooldown.</summary>
[CreateAssetMenu(menuName = "SteeringBehaviours/ContextSolver/SkirmishSolver")]
public class SkirmishSolver : SteeringContextSolver
{
    public SeekBehaviour2D seekBehaviour = new();
    public float seekWeight = 0.85f;
    public DetourBehaviour2D detourBehaviour = new();
    public float detourWeight = 1f;
    public FleeBehaviour2D fleeBehaviour = new();
    public float fleeWeight = 1f;
    public SeparationBehaviour2D separationBehaviour = new();
    public float separationWeight = 0.2f;

    public override List<ActiveBehaviour> GetBehaviours(UnitContext context)
    {
        // Closing in and backing off work against each other, so only one of them runs at a time.
        float approach = context.AttackReady ? 1f : 0f;
        float blocked = context.agent.Detour.Blend;
        return new()
        {
            
            new ActiveBehaviour(seekBehaviour, seekWeight * approach * (1f - blocked)),
            new ActiveBehaviour(detourBehaviour, detourWeight * approach * blocked),   
            new ActiveBehaviour(fleeBehaviour, context.AttackReady ? 0f : fleeWeight),
            new ActiveBehaviour(separationBehaviour, separationWeight)                

        };
    }
}
