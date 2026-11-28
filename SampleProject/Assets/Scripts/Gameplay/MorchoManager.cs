using System.Collections.Generic;
using UnityEngine;

public class MorchoManager : MonoBehaviour
{
    [Tooltip("Morchos del jugador que se encienden por cada ronda ganada, en orden de aparición.")]
    [SerializeField] private GameObject[] playerMorchos;
    [Tooltip("Morchos del enemigo que se encienden por cada ronda perdida, en orden de aparición.")]
    [SerializeField] private GameObject[] enemyMorchos;

    void Start()
    {
        RefreshAll();
    }

    void RefreshAll()
    {
        Refresh(playerMorchos, GameStateSO.Instance.PlayerWins);
        Refresh(enemyMorchos, GameStateSO.Instance.EnemyWins);

    }

    void Refresh(GameObject[] morchos, int wins)
    {
        for (int i = 0; i < morchos.Length; ++i)
        {
            if (morchos[i] == null) continue;

            morchos[i].SetActive(i < wins);
        }
    }

    void OnEnable()
    {
        EventManager.StartListening(Event.GAME_WIN_EVENT, OnRoundEnded);
        EventManager.StartListening(Event.GAME_LOSE_EVENT, OnRoundEnded);
    }

    void OnDisable()
    {
        EventManager.StopListening(Event.GAME_WIN_EVENT, OnRoundEnded);
        EventManager.StopListening(Event.GAME_LOSE_EVENT, OnRoundEnded);
    }

    void OnRoundEnded(Dictionary<string, object> message) => RefreshAll();
}
