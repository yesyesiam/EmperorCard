using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class Deck
{
    public List<CardData> cards = new(5);
    public List<CardData> CardsCopy => cards.ToList();

    public Deck(bool isEmperorSide)
    {
        var citizen = Resources.Load<CardData>("Cards/Citizen");  // Загрузи из Resources
        for (int i = 0; i < 4; i++) cards.Add(citizen);
        cards.Add(isEmperorSide ? Resources.Load<CardData>("Cards/Emperor") : Resources.Load<CardData>("Cards/Slave"));
        Shuffle();
    }

    public void Shuffle() => cards = cards.OrderBy(x => Random.value).ToList();

    public int Count => cards.Count;

    public CardData Draw()
    {
        var card = cards[0];
        cards.RemoveAt(0);
        return card;
    }

    public CardData Draw(CardData.CardType cardType)
    {
        int index = cards.FindIndex(c => c.type == cardType);

        if (index == -1)
        {
            return null;
        }

        CardData foundCard = cards[index];

        // Удаляем карту из списка по индексу
        cards.RemoveAt(index);

        return foundCard;
    }

    public int GetSpecialCount() => cards.Count(c => c.type != CardData.CardType.Citizen);  // Сколько Emperor/Slave осталось
}