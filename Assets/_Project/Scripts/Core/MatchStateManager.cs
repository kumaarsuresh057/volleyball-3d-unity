using System;
using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Networking;
using Volleyball3D.Players;

namespace Volleyball3D.Core
{
    /// <summary>
    /// Authoritative 6v6 match rules engine:
    /// - Rally scoring (25 pts win by 2; 15 pts in deciding set)
    /// - Serve rotation (Zone 1 server, clockwise rotation on side-out)
    /// - 3-touch rule (blocks do not count toward the 3 touches)
    /// - Double-contact protection (same player cannot touch twice consecutively except after block)
    /// In multiplayer, only the host/server advances authoritative state and broadcasts events.
    /// </summary>
    public class MatchStateManager : MonoBehaviour
    {
        [Header("Match Settings")]
        [SerializeField] private GameMode gameMode = GameMode.OfflineVsAI;
        [SerializeField] private int setsToWin = VolleyballConstants.SetsToWinBestOf3;
        [SerializeField] private int pointsPerSet = VolleyballConstants.DefaultPointsToWinSet;
        [SerializeField] private int decidingSetPoints = VolleyballConstants.DecidingSetPoints;
        [SerializeField] private float pointCelebrationDelay = 2.0f;

        [Header("References")]
        [SerializeField] private VolleyballPhysics ballPhysics;
        [SerializeField] private TeamRoster homeRoster;
        [SerializeField] private TeamRoster awayRoster;

        public GameMode CurrentMode => gameMode;
        public MatchPhase Phase { get; private set; } = MatchPhase.WaitingForPlayers;
        public TeamSide ServingTeam { get; private set; } = TeamSide.Home;
        public TeamSide LastTouchTeam { get; private set; } = TeamSide.Home;
        public int LastTouchPlayerId { get; private set; } = -1;
        public int CurrentTouchCount { get; private set; }
        public int HomeScore { get; private set; }
        public int AwayScore { get; private set; }
        public int HomeSetsWon { get; private set; }
        public int AwaySetsWon { get; private set; }
        public int CurrentSetNumber => HomeSetsWon + AwaySetsWon + 1;

        public event Action<MatchPhase> OnPhaseChanged;
        public event Action<int, int, int, int> OnScoreChanged; // homePts, awayPts, homeSets, awaySets
        public event Action<TeamSide, FaultReason> OnPointScored;
        public event Action<TeamSide> OnTeamRotated;
        public event Action<TeamSide> OnMatchEnded;
        public event Action<BallContactEvent> OnValidContact;

        private INetworkMatchService networkService;
        private float phaseTimer;
        private bool isServingInFlight;
        private bool hasAuthority = true;

        public void Initialize(INetworkMatchService service, GameMode mode)
        {
            networkService = service;
            gameMode = mode;
            hasAuthority = service == null || service.IsAuthority;

            if (ballPhysics != null)
            {
                ballPhysics.OnFloorHit += HandleBallFloorHit;
                ballPhysics.OnNetFault += HandleBallNetFault;
            }

            StartNewMatch(TeamSide.Home);
        }

        private void OnDestroy()
        {
            if (ballPhysics != null)
            {
                ballPhysics.OnFloorHit -= HandleBallFloorHit;
                ballPhysics.OnNetFault -= HandleBallNetFault;
            }
        }

        public void StartNewMatch(TeamSide firstServer)
        {
            HomeScore = 0;
            AwayScore = 0;
            HomeSetsWon = 0;
            AwaySetsWon = 0;
            ServingTeam = firstServer;

            homeRoster?.ResetRotation();
            awayRoster?.ResetRotation();

            OnScoreChanged?.Invoke(HomeScore, AwayScore, HomeSetsWon, AwaySetsWon);
            PreparePreServe();
        }

