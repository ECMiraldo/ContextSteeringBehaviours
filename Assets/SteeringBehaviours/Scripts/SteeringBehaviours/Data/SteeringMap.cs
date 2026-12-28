using System;
using UnityEngine;

/// <summary>
/// The scores one behaviour gives to each direction, from 0 to 1. Behaviours can only add to it;
/// the solver weighs the maps and combines them, so no behaviour can overwrite another.
/// </summary>
public class SteeringMap
{
    private float[] interest = Array.Empty<float>();

    public float this[int index] => interest[index];

    public void Reset(int resolution)
    {
        if (interest.Length != resolution) interest = new float[resolution];
        else Array.Clear(interest, 0, resolution);
    }

    /// <summary>Negative scores are ignored: a behaviour can't veto what another one wants.</summary>
    public void AddInterest(int index, float score)
    {
        interest[index] = Mathf.Clamp01(interest[index] + Mathf.Max(0f, score));
    }
}
