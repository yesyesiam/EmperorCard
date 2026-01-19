using DG.Tweening;
using Fusion;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

public class ClientCardUI : MonoBehaviour
{
    private BattleManager _battleManager;

    [Header("Prefabs")]
    public CardUI cardPrefab;
    public GameObject placeholderPrefab;

    public RectTransform container;

    public Transform selectedCardPosition;

    [Header("Button")]
    public Button confirmBtn;

    private List<CardUI> handCards = new();
    private List<Transform> holders = new();
    private List<CardData> _cardsData;

    private CardUI _selectedCard;

    private ObjectPool<CardUI> _cardsPool;

    private bool turnConfirmed = false;

    private void Awake()
    {
        InstantiatePlaceholders();
        CreateCardUIPool();
    }

    public void Initialize(BattleManager battleManager)
    {
        _battleManager = battleManager;
    }

    private void OnEnable()
    {
        SimpleEventBus.Instance.OnMyDeckUpdated += UpdateCardsDisplay;
        SimpleEventBus.Instance.OnTurnStatusChanged += UpdateButtonState;

        SimpleEventBus.Instance.OnMyCardRevealed += DrawClientTurn;

        confirmBtn.onClick.AddListener(OnConfirmButtonClicked);
    }

    private void OnDisable()
    {
        SimpleEventBus.Instance.OnMyDeckUpdated -= UpdateCardsDisplay;
        SimpleEventBus.Instance.OnTurnStatusChanged -= UpdateButtonState;
        SimpleEventBus.Instance.OnMyCardRevealed -= DrawClientTurn;

        confirmBtn.onClick.RemoveListener(OnConfirmButtonClicked);
    }

    public void Reset()
    {
        Cleanup();
        UpdateButtonState(false);
    }

    private void Cleanup()
    {
        foreach (Transform placceholder in holders)
        {
            placceholder.gameObject.SetActive(false);
        }

        foreach (var card in handCards)
        {
            card.transform.DOKill();
            _cardsPool.Release(card);
        }

        handCards.Clear();
    }

    private void InstantiatePlaceholders()
    {
        for (int i = 0; i < 5; i++)
        {
            var holderObj = Instantiate(placeholderPrefab, container.transform);
            holderObj.SetActive(false);
            holders.Add(holderObj.transform);
        }
    }

    private void CreateCardUIPool()
    {
        _cardsPool = new ObjectPool<CardUI>(
            createFunc: () =>
            {
                CardUI cardObj = Instantiate(cardPrefab, transform);
                return cardObj;
            },
            actionOnGet: card =>  card.gameObject.SetActive(true),
            actionOnRelease: card => card.gameObject.SetActive(false),
            defaultCapacity: 5,
            maxSize: 5
        );
    }

    private void UpdateCardsDisplay(CardData.CardType[] cards, bool alreadyMadeTurn)
    {
        Debug.Log($"UI: Получено карт: {cards.Length}.\n Отрисовка карт.");

        List<CardData> cardsData = new();

        foreach (var card in cards)
        {
            var cardData = CardLoader.GetCard(card.ToString());
            cardsData.Add(cardData);
        }

        SetDeck(cardsData);
        UpdateButtonState(_battleManager.MyTurn && cardsData.Count > 0);

        if (alreadyMadeTurn)
        {
            _battleManager.RPC_AskServerAboutMyCard();
            Debug.Log("Клиент ЮИ спрашивает про карту");
        }
    }

    private void SetDeck(List<CardData> cards)
    {
        _cardsData = cards;
        _selectedCard = null;

        turnConfirmed = false;

        StartCoroutine(SpawnHand());
    }

    private IEnumerator SpawnHand()
    {
        Cleanup();

        int count = _cardsData.Count;

        for (int i = 0; i < count; i++)
        {
            holders[i].gameObject.SetActive(true);
        }

        yield return null;

        for (int i = 0; i < count; i++)
        {
            CardUI cardUI = _cardsPool.Get();
            cardUI.transform.position = holders[i].position;
            cardUI.Setup(_cardsData[i]);
            cardUI.OnClick = HandleCardClick;
            cardUI.placeholder = holders[i];
            handCards.Add(cardUI);
        }
    }

    public void OnConfirmButtonClicked()
    {
        if (_selectedCard != null && _battleManager != null)
        {
            _battleManager.RPC_PlayerSelectedCard(_selectedCard.cardData.type);

            turnConfirmed = true;
        }
    }

    // блочить сразу не ждя ответа от сервера
    private void UpdateButtonState(bool state) => confirmBtn.interactable = state;

    private void HandleCardClick(CardUI card)
    {
        if (turnConfirmed) return;

        if (_selectedCard == card)
        {
            _selectedCard = null;

            card.transform.DOMove(card.holderPosition, AnimationConstants.MoveOutDuration, snapping: true);
        }
        else
        {
            if (_selectedCard != null)
            {
                _selectedCard.transform.DOMove(_selectedCard.holderPosition, AnimationConstants.MoveOutDuration, snapping: true);
            }

            _selectedCard = card;

            card.transform.SetAsLastSibling();
            card.transform.DOMove(selectedCardPosition.position, AnimationConstants.MoveInDuration, snapping: true);
        }
    }

    private void DrawClientTurn(CardData.CardType card)
    {
        if (handCards.Count <= 0) return;

        var index = handCards.FindIndex(x => x.cardData.type == card);

        HandleCardClick(handCards[index]);

        turnConfirmed = true;
    }
}
