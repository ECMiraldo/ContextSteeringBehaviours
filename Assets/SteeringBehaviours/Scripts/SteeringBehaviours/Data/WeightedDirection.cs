using System;
using UnityEngine;

[Serializable]
public struct WeightedDirection
{
    public Vector3 direction;
    public float weight;

    public WeightedDirection(Vector3 direction, float weight)
    {
        this.direction = direction;
        this.weight = weight;
    }
}
