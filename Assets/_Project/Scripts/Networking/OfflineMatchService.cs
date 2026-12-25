using Volleyball3D.Ball;
using Volleyball3D.Core;

namespace Volleyball3D.Networking
{
    /// <summary>
    /// Zero-latency local implementation used when playing Offline vs AI.
    /// </summary>
    public class OfflineMatchService : INetworkMatchService
    {
        public bool IsOnline => false;
        public bool IsAuthority => true;
        public TeamSide LocalTeam => TeamSide.Home;

        public void SendContactIntent(BallContactEvent contact) { }
        public void BroadcastContact(BallContactEvent contact) { }
        public void BroadcastScore(int homePts, int awayPts, int homeSets, int awaySets, TeamSide serving, MatchPhase phase) { }
    }
}
