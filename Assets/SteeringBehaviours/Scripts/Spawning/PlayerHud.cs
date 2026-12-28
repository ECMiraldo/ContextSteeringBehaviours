using TMPro;
using UnityEngine;

/// <summary>Shows the player's health and points.</summary>
public class PlayerHud : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private HealthComponent playerHealth;
    [SerializeField] private UnitSpawner spawner;

    private void Update()
    {
        int health = playerHealth != null ? playerHealth.CurrentHealth : 0;
        text.SetText("Health {0}   Points {1}", health, spawner.Points);
    }
}
