/// <summary>A behaviour and the weight it currently has for one particular unit.</summary>
public readonly struct ActiveBehaviour
{
    public readonly SteeringBehaviour2D behaviour;
    public readonly float weight;

    public ActiveBehaviour(SteeringBehaviour2D behaviour, float weight)
    {
        this.behaviour = behaviour;
        this.weight = weight;
    }
}
