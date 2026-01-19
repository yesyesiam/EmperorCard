using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CardLoader
{
    private static Dictionary<string, CardData> _cardCache;

    public static void Initialize()
    {
        if (_cardCache != null) return;

        _cardCache = new Dictionary<string, CardData>();

        CardData[] allCards = Resources.LoadAll<CardData>("Cards");

        foreach (var card in allCards)
        {
            if (!_cardCache.ContainsKey(card.name))
            { 
                _cardCache.Add(card.name, card);
            }
        }

        Debug.Log($"Кеш карт готов. Загружено: {_cardCache.Count}");
    }

    public static CardData GetCard(string cardName)
    {
        if (_cardCache == null) Initialize();

        if (_cardCache.TryGetValue(cardName, out CardData card))
        {
            return card;
        }

        Debug.LogError($"Карта {cardName} не найдена в кеше!");
        return null;
    }
}
