using Fusion;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CardData;

public class BattleManager : NetworkBehaviour, IPlayerJoined, IPlayerLeft
{
    private enum GameState { Betting, PlayerSelect, Player2Select, Reveal, Resolve }
    private GameState currentState = GameState.Betting;

    [Networked]
    [OnChangedRender(nameof(OnGameStarted))]
    public uint GameStarted { get; set; }

    public bool MyTurn
    {
        get
        {
            int index = GetMySide();

            return (index != -1) ? !PlayerHasSelected[index] : false;
        }
    }

    public int PlayersInLobby => 
        PlayerAssignments.Count(player => player != PlayerRef.None);

    public int GetEnemyIndex(int playerIndex) => playerIndex == 0 ? 1 : 0;

    [Networked, Capacity(2)]
    [OnChangedRender(nameof(OnPlayersCountChanged))]
    public NetworkArray<PlayerRef> PlayerAssignments => default;

    [Networked, Capacity(2)]
    [OnChangedRender(nameof(OnDecksChanged))]
    public NetworkArray<DeckWrapper> Decks => default;


    [Networked, Capacity(2)]
    [OnChangedRender(nameof(OnEndTurn))]
    public NetworkArray<NetworkBool> PlayerHasSelected => default;

    [Networked, Capacity(2)]
    [OnChangedRender(nameof(OnCardsRevealed))]
    public NetworkArray<CardType> RevealedCards => default;

    private Dictionary<int, CardType> _serverSecretSelection = new Dictionary<int, CardType>();

    private AdminMenu adminMenu;

