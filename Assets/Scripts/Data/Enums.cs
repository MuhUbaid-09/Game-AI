namespace ValetNgebut.Data
{
    public enum GameState
    {
        MainMenu,
        ShiftIntro,
        ShiftActive,
        Paused,
        ShiftSummary,
        UpgradeShop,
        GameOver,
        Victory
    }

    public enum CarState
    {
        IncomingLobby,
        WaitingDropOff,
        DrivenToPark,
        Parked,
        RequestedPickUp,
        DrivenToPickUp,
        Leaving,
        AbandonedLocked
    }

    public enum CarType
    {
        CityCar,
        Sport,
        SUV
    }

    public enum NPCState
    {
        Cruising,
        Blocked
    }

    public enum UpgradeType
    {
        Speed,
        Handling,
        Mood,
        Tip
    }

    public enum GuestType
    {
        Normal,
        VIP
    }

    public enum GuestMode
    {
        DropOff,
        PickUp
    }
}
