using UnityEngine;
using System;

[Serializable]
public struct ContextMap
{
    [field: SerializeField] public Vector3 direction { get; private set; }
    [field: SerializeField] public float desire;
    [field: SerializeField] public float danger;
    [field: SerializeField] public GameObject hit;
    [field: SerializeField] public float hitDistance;
    [field: SerializeField] public float value => desire - danger;

    public ContextMap(Vector3 direction)
    {
        this.direction = direction;
        this.desire = 0;
        this.danger = 0;
        hit = null;
        hitDistance = 0;
    }
}