        private void Update()
        {
            if (!hasAuthority) return;

            if (Phase == MatchPhase.PointAwarded || Phase == MatchPhase.SetOver)
            {
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    if (Phase == MatchPhase.SetOver)
                    {
                        HomeScore = 0;
                        AwayScore = 0;
                        homeRoster?.ResetRotation();
                        awayRoster?.ResetRotation();
                        OnScoreChanged?.Invoke(HomeScore, AwayScore, HomeSetsWon, AwaySetsWon);
                    }
                    PreparePreServe();
                }
            }
        }

        private void PreparePreServe()
        {
            CurrentTouchCount = 0;
            LastTouchPlayerId = -1;
            isServingInFlight = false;

            homeRoster?.PlacePlayersInFormation(ServingTeam == TeamSide.Home);
            awayRoster?.PlacePlayersInFormation(ServingTeam == TeamSide.Away);

            PlayerController server = GetRoster(ServingTeam)?.GetServer();
            if (server != null && ballPhysics != null)
            {
                Vector3 handPos = server.transform.position + Vector3.up * 1.35f + server.transform.forward * 0.35f;
                ballPhysics.HoldAt(handPos);
            }

            SetPhase(MatchPhase.PreServe);
        }

        /// <summary>
        /// Attempts to process a ball contact intent from either local input, AI, or a remote peer.
        /// Returns false if rejected by rule check (authority mismatch, wrong phase, etc.).
        /// </summary>
        public bool TryRegisterContact(BallContactEvent contact)
        {
            if (!hasAuthority)
            {
                networkService?.SendContactIntent(contact);
                return false;
            }

            if (contact.TouchType == TouchType.Serve)
            {
                if (Phase != MatchPhase.PreServe && Phase != MatchPhase.ServeToss)
                    return false;
                if (contact.Team != ServingTeam)
                    return false;

                isServingInFlight = true;
                LastTouchTeam = contact.Team;
                LastTouchPlayerId = contact.PlayerId;
                CurrentTouchCount = 0; // Serve does not count toward receiving team's 3 touches
                ApplyAndBroadcastContact(contact);
                SetPhase(MatchPhase.RallyInPlay);
                return true;
            }

            if (Phase != MatchPhase.RallyInPlay)
                return false;

            bool sameTeam = contact.Team == LastTouchTeam;

            // Block does not count toward the 3-touch limit and resets double-contact restriction.
            if (contact.TouchType == TouchType.Block)
            {
                LastTouchTeam = contact.Team;
                LastTouchPlayerId = contact.PlayerId;
                CurrentTouchCount = 0;
                ApplyAndBroadcastContact(contact);
                return true;
            }

            if (sameTeam && !isServingInFlight)
            {
                if (contact.PlayerId == LastTouchPlayerId)
                {
                    AwardPoint(Opposite(contact.Team), FaultReason.DoubleContact);
                    return false;
                }

                CurrentTouchCount++;
                if (CurrentTouchCount > VolleyballConstants.MaxTouchesPerSide)
                {
                    AwardPoint(Opposite(contact.Team), FaultReason.FourTouches);
                    return false;
                }
            }
            else
            {
                isServingInFlight = false;
                LastTouchTeam = contact.Team;
                CurrentTouchCount = 1;
            }

            LastTouchPlayerId = contact.PlayerId;
            ApplyAndBroadcastContact(contact);
            return true;
        }

        private void ApplyAndBroadcastContact(BallContactEvent contact)
        {
            ballPhysics?.Launch(contact.HitPosition, contact.LaunchVelocity, contact.Spin, contact.ServerTime);
            networkService?.BroadcastContact(contact);
            OnValidContact?.Invoke(contact);
        }

        /// <summary>
        /// Called on non-authoritative clients when the server broadcasts a validated contact.
        /// </summary>
        public void ApplyRemoteContact(BallContactEvent contact)
        {
            LastTouchTeam = contact.Team;
            LastTouchPlayerId = contact.PlayerId;
            ballPhysics?.Launch(contact.HitPosition, contact.LaunchVelocity, contact.Spin, contact.ServerTime);
            OnValidContact?.Invoke(contact);
        }

