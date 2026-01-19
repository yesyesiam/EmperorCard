using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestResetUI : MonoBehaviour
{
    [SerializeField] private GameResultsUI gameResults;
    [SerializeField] private ClientCardUI clientCard;
    [SerializeField] private ClientEnemyCardUI clientEnemy;

    private void OnEnable()
    {
        SimpleEventBus.Instance.LeftGame += Reset;
    }

    private void OnDisable()
    {
        SimpleEventBus.Instance.LeftGame -= Reset;
    }

    public void Reset()
    {
        gameResults.HideAllPanels();
        clientEnemy.Reset();
        clientCard.Reset();
    }
}
