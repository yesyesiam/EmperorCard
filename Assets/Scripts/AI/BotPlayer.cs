using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static CardData;

public class BotPlayer : MonoBehaviour
{
    private BattleManager _battleManager;

    private int botIndex = 1;
    private int playerIndex = 0;


    public void Initialize(BattleManager battleManager)
    {
        _battleManager = battleManager;
    }

    private void OnEnable()
    {
        SimpleEventBus.Instance.NewTurnStarted += StartTurn;
    }

    private void OnDisable ()
    {
        SimpleEventBus.Instance.NewTurnStarted -= StartTurn;
    }

    private void StartTurn()
    {
        playerIndex = _battleManager.GetMySide();
        botIndex = _battleManager.GetEnemyIndex(playerIndex);

        StartCoroutine(WaitForPlayerTurn());
    }

    private IEnumerator WaitForPlayerTurn()
    {
        while (!_battleManager.PlayerHasSelected[playerIndex])
        {
          
            yield return null;
        }

        yield return new WaitForSeconds(0.5f);

        MakeTurn();
    }


    [ContextMenu("Make Turn")]
    private void MakeTurn()
    {
        DeckWrapper deck = _battleManager.Decks[botIndex];
        CardType card = deck.Cards[Random.Range(0, deck.Count)];

        _battleManager.Server_BotSelectedCard(card, botIndex);
    }
}
