using UnityEngine;
using System.Collections.Generic;
using System;


public class UnitBunddle : MonoBehaviour
{
    public event Action<UnitBunddle> OnBundleDied;
    public event Action<UnitBehaviour> OnMemberDied;
    public event Action<UnitBehaviour> OnMemberSpawned;


    private int NumberOfUnits;
    private UnitBehaviour.Team BunddleTeam;
    private UnitDataSO Data;

    private List<UnitBehaviour> unitList;
    private Queue<UnitBehaviour> deadUnit;

    private GameObject UnitPrefab;

    private int unitsLeft;

    private float bundleMaxHealth;
    private int Price;
    private float Defense;
    private float Damage;

    private float DamageModifier;

    private float currentHealth;

    public GridManager gridManager;

    [SerializeField] private GameObject deathEffectPrefab;
    [SerializeField] private GameObject spawnEffectPrefab;

    public void SetUp(UnitDataSO data, GridManager gridManager, UnitBehaviour.Team Team, int NumberOfUnits)
    {
        Data = data;
        // Without these the bundle stays on the default PlayerTeam (so CombatManager finds no enemies
        // and declares an instant win) and NumberOfUnits stays 0 (division by zero in damage and health).
        BunddleTeam = Team;
        this.NumberOfUnits = NumberOfUnits;

        unitList = new List<UnitBehaviour>();
        deadUnit = new Queue<UnitBehaviour>();
        bundleMaxHealth = Data.MaxHealth;
        Price = Data.Price;
        Defense = Data.Defense;
        UnitPrefab = Data.prefab;
        Damage = Data.AttackDamage;
        this.gridManager = gridManager;
        currentHealth = bundleMaxHealth;


        if (data is CommanderDataSO comanderData)
        {
            BaseCommanderBehaviour commander = gameObject.AddComponent<BaseCommanderBehaviour>();
            commander.tilesAffected = comanderData.abilityArea;
            commander.selfModifiers = comanderData.selfModifiers;
            commander.positionModifiers = comanderData.positionModifiers;
        }
    }

    public float GetPercentDamage()
    {
        return (Damage + DamageModifier) / NumberOfUnits;
    }

    public void SpawnUnits(List<Vector3> UnitPositions)
    {
        foreach (Vector3 position in UnitPositions)
        {
            SpawnUnit(position);
        }
    }

    public void ModifyDamage(float DamageModifier)
    {
        this.DamageModifier += DamageModifier;
    }

    private void SpawnUnit(Vector3 position)
    {
        Quaternion rotation = Quaternion.identity;
        if (BunddleTeam == UnitBehaviour.Team.EnemyTeam)
        {
            rotation = Quaternion.Euler(0f, -90f, 0f);
        }
        else
        {
            rotation = Quaternion.Euler(0f, 90f, 0f);
        }

        GameObject unit = Instantiate(UnitPrefab, position, rotation, this.transform);
        Instantiate(spawnEffectPrefab, position, rotation, unit.transform);
        UnitBehaviour unitbehaviour = unit.GetComponent<UnitBehaviour>();
        unitList.Add(unitbehaviour);

        unitbehaviour.Spawn(position, BunddleTeam, Data, this);

        unitsLeft++;
    }

    public void Hit(float damage)
    {
        if (currentHealth <= 0) return;

        currentHealth -= (damage * 100) / (100 + Defense);

        while (unitsLeft > 0)
        {
            float currentPercentage = ((float)unitsLeft - 1) / (float)NumberOfUnits;

            if (currentHealth <= bundleMaxHealth * currentPercentage)
            {
                RemoveUnit();
            }
            else
            {
                break;
            }
        }

        if (currentHealth <= 0)
        {
            if (Data is CommanderDataSO && UnitAudioManager.Instance != null)
                UnitAudioManager.Instance.PlayCommanderDeath();

            OnBundleDied?.Invoke(this);
            Invoke("TryDestroy", 1);

        }
    }

    private void TryDestroy()
    {
        Destroy(gameObject);
    }

    public void Heal(float healing)
    {
        if (currentHealth <= 0) return;

        currentHealth = Mathf.Min(currentHealth + healing, bundleMaxHealth);

        while (unitsLeft < NumberOfUnits)
        {
            float currentPercentage = (unitsLeft) / (float)NumberOfUnits;

            if (currentHealth >= bundleMaxHealth * currentPercentage)
            {
                RespawnUnit(unitList[0].transform.position);
            }
            else
            {
                break;
            }
        }
    }

    private void RemoveUnit()
    {
        int maxHits = int.MinValue;
        UnitBehaviour maxHitsUnit = null;

        foreach (UnitBehaviour unit in unitList)
        {
            int hits = unit.timesAttacked;

            if (hits > maxHits)
            {
                maxHits = hits;
                maxHitsUnit = unit;
            }
        }
        unitList.Remove(maxHitsUnit);
        unitsLeft--;
        deadUnit.Enqueue(maxHitsUnit);
        OnMemberDied?.Invoke(maxHitsUnit);
        maxHitsUnit.gameObject.SetActive(false);
        Instantiate(deathEffectPrefab, maxHitsUnit.transform.position, Quaternion.identity);
    }

    private void RespawnUnit(Vector3 position)
    {
        UnitBehaviour unit = deadUnit.Dequeue();
        unit.gameObject.SetActive(true);
        unit.Respawn(position);
        unitList.Add(unit);
        unitsLeft++;
        OnMemberSpawned?.Invoke(unit);

    }

    public UnitBehaviour.Team GetTeam()
    {
        return BunddleTeam;
    }

    public List<UnitBehaviour> GetUnitList()
    {
        return unitList;
    }

    public bool IsAlive()
    {
        return currentHealth > 0;
    }

    public float GetMaxHealth()
    {
        return bundleMaxHealth;
    }
    public float GetCurrentHealth()
    {
        return currentHealth;
    }
}