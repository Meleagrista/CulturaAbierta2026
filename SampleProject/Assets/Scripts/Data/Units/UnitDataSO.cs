using UnityEngine;
using System.Collections.Generic;

public enum UnitRole
{
    Melee,
    Ranged,
    Commander
}

[CreateAssetMenu(fileName = "UnitData", menuName = "Game Data/ Unit Data")]
public class UnitDataSO : ScriptableObject
{
    [Header("Unit data")]

    public string Name;
    public string Description;

    [Tooltip("Shown in the hover bubble next to the formation.")]
    public UnitRole Role;

    public float MaxHealth;
    public float Defense;

    public float AttackDamage;
    public float AttackRate;

    public float Range;
    public int Price;

    public float MovementSpeed;

    [Header("HUD")]
    [Tooltip("Card shown in the HUD (Marco* sprites).")]
    public Sprite cardSprite;
    [Tooltip("Speech bubble shown when hovering the card (Hover* sprites).")]
    public Sprite hoverSprite;
    [Tooltip("Footprint icon shown in the hover bubble (Formacion* sprites).")]
    public Sprite formationSprite;

    public GameObject prefab;
    public List<Vector2Int> footprint;

    [Header("Audio")]
    [Tooltip("One is picked at random each time a creature of this unit attacks.")]
    public AudioClip[] attackSounds;

    /// <summary>Role as shown to the player (Spanish).</summary>
    public string RoleLabel => Role switch
    {
        UnitRole.Ranged => "A distancia",
        UnitRole.Commander => "Comandante",
        _ => "Cuerpo a cuerpo",
    };
}