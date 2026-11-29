using UnityEngine;

/// <summary>
/// State of the current run: the side the player picked, the current tier, the money carried over
/// and the rounds won and lost. A run is won after RoundsToWin wins and lost after Lives losses.
/// </summary>
[CreateAssetMenu(fileName = "GameStateSO", menuName = "Game/Game State")]
public class GameStateSO : SingletonScriptableObject<GameStateSO>
{
    [SerializeField] private Side side;
    [SerializeField] private int tier;
    [SerializeField] private int surplus;
    [SerializeField] private int pendingSurplus;
    [SerializeField] private int playerWins;
    [SerializeField] private int enemyWins;
    [SerializeField] private bool tutorialPending;

    public const int RoundsToWin = 3;
    public const int Lives = 3;

    public Side Side => side;
    public int Tier => tier;
    public int PlayerWins => playerWins;
    public int EnemyWins => enemyWins;

    /// <summary>Starts a new run on the given side and returns the first level's scene.</summary>
    public string StartRun(Side newSide)
    {
        side = newSide;
        ResetRun();
        tutorialPending = true;
        return LevelListSO.Instance.PickRandom(side, tier)?.sceneName;
    }

    /// <summary>Moves to the next tier and returns a random level from it, or null if the run is complete.</summary>
    public string AdvanceTier()
    {
        tier++;
        return LevelListSO.Instance.PickRandom(side, tier)?.sceneName;
    }

    public bool IsLastTier => tier >= LevelListSO.Instance.TierCount(side) - 1;

    public void SetSurplus(int excess)
    {
        pendingSurplus = excess;
    }

    public int GetSurplus()
    {
        return surplus;
    }

    public void RegisterRoundResult(bool playerWon)
    {
        if (playerWon)
        {
            ++playerWins;
            surplus = pendingSurplus;
        }
        else
        {
            ++enemyWins;
        }
    }

    public bool IsMatchWon() { return playerWins >= RoundsToWin; }

    public bool IsMatchLost() { return enemyWins >= Lives; }

    public bool IsMatchOver() { return IsMatchWon() || IsMatchLost(); }

    [ContextMenu("Reset run")]
    private void ResetRun()
    {
        tier = 0;
        surplus = 0;
        playerWins = 0;
        enemyWins = 0;
        pendingSurplus = 0;
    }

    /// <summary>
    /// True once per run, on the first tier, right after picking a team in TeamSelection.
    /// Clears the flag, so Retry and later levels don't show the tutorial again.
    /// </summary>
    public bool ConsumeTutorial()
    {
        bool show = tutorialPending && tier == 0;
        tutorialPending = false;
        return show;
    }
}
