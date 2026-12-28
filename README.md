# Context Steering Behaviours

Context steering for 2D agents in Unity 6, with a small playable demo.

This project was inspired by the work of Craig Reynolds on boids: https://www.red3d.com/cwr/boids/ 

In times where AI was culturally speaking only science fiction, we could use the term to refer to anything that made computers resemble some sort of natural behavior: Procedural Generation is great at creating terrains, maps and assets; We studied dijkstra algorithm to sort out pathfinding; We built state machines to account for changes in state... well... all of that was taught to me as being AI. I had no idea what machine learning was and that was the time I started fiddling with context behaviors, as part of a great course in university. I must have built this at least 5 times, always turning it into a mess, so this time I decided to keep it very simple - It is bare-bones, but it works. You could be like me and dream of reusing the behaviors for multiple units and adding ECS and burst compiling the detections(make it go brrrr), and maybe one day i'll try doing that again, for now, this can be a fun package to add to a game and get it off ground. 


## Play the demo at https://ecmiraldo.itch.io/context-steering-behaviors


## Getting this project
Either clone this repo or download [`SteeringBehaviourPackage.unitypackage`](SteeringBehaviourPackage.unitypackage) and add to your project.

**DISCLAIMER if you go with the package: **
- In **Project Settings > Physics 2D**, turn off **Queries Start In Colliders**.
- Check the layers set on the scriptable objects, the demo uses 3 layers - Walls / Enemies / Player. And some units detect enemies as well in order to separate.


## Controls
| Input | Action |
| --- | --- |
| WASD | Move |
| Mouse | Aim |
| Left click | Swing the sword |
| Space | Dash |

Use the buttons in the top left corner to spawn units. **Show agent info** draws each agent's context map, its chosen direction and the current weight of each behaviour.

| Unit | What it does | Solver |
| --- | --- | --- |
| Chaser | Runs straight at you | `BasicSolver` |
| Skirmisher | Closes in when its attack is ready, backs off while it is on cooldown | `SkirmishSolver` |
| Archer | Keeps its distance and shoots arrows | `KeepDistanceSolver` |
| Runner | Only runs away. Catch it for a point | `FleeSolver` |

## How it works

On every `FixedUpdate`(just to not run it every update, but it only relies on physics for collisions), a unit that has noticed its target goes through these steps:

1. **Detect.** Detectors cast a ray in each direction and record what it hit, how far away, and a danger value. The closer the hit, the higher the danger. -> Used to detect walls and other enemies but may be used for more.
2. **Score.** The solver picks the behaviours to run and their weights. Each behaviour gives every direction an interest score from 0 to 1. -> This is where you customize units, you tune the weights of each behavior.
3. **Solve.** For each direction, the value is the weighted sum of the interest minus the danger. Negative values are ignored. 
4. **Move.** The directions are added up, scaled by their value, and clamped to a length of 1. Allowing the unit to move 360 degrees instead of locked to a direction.

### Behaviours

| Behaviour | Scores directions that |
| --- | --- |
| Seek | Lead to the target and aren't blocked |
| Flee | Start the best escape, judged by imagining short runs with the target in pursuit |
| Keep Distance | Bring the agent back to its preferred distance from the target |
| Separation | Lead away from other agents |
| Detour | Follow a wall that is blocking the way to the target |

Detour works with `DetourState`, which remembers which way round the wall the agent chose, so it doesn't dither in front of it. If that way isn't working, the agent tries the other one. This is local wall following, not pathfinding, so complex mazes still need something like a NavMesh.

### Main classes

The framework is in `Assets/SteeringBehaviours/Scripts/SteeringBehaviours`.


`UnitContext`, one folder up, provides an example of how you might use it on one of your projects. is the demo's unit: it runs the agent and handles movement, aggro and attacks.

| Class | Role |
| --- | --- |
| `CSAgent2D` | Holds an agent's target, settings and context map. Can be queried to figure out the agent's desired direction |
| `SteeringData` | Settings asset: number of directions(resolution), detection distance, detectors.. The agent's state |
| `ContextDetector2D` | Base class for detectors, which fill in hits and danger |
| `SteeringBehaviour2D` | Base class for behaviours, which score directions |
| `SteeringContextSolver` | Base class for solvers, which choose behaviours and weights |
| `AgentDebugOverlay` | Draws the agent info in the Game view and in builds |

Pretty much, the detector is used to gather context, then a solver applies its calculation based on it's own behaviors and weights.


## Setting up an agent

1. From **Assets > Create > SteeringBehaviours**, create a detector, a solver and an **AIData** asset.
2. In the AIData asset, assign the detector and solver, then set the resolution and detection distance. Use a resolution that divides 360 evenly; the demo uses 24.
3. Add `Agent.prefab` to the scene, or make a variant of it, and assign your AIData asset to its `CSAgent2D`.
4. Set the agent's `desire` to the transform it should react to.

### Adding a behaviour

Inherit from `SteeringBehaviour2D` and add interest to the directions you like. This one circles the target:

```csharp
using System;
using UnityEngine;

[Serializable]
public class OrbitBehaviour2D : SteeringBehaviour2D
{
    public override void AddSteering(CSAgent2D agent, SteeringMap map)
    {
        if (agent.desire == null) return;

        Vector2 toTarget = (agent.desire.position - agent.transform.position).normalized;
        Vector2 around = Vector2.Perpendicular(toTarget);

        for (int i = 0; i < agent.contextMap.Length; i++)
            map.AddInterest(i, Vector2.Dot(agent.contextMap[i].direction, around));
    }
}
```

Then run it from a solver:

```csharp
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "SteeringBehaviours/ContextSolver/OrbitSolver")]
public class OrbitSolver : SteeringContextSolver
{
    public OrbitBehaviour2D orbitBehaviour = new();
    public float orbitWeight = 1f;
    public SeparationBehaviour2D separationBehaviour = new();
    public float separationWeight = 0.2f;

    public override List<ActiveBehaviour> GetBehaviours(UnitContext context)
    {
        return new()
        {
            new ActiveBehaviour(orbitBehaviour, orbitWeight),
            new ActiveBehaviour(separationBehaviour, separationWeight)
        };
    }
}
```

Weights can depend on the unit's state: `SkirmishSolver` switches between Seek and Flee this way. Solver assets are shared between agents, so keep anything an agent has to remember on the agent, as `DetourState` does.

## Credits

The demo uses the [16x16 Dungeon Tileset](https://0x72.itch.io/16x16-dungeon-tileset) by 0x72.

## License

The code is available under the [MIT License](LICENSE).
