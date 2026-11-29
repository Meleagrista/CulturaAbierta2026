using UnityEngine;
using System.Collections.Generic;

public class BaseCommanderBehaviour : MonoBehaviour
{
    public List<ModifierDataSO> positionModifiers;
    public List<ModifierDataSO> selfModifiers;
    public List<Vector2Int> tilesAffected;

    private UnitBunddle bundle;
    private GridManager gridManager;
    private bool bApplied;

    private void Start()
    {
        bundle = GetComponent<UnitBunddle>();
        gridManager = bundle.gridManager;

        Vector2Int origin = gridManager.WorldToCell(transform.position);

        foreach (Vector2Int tile in tilesAffected)
        {
            gridManager.isCommanderPower.Add(tile + origin);
        }
    }

    private void CreateModifiers()
    {
        if (bApplied) return;

        bApplied = true;

        HashSet<UnitBunddle> targets = new HashSet<UnitBunddle>();
        Vector2Int origin = gridManager.WorldToCell(transform.position);

        foreach(Vector2Int tile in tilesAffected)
        {
            UnitBunddle bundleAt = gridManager.GetAt(origin + tile);
            if (bundleAt && bundleAt != bundle)
            {
                targets.Add(bundleAt);
            }
        }
    
        foreach(ModifierDataSO modifierData in positionModifiers)
        {
            foreach(UnitBunddle target in targets)
            {
                Modifier modifierComponent = (Modifier)target.gameObject.AddComponent(modifierData.GetModifierType());
                modifierComponent.LoadParameters(modifierData);
                
            }
            
        }

        foreach(ModifierDataSO modifierData in selfModifiers)
        {
            foreach (UnitBunddle target in targets)
            {
                Modifier modifierComponent = (Modifier)gameObject.AddComponent(modifierData.GetModifierType());
                modifierComponent.LoadParameters(modifierData);
            }
            
        }
    }

    private void OnEnable()
    {
        EventManager.StartListening(Event.FIGHT_STARTED_EVENT, OnFightStarted);
    }

    private void OnDisable()
    {
        EventManager.StopListening(Event.FIGHT_STARTED_EVENT, OnFightStarted);
    }

    private void OnFightStarted(Dictionary<string, object> data) => CreateModifiers();
}
