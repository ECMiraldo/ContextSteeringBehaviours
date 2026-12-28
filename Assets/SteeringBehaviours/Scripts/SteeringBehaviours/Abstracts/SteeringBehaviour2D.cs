using UnityEngine;

public abstract class SteeringBehaviour2D
{
    /// <summary>Name shown in the debug overlay: the class name without its suffix.</summary>
    public string DisplayName { get; }

    protected SteeringBehaviour2D()
    {
        DisplayName = GetType().Name.Replace("Behaviour2D", "");
    }

    /// <summary>
    /// Scores the directions this behaviour likes. Read what the agent senses, write only to the map.
    /// The map starts empty and the solver applies the weight afterwards.
    /// </summary>
    public abstract void AddSteering(CSAgent2D agent, SteeringMap map);
}
