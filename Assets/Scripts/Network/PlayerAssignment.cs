using Fusion;

public struct PlayerAssignment : INetworkStruct
{
    public PlayerRef Player; // Ссылка на игрока
    //public int SideId;       // 0 - сторона А, 1 - сторона Б
    //public NetworkBool IsReady;
}