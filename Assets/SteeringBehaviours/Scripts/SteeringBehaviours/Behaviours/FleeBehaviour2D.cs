using System;
using UnityEngine;

/// <summary>
/// Keeps as far from the target as it can. It imagines short runs in every direction, straight and curved,
/// with the target chasing it, and starts the one that keeps the most distance. Walls end a run, so it goes
/// along them instead of into corners, and circles or slips past the target when it is running out of room.
/// </summary>
[Serializable]
public class FleeBehaviour2D : SteeringBehaviour2D
{
    private const float FadeWidth = 1f;
    private const int Steps = 8;
    private const float CaughtScore = 0.5f;
    // Total turn of an imagined run, in degrees.
    private static readonly float[] Turns = { 0f, 90f, -90f, 180f, -180f };

    [Tooltip("The agent stops backing off at this distance. Keep it below the unit's lose aggro range.")]
    [Min(0f)] public float safeDistance = 4.5f;
    [Tooltip("Distance to keep from walls, measured from the agent's centre.")]
    [Min(0f)] public float wallClearance = 1f;
    [Tooltip("How fast it expects to be chased, compared to its own speed. A bit pessimistic works best.")]
    [Min(0f)] public float chaseSpeed = 1.2f;
    [Tooltip("How much better another run must be, in units of distance, before it changes direction.")]
    [Min(0f)] public float commitment = 1.5f;

    public override void AddSteering(CSAgent2D agent, SteeringMap map)
    {
        if (agent.desire == null) return;

        Vector2 position = agent.transform.position;
        Vector2 threat = agent.desire.position;
        float strength = Mathf.Clamp01((safeDistance - Vector2.Distance(position, threat)) / FadeWidth);
        if (strength <= 0f) return;

        Vector2 bestDirection = FindBestRun(agent, threat, chaseSpeed, out float bestScore);
        // Every run ends with it caught. Rather than freeze against a wall, bolt for wherever the target isn't.
        if (bestScore < CaughtScore) bestDirection = FindBestRun(agent, threat, 0f, out _);

        for (int i = 0; i < agent.contextMap.Length; i++)
            map.AddInterest(i, Vector2.Dot(agent.contextMap[i].direction, bestDirection) * strength);
    }

    private Vector2 FindBestRun(CSAgent2D agent, Vector2 threat, float chase, out float bestScore)
    {
        bestScore = 0f;
        float bestTotal = float.MinValue;
        Vector2 bestDirection = Vector2.zero;
        foreach (ContextMap cm in agent.contextMap)
        {
            float habit = Vector2.Dot(cm.direction, agent.desiredDirection) * commitment;
            foreach (float turn in Turns)
            {
                float score = ScoreRun(agent, cm.direction, turn, threat, chase);
                bestScore = Mathf.Max(bestScore, score);
                if (score + habit <= bestTotal) continue;
                bestTotal = score + habit;
                bestDirection = cm.direction;
            }
        }
        return bestDirection;
    }

    // The closest the target gets during the run plus how far it is at the end, if it chases the agent.
    private float ScoreRun(CSAgent2D agent, Vector2 direction, float turn, Vector2 threat, float chase)
    {
        Vector2 start = agent.transform.position;
        Vector2 place = start;
        float stepLength = agent.data.detectionDistance / Steps;
        Quaternion turnPerStep = Quaternion.Euler(0f, 0f, turn / Steps);

        float closest = float.MaxValue;
        for (int step = 0; step < Steps; step++)
        {
            Vector2 next = place + direction * stepLength;
            // Blocked: it is stuck there while the target keeps coming.
            if (HasRoom(agent, next - start)) place = next;
            direction = turnPerStep * direction;
            threat = Vector2.MoveTowards(threat, place, stepLength * chase);
            closest = Mathf.Min(closest, Vector2.Distance(place, threat));
        }
        return closest + Vector2.Distance(place, threat);
    }

    // Uses what the agent already senses: a place is free if it is nearer than whatever the rays around it hit.
    private bool HasRoom(CSAgent2D agent, Vector2 offset)
    {
        int count = agent.contextMap.Length;
        float angle = Vector2.SignedAngle(agent.contextMap[0].direction, offset);
        float slot = Mathf.Repeat(angle, 360f) / 360f * count;
        int before = Mathf.FloorToInt(slot) % count;
        int after = (before + 1) % count;
        return HasRoom(agent.contextMap[before], offset) && HasRoom(agent.contextMap[after], offset);
    }

    private bool HasRoom(ContextMap cm, Vector2 offset)
    {
        return cm.hit == null || Vector2.Dot(offset, cm.direction) < cm.hitDistance - wallClearance;
    }
}
