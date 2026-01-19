using UnityEngine;

[CreateAssetMenu(fileName = "CardData", menuName = "Kaiji/CardData")]
public class CardData : ScriptableObject
{
    public enum CardType : byte { None, Citizen, Emperor, Slave }
    public CardType type;
    public Sprite frontSprite;
    public Sprite backSprite;
}