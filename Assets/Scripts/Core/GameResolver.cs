using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static CardData;

public class GameResolver : MonoBehaviour
{
    public enum Outcome { Win, Lose, Draw }

    public static (Outcome playerOutcome, int multiplier) Resolve(CardType playerCard, CardType opponentCard)
    {
        if (playerCard == opponentCard) return (Outcome.Draw, 1);

        // Emperor > Citizen
        if (playerCard == CardData.CardType.Emperor && opponentCard == CardData.CardType.Citizen)
            return (Outcome.Win, 1);
        if (playerCard == CardData.CardType.Citizen && opponentCard == CardData.CardType.Emperor)
            return (Outcome.Lose, 1);

        // Citizen > Slave
        if (playerCard == CardData.CardType.Citizen && opponentCard == CardData.CardType.Slave)
            return (Outcome.Win, 1);
        if (playerCard == CardData.CardType.Slave && opponentCard == CardData.CardType.Citizen)
            return (Outcome.Lose, 1);

        // Slave > Emperor (ט םאמבמנמע)
        if (playerCard == CardData.CardType.Slave && opponentCard == CardData.CardType.Emperor)
            return (Outcome.Win, 5);  // x5 הכÿ Slave side!
        if (playerCard == CardData.CardType.Emperor && opponentCard == CardData.CardType.Slave)
            return (Outcome.Lose, 1);

        return (Outcome.Draw, 1);  // Fallback
    }
}
