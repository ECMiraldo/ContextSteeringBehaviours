using UnityEngine;

[CreateAssetMenu(menuName = "SteeringBehaviours/Detectors/ObstacleDetector")]
public class ObstacleDetector2D : ContextDetector2D
{
    [field: SerializeField] public LayerMask whatAreObstacles { get; private set; }

    public override void Detect(CSAgent2D agent)
    {
        for (int i = 0; i < agent.contextMap.Length; i++)
        {
            RaycastHit2D hit = Physics2D.Raycast(agent.transform.position, agent.contextMap[i].direction, agent.data.detectionDistance, whatAreObstacles);
            if (hit.collider == null) continue;

            // Several detectors can run on one agent: the closest hit and the highest danger win.
            if (agent.contextMap[i].hit == null || hit.distance < agent.contextMap[i].hitDistance)
            {
                agent.contextMap[i].hit = hit.collider.gameObject;
                agent.contextMap[i].hitDistance = hit.distance;
            }
            float danger = 1f - hit.distance / agent.data.detectionDistance;
            agent.contextMap[i].danger = Mathf.Max(agent.contextMap[i].danger, danger);
        }
    }
}
