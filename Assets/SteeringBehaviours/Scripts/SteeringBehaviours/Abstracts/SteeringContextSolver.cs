using UnityEngine;
using System.Collections.Generic;

public abstract class SteeringContextSolver : ScriptableObject
{
    private List<ActiveBehaviour> behaviours = new();
    private readonly SteeringMap map = new();

    /// <summary>
    /// Adds the behaviours this unit should run right now, with their weights. Order doesn't matter.
    /// The debug overlay reads the same list, so it always shows what the solver really uses.
    /// </summary>
    public abstract List<ActiveBehaviour> GetBehaviours(UnitContext context);

    /// <summary>Returns the direction to move in. Its length (0 to 1) is how much the unit wants to move.</summary>
    public Vector3 SolveContext(UnitContext context)
    {
        CSAgent2D agent = context.agent;
        ContextMap[] contextMap = agent.contextMap;
        // desiredDirection is kept until the end: behaviours may read it to know where the agent was heading.
        for (int i = 0; i < contextMap.Length; i++)
            contextMap[i].desire = 0f;

        behaviours = GetBehaviours(context);
        foreach (ActiveBehaviour active in behaviours)
        {
            if (active.weight <= 0f) continue;

            map.Reset(contextMap.Length);
            active.behaviour.AddSteering(agent, map);
            for (int i = 0; i < contextMap.Length; i++)
                contextMap[i].desire += map[i] * active.weight;
        }

        Vector3 desiredDirection = Vector3.zero;
        foreach (ContextMap cm in contextMap)
            desiredDirection += cm.direction * Mathf.Max(0f, cm.value);

        // Not normalized, so a faint interest is a slow drift instead of a full speed run.
        return Vector3.ClampMagnitude(desiredDirection, 1f);
    }
}
