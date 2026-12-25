using Volleyball3D.Ball;
using Volleyball3D.Core;

namespace Volleyball3D.Networking
{
    /// <summary>
    /// Decouples match simulation from the chosen transport layer so the exact same 6v6 code works for:
    /// - Offline AI (OfflineMatchService)
    /// - Unity Netcode for GameObjects + Relay/Lobby (NetcodeMatchAdapter)
    /// - Photon Fusion 2 (drop-in implementation later)
    /// </summary>
    public interface INetworkMatchService
    {
        bool IsOnline { get; }
        bool IsAuthority { get; }
        TeamSide LocalTeam { get; }

        void SendContactIntent(BallContactEvent contact);
        void BroadcastContact(BallContactEvent contact);
        void BroadcastScore(int homePts, int awayPts, int homeSets, int awaySets, TeamSide serving, MatchPhase phase);
    }
}
