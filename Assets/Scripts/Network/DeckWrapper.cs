using Fusion;
using static CardData;

public struct DeckWrapper : INetworkStruct
{
    [Networked, Capacity(5)] public NetworkArray<CardType> Cards => default;
    public int Count;

    public uint StateHash;
}