        public void ApplyRemoteScore(int homePts, int awayPts, int homeSets, int awaySets, TeamSide serving, MatchPhase phase)
        {
            HomeScore = homePts;
            AwayScore = awayPts;
            HomeSetsWon = homeSets;
            AwaySetsWon = awaySets;
            ServingTeam = serving;
            OnScoreChanged?.Invoke(HomeScore, AwayScore, HomeSetsWon, AwaySetsWon);
            SetPhase(phase);
        }

        private void HandleBallFloorHit(Vector3 impactPoint)
        {
            if (!hasAuthority || Phase != MatchPhase.RallyInPlay)
                return;

            bool isIn = VolleyballConstants.IsInsideCourt(impactPoint.x, impactPoint.z, VolleyballConstants.BallRadius * 0.5f);
            TeamSide sideLanded = impactPoint.z < 0f ? TeamSide.Home : TeamSide.Away;

            if (isIn)
            {
                AwardPoint(Opposite(sideLanded), FaultReason.FloorIn);
            }
            else
            {
                AwardPoint(Opposite(LastTouchTeam), FaultReason.OutOfBounds);
            }
        }

        private void HandleBallNetFault()
        {
            if (!hasAuthority || Phase != MatchPhase.RallyInPlay)
                return;

            AwardPoint(Opposite(LastTouchTeam), FaultReason.NetFault);
        }

        public void AwardPoint(TeamSide winner, FaultReason reason)
        {
            if (!hasAuthority) return;
            if (Phase == MatchPhase.PointAwarded || Phase == MatchPhase.SetOver || Phase == MatchPhase.MatchOver)
                return;

            if (winner == TeamSide.Home) HomeScore++;
            else AwayScore++;

            OnPointScored?.Invoke(winner, reason);

            bool sideOut = winner != ServingTeam;
            ServingTeam = winner;

            int targetPoints = CurrentSetNumber >= (setsToWin * 2 - 1) ? decidingSetPoints : pointsPerSet;
            bool homeWonSet = HomeScore >= targetPoints && (HomeScore - AwayScore) >= 2;
            bool awayWonSet = AwayScore >= targetPoints && (AwayScore - HomeScore) >= 2;

            if (homeWonSet || awayWonSet)
            {
                if (homeWonSet) HomeSetsWon++;
                else AwaySetsWon++;

                OnScoreChanged?.Invoke(HomeScore, AwayScore, HomeSetsWon, AwaySetsWon);
                networkService?.BroadcastScore(HomeScore, AwayScore, HomeSetsWon, AwaySetsWon, ServingTeam, MatchPhase.SetOver);

                if (HomeSetsWon >= setsToWin || AwaySetsWon >= setsToWin)
                {
                    SetPhase(MatchPhase.MatchOver);
                    OnMatchEnded?.Invoke(HomeSetsWon >= setsToWin ? TeamSide.Home : TeamSide.Away);
                }
                else
                {
                    phaseTimer = pointCelebrationDelay + 1.5f;
                    SetPhase(MatchPhase.SetOver);
                }
                return;
            }

            if (sideOut)
            {
                GetRoster(winner)?.RotateClockwise();
                OnTeamRotated?.Invoke(winner);
            }

            OnScoreChanged?.Invoke(HomeScore, AwayScore, HomeSetsWon, AwaySetsWon);
            networkService?.BroadcastScore(HomeScore, AwayScore, HomeSetsWon, AwaySetsWon, ServingTeam, MatchPhase.PointAwarded);
            phaseTimer = pointCelebrationDelay;
            SetPhase(MatchPhase.PointAwarded);
        }

        private void SetPhase(MatchPhase newPhase)
        {
            if (Phase == newPhase) return;
            Phase = newPhase;
            OnPhaseChanged?.Invoke(newPhase);
        }

        public TeamRoster GetRoster(TeamSide side) => side == TeamSide.Home ? homeRoster : awayRoster;
        public static TeamSide Opposite(TeamSide side) => side == TeamSide.Home ? TeamSide.Away : TeamSide.Home;
    }
}
