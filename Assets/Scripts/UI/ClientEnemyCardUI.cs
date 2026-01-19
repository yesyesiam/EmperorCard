using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ClientEnemyCardUI : MonoBehaviour
{
    [Header("Prefabs")]
    public Image cardbackPrefab;

    public Transform selectedCardPosition;

    private Image selectedCard;

    private List<GameObject> _handCards = new();
    private int _handCardsCount = 0;

    private Sprite cardbackSprite;


    private void Awake()
    {
        cardbackSprite = cardbackPrefab.sprite;

        selectedCard = Instantiate(cardbackPrefab, transform.root);
        selectedCard.gameObject.name = selectedCard.gameObject.name + " Selected";
        selectedCard.gameObject.SetActive(false);

        CreatePool();
    }

    private void CreatePool()
    {
        _handCards = new();

        for (int i = 0; i < 5; i++)
        {
            GameObject cardObj = Instantiate(cardbackPrefab, transform).gameObject;
            cardObj.SetActive(false);
            _handCards.Add(cardObj);
        }
    }

    private void OnEnable()
    {
        SimpleEventBus.Instance.OnEnemyDeckUpdated += SpawnHand;
        SimpleEventBus.Instance.OnEnemyTurnEnded += DrawTurn;

        SimpleEventBus.Instance.Subscribe<CardRevealedEvent>(RevealCard);
        SimpleEventBus.Instance.Subscribe<TurnEndedEvent>(DrawTurn);
    }

    private void OnDisable()
    {
        SimpleEventBus.Instance.OnEnemyDeckUpdated -= SpawnHand;
        SimpleEventBus.Instance.OnEnemyTurnEnded -= DrawTurn;

        SimpleEventBus.Instance.Unsubscribe<CardRevealedEvent>(RevealCard);
        SimpleEventBus.Instance.Unsubscribe<TurnEndedEvent>(DrawTurn);
    }

    public void Reset()
    {
        Cleanup();
        // туду : мб еще чистить карты и selectedCard. а потом заново создавать.
        // ну или не париться и оставить так
    }

    private void Cleanup()
    {
        selectedCard.transform.DOKill();
        selectedCard.sprite = cardbackSprite;
        selectedCard.gameObject.SetActive(false);

        foreach (var card in _handCards)
        {
            card.SetActive(false);
        }
    }

    private void SpawnHand(int number = 5)
    {
        Cleanup();

        _handCardsCount = Mathf.Min(number, 5);

        for (int i = 0; i < _handCardsCount; i++)
        {
            _handCards[i].SetActive(true);
        }
    }

    private void DrawTurn(TurnEndedEvent param)
    {
        DrawTurn();
    }

    [ContextMenu("DrawTurn")]
    private void DrawTurn()
    {
        if (_handCardsCount <= 0) return;

        int randomIndex = 0; //Random.Range(0, _handCardsCount);
        var card = _handCards[randomIndex];

        card.SetActive(false);
        selectedCard.transform.position = card.transform.position;
        selectedCard.gameObject.SetActive(true);

        selectedCard.transform.DOMove(selectedCardPosition.position, AnimationConstants.MoveInDuration, snapping: true);
    }

    private void RevealCard(CardRevealedEvent param)
    {
        RevealCard(param.card);
    }

    private void RevealCard(CardData.CardType card)
    {
        var cardData = CardLoader.GetCard(card.ToString());

        ShowFrontSide(cardData);
    }

    private void ShowFrontSide(CardData data)
    {
        if (!selectedCard.gameObject.activeSelf)
        {
            return;
        }

        var cardImage = selectedCard;

        float halfDuration = AnimationConstants.FlipDuration / 2;

        Sequence flipSeq = DOTween.Sequence();

        // 1. Сжимаем до 0
        flipSeq.Append(cardImage.transform.DOScaleX(0, halfDuration).SetEase(Ease.InQuad));

        // 2. Меняем спрайт ровно в этот момент
        flipSeq.AppendCallback(() =>
        {
            cardImage.sprite = data.frontSprite;
        });

        // 3. Разжимаем обратно до 1
        flipSeq.Append(cardImage.transform.DOScaleX(1, halfDuration).SetEase(Ease.OutQuad));
    }

    private void LateUpdate()
    {
        SimpleEventBus.Instance.ExecuteQueue();
    }
}
