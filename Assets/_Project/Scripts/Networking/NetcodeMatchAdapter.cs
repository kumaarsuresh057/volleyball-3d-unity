using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;

#if UNITY_NETCODE
using Unity.Netcode;
#endif

namespace Volleyball3D.Networking
{
    /// <summary>
    /// Realtime multiplayer adapter for Unity Netcode for GameObjects (NGO) + Relay/Lobby.
    /// Compiles cleanly even before NGO is installed.
    /// Once you install `com.unity.netcode.gameobjects` and define `UNITY_NETCODE` in
    /// Player Settings > Scripting Define Symbols, this class activates ServerRpc/ClientRpc sync.
    /// </summary>
    #if UNITY_NETCODE
    public class NetcodeMatchAdapter : NetworkBehaviour, INetworkMatchService
    #else
    public class NetcodeMatchAdapter : MonoBehaviour, INetworkMatchService
    #endif
    {
        [SerializeField] private MatchStateManager matchManager;

        #if UNITY_NETCODE
        public bool IsOnline => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        public bool IsAuthority => !IsOnline || IsServer;
        public TeamSide LocalTeam => IsServer ? TeamSide.Home : TeamSide.Away;

        public void SendContactIntent(BallContactEvent contact)
        {
            SubmitContactServerRpc(
                (byte)contact.Team,
                contact.PlayerId,
                (byte)contact.TouchType,
                contact.HitPosition,
                contact.LaunchVelocity,
                contact.Spin
            );
        }

        public void BroadcastContact(BallContactEvent contact)
        {
            if (!IsServer) return;
            BroadcastContactClientRpc(
                (byte)contact.Team,
                contact.PlayerId,
                (byte)contact.TouchType,
                contact.HitPosition,
                contact.LaunchVelocity,
                contact.Spin,
                NetworkManager.Singleton.ServerTime.Time
            );
        }

        public void BroadcastScore(int homePts, int awayPts, int homeSets, int awaySets, TeamSide serving, MatchPhase phase)
        {
            if (!IsServer) return;
            BroadcastScoreClientRpc(homePts, awayPts, homeSets, awaySets, (byte)serving, (byte)phase);
        }

        [ServerRpc(RequireOwnership = false)]
        private void SubmitContactServerRpc(byte team, int playerId, byte touchType, Vector3 pos, Vector3 vel, Vector3 spin)
        {
            matchManager?.TryRegisterContact(new BallContactEvent
            {
                Team = (TeamSide)team,
                PlayerId = playerId,
                TouchType = (TouchType)touchType,
                HitPosition = pos,
                LaunchVelocity = vel,
                Spin = spin,
                ServerTime = NetworkManager.Singleton.ServerTime.Time
            });
        }

        [ClientRpc]
        private void BroadcastContactClientRpc(byte team, int playerId, byte touchType, Vector3 pos, Vector3 vel, Vector3 spin, double serverTime)
        {
            if (IsServer) return; // Host already simulated locally
            matchManager?.ApplyRemoteContact(new BallContactEvent
            {
                Team = (TeamSide)team,
                PlayerId = playerId,
                TouchType = (TouchType)touchType,
                HitPosition = pos,
                LaunchVelocity = vel,
                Spin = spin,
                ServerTime = serverTime
            });
        }

        [ClientRpc]
        private void BroadcastScoreClientRpc(int homePts, int awayPts, int homeSets, int awaySets, byte serving, byte phase)
        {
            if (IsServer) return;
            matchManager?.ApplyRemoteScore(homePts, awayPts, homeSets, awaySets, (TeamSide)serving, (MatchPhase)phase);
        }
        #else
        public bool IsOnline => false;
        public bool IsAuthority => true;
        public TeamSide LocalTeam => TeamSide.Home;

        public void SendContactIntent(BallContactEvent contact) =>
            Debug.LogWarning("[NetcodeMatchAdapter] Install Unity Netcode for GameObjects and add UNITY_NETCODE define symbol.");
        public void BroadcastContact(BallContactEvent contact) { }
        public void BroadcastScore(int homePts, int awayPts, int homeSets, int awaySets, TeamSide serving, MatchPhase phase) { }
        #endif
    }
}
