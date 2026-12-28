using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "SteeringBehaviours/AIData")]
public class SteeringData : ScriptableObject {
       
    [field: SerializeField] public int resolution { get; private set; }
    [field: SerializeField] public SteeringContextSolver contextSolver { get; private set; }
    [field: SerializeField] public List<ContextDetector2D> Detectors { get; private set; }
    [field: SerializeField] public float detectionDistance { get; private set; }
    [field: Tooltip("What blocks the view of the target and has to be walked around. Layer 7 is Walls.")]
    [field: SerializeField] public LayerMask whatAreWalls { get; private set; } = 1 << 7;

}
