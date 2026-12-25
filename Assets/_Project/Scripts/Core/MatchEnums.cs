namespace Volleyball3D.Core
{
    public enum TeamSide
    {
        Home = 0, // Defends Z < 0
        Away = 1  // Defends Z > 0
    }

    public enum GameMode
    {
        OfflineVsAI = 0,
        Online1v1WithAI = 1,
        OnlineCoop2v2WithAI = 2,
        OnlineFull6v6 = 3
    }

    public enum AIDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
        Pro = 3
    }

    public enum PlayerRole
    {
        Setter = 0,           // S
        OutsideHitter1 = 1,   // OH1
        OutsideHitter2 = 2,   // OH2
        MiddleBlocker1 = 3,   // MB1
        MiddleBlocker2 = 4,   // MB2
        Opposite = 5,         // OPP
        Libero = 6            // L (swaps into back-row MB slot)
    }

    /// <summary>
    /// Standard indoor volleyball zones (1 = back-right server, counter-clockwise to 6).
    /// </summary>
    public enum CourtZone
    {
        Zone1_BackRight = 1,
        Zone2_FrontRight = 2,
        Zone3_FrontCenter = 3,
        Zone4_FrontLeft = 4,
        Zone5_BackLeft = 5,
        Zone6_BackCenter = 6
    }

    public enum MatchPhase
    {
        WaitingForPlayers = 0,
        PreServe = 1,
        ServeToss = 2,
        RallyInPlay = 3,
        PointAwarded = 4,
        Rotating = 5,
        SetOver = 6,
        MatchOver = 7
    }

    public enum TouchType
    {
        None = 0,
        Serve = 1,
        Bump = 2,
        Dive = 3,
        Set = 4,
        Spike = 5,
        Tip = 6,
        Block = 7
    }

    public enum FaultReason
    {
        None = 0,
        FloorIn = 1,
        OutOfBounds = 2,
        NetFault = 3,
        FourTouches = 4,
        DoubleContact = 5,
        ServeFootFault = 6
    }
}
