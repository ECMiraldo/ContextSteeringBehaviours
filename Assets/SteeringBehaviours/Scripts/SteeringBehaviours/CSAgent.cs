using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.AI;


public class CSAgent2D : MonoBehaviour
{
    //TEMP:
    public Transform desire;

    [Header("Dependencies")]
    public SteeringData data;

    [Header("Cache")]
    public ContextMap[] contextMap;
    public Vector3 desiredDirection;
    public DetourState Detour { get; } = new();

    
    private void Awake()
    {
        SetContextMap();
    }

    private void SetContextMap()
    {
        contextMap = new ContextMap[data.resolution];
        Vector3 currentVector = transform.right;
        float angleInterval = 360 / data.resolution;
        for (int i = 0; i < data.resolution; i++)
        {
            contextMap[i] = new ContextMap(currentVector.normalized);
            float angle = angleInterval * (i + 1);
            currentVector = Quaternion.AngleAxis(angle, Vector3.forward) * transform.right;
        }
    }

    public void DetectContext()
    {
        for (int i = 0; i < contextMap.Length; i++)
        {
            contextMap[i].danger = 0;
            contextMap[i].hit = null;
            contextMap[i].hitDistance = 0;
        }

        foreach (ContextDetector2D detector in data.Detectors)
        {
            detector.Detect(this);
        }

        Detour.Update(this, Time.deltaTime);
    }

    /// <summary>The closest wall the detectors found this tick.</summary>
    public bool TryFindNearestWall(out Vector2 direction, out float distance)
    {
        direction = Vector2.zero;
        distance = float.MaxValue;
        foreach (ContextMap cm in contextMap)
        {
            if (cm.hit == null || cm.hitDistance >= distance) continue;
            if ((data.whatAreWalls & (1 << cm.hit.layer)) == 0) continue;
            direction = cm.direction;
            distance = cm.hitDistance;
        }
        return distance < float.MaxValue;
    }

    public void ClearDesires()
    {
        for (int i = 0; i < contextMap.Length; i++)
            contextMap[i].desire = 0;
        desiredDirection = Vector3.zero;
    }

    private void OnDrawGizmos()
    {
        foreach (ContextMap cm in contextMap)
        {
            if (cm.value == 0) Gizmos.color = Color.white;
            if (cm.value > 0) Gizmos.color = Color.blue;
            else Gizmos.color = Color.red;
            Debug.DrawLine(transform.position + cm.direction , transform.position + cm.direction + cm.direction * Mathf.Abs(cm.value), Gizmos.color);
        }

        Debug.DrawLine(transform.position, transform.position + desiredDirection, Color.yellow);
    }
}