    public override void Spawned()
    {
        OnPlayersCountChanged();
        OnDecksChanged(); // у клиента метод вызывается , когда карт в колоде 0 и кнопка хода становится активна
        CheckIfEnemyTurnEnded();
        OnCardsRevealed();

        if (HasStateAuthority)
        {
            adminMenu = FindAnyObjectByType<AdminMenu>();
            if (adminMenu != null)
            {
                adminMenu.OnAdminButtonClick = DealCards;
                adminMenu.ShowMenu(true);
            }
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (HasStateAuthority)
        {
            if (adminMenu != null)
            {
                adminMenu.OnAdminButtonClick = null;
                adminMenu.ShowMenu(false);
            }
        }
    }

    public void PlayerJoined(PlayerRef player)
    {
        if (!Object.HasStateAuthority) return;

        for (int i = 0; i < PlayerAssignments.Length; i++)
        {
            var assignment = PlayerAssignments[i];

            if (assignment == PlayerRef.None)
            {
                assignment = player;

                PlayerAssignments.Set(i, assignment);

                Debug.Log($"Игрок {player.PlayerId} назначен в слот {i} (Сторона {i})");
                return;
            }
        }

        Debug.LogWarning($"Для игрока {player.PlayerId} нет свободных мест в матче!");
    }

    public void PlayerLeft(PlayerRef player)
    {
        if (!Object.HasStateAuthority) return;

        int index = GetPlayerIndex(player);

        if (index != -1)
        {
            PlayerAssignments.Set(index, PlayerRef.None);
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (HasStateAuthority)
        {
            if (currentState == GameState.Reveal)
            {
                currentState = GameState.Resolve;

                StartCoroutine(RevealCoroutine());
            }
        }
    }

    private IEnumerator RevealCoroutine() // при рестарте игры стопать корутину если вдруг
    {
        yield return new WaitForSeconds(0.7f);

        Server_RevealCards();

        var (outcome, mult) = GameResolver.Resolve(_serverSecretSelection[0], _serverSecretSelection[1]);

        yield return new WaitForSeconds(1.5f);

        if (outcome == GameResolver.Outcome.Draw)
        {
            for (int i = 0; i < PlayerAssignments.Count(); i++)
            {
                Server_RemoveCardFromDeck(i, _serverSecretSelection[i]);
            }

            PrepareForNextTurn();
        } 
        else
        {
            bool result = outcome == GameResolver.Outcome.Win;

            for (int i = 0; i < PlayerAssignments.Length; i++)
            {
                RPC_BroadcastMatchResult(PlayerAssignments[i], result);
            }
        }
    }

    private void PrepareForNextTurn()
    {
        currentState = GameState.PlayerSelect;
        _serverSecretSelection.Clear();
        RevealedCards.Clear();
        PlayerHasSelected.Clear();

        SimpleEventBus.Instance.NewTurnStarted?.Invoke();
    }

    void CheckIfEnemyTurnEnded()
    {
        int localIndex = GetPlayerIndex(Runner.LocalPlayer);
        if (localIndex == -1) return;

        int enemyIndex = GetEnemyIndex(localIndex);

        if(PlayerHasSelected[enemyIndex])
            SimpleEventBus.Instance.OnEnemyTurnEnded?.Invoke();
    }

    void OnDecksChanged()
    {
        int localIndex = GetPlayerIndex(Runner.LocalPlayer);
        if (localIndex == -1) return;

        int enemyIndex = GetEnemyIndex(localIndex);
        var deck = Decks[localIndex];

        CardType[] cards = new CardType[deck.Count];
        for (int i = 0; i < deck.Count; i++) cards[i] = deck.Cards[i];

        SimpleEventBus.Instance.OnMyDeckUpdated?.Invoke(cards, PlayerHasSelected[localIndex]);

        SimpleEventBus.Instance.OnEnemyDeckUpdated?.Invoke(Decks[enemyIndex].Count);
    }

    void OnPlayersCountChanged()
    {
        SimpleEventBus.Instance.OnPlayerCountChanged?.Invoke(PlayersInLobby);
    }

    void OnGameStarted()
    {
        SimpleEventBus.Instance.NewGameStarted?.Invoke();
    }

    void OnEndTurn(NetworkBehaviourBuffer previous)
    {
        var reader = GetArrayReader<NetworkBool>(nameof(PlayerHasSelected));
        var previousArray = reader.Read(previous);

        for (int i = 0; i < PlayerHasSelected.Length; i++)
        {
            if (i == GetMySide())
            {
                SimpleEventBus.Instance.OnTurnStatusChanged?.Invoke(!PlayerHasSelected[i]);
                continue;
            }

            bool prevVal = previousArray[i];
            bool currVal = PlayerHasSelected[i];

            // Реагируем только на переход False -> True
            if (!prevVal && currVal)
            {
                Debug.Log($"Игрок с индексом {i} сменил False на True!");

                SimpleEventBus.Instance.Raise(new TurnEndedEvent { }, 10);
            }
        }
    }

    void OnCardsRevealed()
    {
        int localIndex = GetPlayerIndex(Runner.LocalPlayer);
        if (localIndex == -1) return;

        int enemyIndex = GetEnemyIndex(localIndex);

        var cardID = RevealedCards[enemyIndex];

        if (cardID == CardType.None)
        {
            Debug.Log("RevealCard None");
            return;
        }

        SimpleEventBus.Instance.OnEnemyCardRevealed?.Invoke(cardID);//Raise вместо этого

        SimpleEventBus.Instance.Raise(new CardRevealedEvent { card = cardID });

        Debug.Log("OnCardsRevealed");
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_PlayerSelectedCard(CardType cardID, RpcInfo info = default) //RpcInvokeInfo
    {
        PlayerRef sender = info.IsInvokeLocal ? Runner.LocalPlayer : info.Source;
        Debug.Log($"player {sender.PlayerId} sent a card");

        int playerIndex = GetPlayerIndex(sender);

        if (playerIndex != -1)
        {
            SelectCard(cardID, playerIndex);
        }
    }

    public void Server_BotSelectedCard(CardType cardID, int playerIndex)// for bot
    {
        if (Runner.GameMode != GameMode.Single) return;

        SelectCard(cardID, playerIndex);
    }

    private void SelectCard(CardType cardID, int playerIndex)
    {
        if (PlayerHasSelected[playerIndex])
        {
            Debug.LogWarning("Ход уже сделан. Нельзя походить еще раз.");
            return;
        }

        var deck = Decks[playerIndex];
        bool hasCard = false;
        for (int i = 0; i < deck.Count; i++)
        {
            if (deck.Cards[i] == cardID)
            {
                hasCard = true;
                break;
            }
        }

        if (hasCard)
        {
            Debug.Log("Карта валидна, выполняем действие игры...");

            _serverSecretSelection[playerIndex] = cardID;
            PlayerHasSelected.Set(playerIndex, true);

            if (PlayerHasSelected.All(x => x))
            {
                currentState = GameState.Reveal;
            }
        }
    }

    public void Server_GiveCards(int index, bool isEmperor = false)
    {
        if (!Object.HasStateAuthority) return;

        DeckWrapper deck = new DeckWrapper { Count = 5 };
        
        for (int i = 0; i < 4; i++)
        {
            deck.Cards.Set(i, CardType.Citizen);
        }

        var lastCard = isEmperor ? CardType.Emperor : CardType.Slave;

        deck.Cards.Set(4, lastCard);

        deck.StateHash = (uint)Guid.NewGuid().GetHashCode();

        Decks.Set(index, deck);
    }

    public void DealCards()
    {
        if (!Object.HasStateAuthority) return;

        //ShufflePlayesrAssignmentsArray();
        StopAllCoroutines();

        Server_GiveCards(0, true);
        Server_GiveCards(1, false);

        PrepareForNextTurn();

        GameStarted++; // notify clients that game has started

        Debug.Log("Карты выданы. Игра началаcь!");
    }

    public void Server_RevealCards()
    {
        if (!Object.HasStateAuthority) return;

        foreach (var selection in _serverSecretSelection)
        {
            RevealedCards.Set(selection.Key, selection.Value);
        }
    }

    public void Server_RemoveCardFromDeck(int deckIndex, CardType cardID)
    {
        if (!Object.HasStateAuthority) return;

        var deck = Decks[deckIndex];

        
        int foundIndex = -1;

        // 1. Ищем индекс карты
        for (int i = 0; i < deck.Count; i++)
        {
            if (deck.Cards[i] == cardID)
            {
                foundIndex = i;
                break;
            }
        }

        if (foundIndex != -1)
        {
            // 2. Сдвигаем элементы влево, чтобы "удалить" карту
            for (int i = foundIndex; i < deck.Count - 1; i++)
            {
                deck.Cards.Set(i, deck.Cards[i + 1]);
            }

            // 3. Уменьшаем счетчик
            deck.Count--;

            // 4. Записываем обновленную структуру обратно в сетевой словарь
            Decks.Set(deckIndex, deck);

            Debug.Log($"[Сервер] Карта {cardID} удалена у стороны {deckIndex}. Осталось: {deck.Count}");
        }
        
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastMatchResult(PlayerRef player, bool emperorWin)
    {
        if (player.IsRealPlayer)
        {
            if (emperorWin == (GetMySide() == 0))
            {
                SimpleEventBus.Instance.PlayerWon?.Invoke();
            }
            else
            {
                SimpleEventBus.Instance.PlayerDead?.Invoke();
            }
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_AskServerAboutMyCard(RpcInfo info = default)
    {
        PlayerRef requester = info.IsInvokeLocal ? Runner.LocalPlayer : info.Source;
        int index = GetPlayerIndex(requester);

        if (_serverSecretSelection.TryGetValue(index, out CardType foundCard))
        {
            RPC_RespondToSpecificClient(requester, foundCard);
            Debug.Log($"[Сервер] Игрок {requester} спросил про свою карту. Ответ: {foundCard}");
        }
    }

    [Rpc]
    private void RPC_RespondToSpecificClient([RpcTarget] PlayerRef target, CardType cardID)
    {
        SimpleEventBus.Instance.OnMyCardRevealed?.Invoke(cardID);
        Debug.Log($"[Клиент] Сервер прислал информацию о моей карте: {cardID}");
    }

    public int GetMySide()
    {
        for (int i = 0; i < PlayerAssignments.Length; i++)
        {
            if (PlayerAssignments[i] == Runner.LocalPlayer)
            {
                return i;
            }
        }
        return -1; // Еще не назначено
    }

    private int GetPlayerIndex(PlayerRef player)
    {
        for (int i = 0; i < PlayerAssignments.Length; i++)
        {
            if (PlayerAssignments[i] == player) return i;
        }

        return -1; // Игрок не найден
    }

    private void ShufflePlayesrAssignmentsArray()
    {
        PlayerRef[] tempArray = PlayerAssignments.ToArray();

        // 2. Перемешиваем (Алгоритм Фишера-Йетса)
        for (int i = tempArray.Length - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);
            PlayerRef temp = tempArray[i];
            tempArray[i] = tempArray[randomIndex];
            tempArray[randomIndex] = temp;
        }

        PlayerAssignments.CopyFrom(tempArray, 0, tempArray.Length);
    }
}
