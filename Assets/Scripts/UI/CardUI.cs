using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardUI : MonoBehaviour, IPointerClickHandler
{
    public Action<CardUI> OnClick;

    public Image cardImage;

    [HideInInspector] public CardData cardData;

    public Transform placeholder;
    public Vector3 holderPosition => placeholder != null ? placeholder.position : Vector3.zero;

    public void Setup(CardData data)
    {
        cardData = data;
        cardImage.sprite = data.frontSprite;
        transform.name = data.type.ToString();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnClick?.Invoke(this);
    }

    private void OnDestroy()
    {
        OnClick = null;
    }
}
