using System;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>Spawns units near the player from UI buttons, and counts the points of the ones that are killed.</summary>
public class UnitSpawner : MonoBehaviour
{
    [Serializable]
    private struct Entry
    {
        public Button button;
        public UnitContext prefab;
        [Tooltip("Points for killing it.")]
        public int points;
    }

    private const int MaxAttempts = 50;

    [SerializeField] private Entry[] entries;
    [SerializeField] private Transform player;
    [Tooltip("Closest and furthest distance from the player. Keep it inside the aggro range so units react at once.")]
    [SerializeField] private Vector2 spawnDistance = new Vector2(3.5f, 5.5f);
    [Tooltip("Free space needed around the spawn point.")]
    [SerializeField, Min(0f)] private float clearance = 0.6f;

    public int Points { get; private set; }

    private void Awake()
    {
        foreach (Entry entry in entries)
            entry.button.onClick.AddListener(() => Spawn(entry));
    }

    private void Spawn(Entry entry)
    {
        if (player == null) return;
        if (!TryFindSpot(out Vector2 spot))
        {
            Debug.LogWarning("No free space around the player to spawn a unit.", this);
            return;
        }

        UnitContext unit = Instantiate(entry.prefab, spot, Quaternion.identity);
        unit.agent.desire = player;
        if (unit.TryGetComponent(out HealthComponent health))
            health.Died += _ => Points += entry.points;
    }

    private bool TryFindSpot(out Vector2 spot)
    {
        Vector2 origin = player.position;
        for (int i = 0; i < MaxAttempts; i++)
        {
            float angle = Random.Range(0f, 2f * Mathf.PI);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float distance = Random.Range(spawnDistance.x, spawnDistance.y);
            spot = origin + direction * distance;
            if (!Physics2D.OverlapCircle(spot, clearance) && !IsWallBetween(origin, direction, distance)) return true;
        }

        spot = origin;
        return false;
    }

    // Keeps units on the player's side of the walls, so they never end up outside the level.
    private static bool IsWallBetween(Vector2 origin, Vector2 direction, float distance)
    {
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, direction, distance))
        {
            if (!hit.collider.isTrigger && !hit.collider.TryGetComponent(out HealthComponent _)) return true;
        }
        return false;
    }
}
