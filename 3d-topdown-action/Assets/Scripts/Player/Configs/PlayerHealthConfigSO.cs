using UnityEngine;

[CreateAssetMenu(fileName = "PlayerHealthConfig", menuName = "Player/Health Config", order = 2)]
public class PlayerHealthConfigSO : ScriptableObject
{
    [Header("Health")]
    [Tooltip("Player'ın maksimum canı")]
    public float maxHealth = 100f;

    [Header("Invulnerability")]
    [Tooltip("Hasar aldıktan sonra kaç saniye boyunca hasar almasın")]
    public float invulnerabilityDuration = 1f;
}