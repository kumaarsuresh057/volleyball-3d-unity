using UnityEngine;
using Volleyball3D.Ball;
using Volleyball3D.Core;
using Volleyball3D.Players;

namespace Volleyball3D.AI
{
    /// <summary>
    /// Role-based 6v6 AI controller. Can drive all 6 players on the opposing side (offline mode)
    /// OR the 5 AI teammates accompanying a human player in 1v1 / 2v2 online modes.
    /// </summary>
    public class TeamAIController : MonoBehaviour
    {
        [SerializeField] private TeamSide teamSide = TeamSide.Away;
        [SerializeField] private AIDifficulty difficulty = AIDifficulty.Medium;
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private VolleyballPhysics ballPhysics;
        [SerializeField] private TeamRoster roster;

        private float serveWaitTimer = -1f;
        private int activeTargetPlayerId = -1;

        public void SetDifficulty(AIDifficulty diff) => difficulty = diff;

        private void Update()
        {
            if (matchManager == null || ballPhysics == null || roster == null)
                return;

            // Only run AI serve logic when this team owns the serve and server is AI-controlled
            if (matchManager.Phase == MatchPhase.PreServe && matchManager.ServingTeam == teamSide)
            {
                PlayerController server = roster.GetServer();
                if (server != null && !server.IsHumanControlled)
                {
                    if (serveWaitTimer < 0f) serveWaitTimer = 1.1f;
                    serveWaitTimer -= Time.deltaTime;
                    if (serveWaitTimer <= 0f)
                    {
                        serveWaitTimer = -1f;
                        ExecuteAIServe(server);
                    }
                }
                return;
            }
            serveWaitTimer = -1f;

            if (matchManager.Phase != MatchPhase.RallyInPlay)
                return;

            Vector3 landing = ballPhysics.PredictedLandingPoint;
            bool ballOnOurSide = (teamSide == TeamSide.Home && landing.z < 0.25f)
                              || (teamSide == TeamSide.Away && landing.z > -0.25f);

            if (!ballOnOurSide)
            {
                activeTargetPlayerId = -1;
                ReturnTeammatesToBase();
                return;
            }

            // Pick best responder for the current touch count (0/1 = receiver/setter, 2 = hitter)
            PlayerController responder = ChooseResponder(landing);
            if (responder == null) return;

            activeTargetPlayerId = responder.PlayerId;

            foreach (var p in roster.Players)
            {
                if (p == null || p.IsHumanControlled) continue;

                if (p.PlayerId == activeTargetPlayerId)
                {
                    p.MoveTowards(landing, GetSpeedMultiplier());
                    TryExecuteAITouch(p);
                }
                else if (p.IsFrontRow && matchManager.CurrentTouchCount == 2 && matchManager.LastTouchTeam != teamSide)
                {
                    // Front row moves to cover/block lane
                    Vector3 blockSpot = new Vector3(Mathf.Clamp(landing.x, -3.2f, 3.2f), 0f, teamSide == TeamSide.Home ? -0.65f : 0.65f);
                    p.MoveTowards(blockSpot, 0.8f);
                }
                else
                {
                    p.MoveTowards(roster.GetZoneBasePosition(p.CurrentZone), 0.72f);
                }
            }
        }

        private PlayerController ChooseResponder(Vector3 landing)
        {
            bool ourPossession = matchManager.LastTouchTeam == teamSide;
            int touch = ourPossession ? matchManager.CurrentTouchCount : 0;

            if (touch == 1)
            {
                PlayerController setter = roster.GetSetter();
                if (setter != null && setter.PlayerId != matchManager.LastTouchPlayerId)
                    return setter;
            }

            return roster.GetClosestTo(landing, ourPossession ? matchManager.LastTouchPlayerId : -1);
        }

        private void ReturnTeammatesToBase()
        {
            foreach (var p in roster.Players)
            {
                if (p == null || p.IsHumanControlled) continue;
                p.MoveTowards(roster.GetZoneBasePosition(p.CurrentZone), 0.75f);
            }
        }

        private void TryExecuteAITouch(PlayerController p)
        {
            if (!p.CanReachBall(ballPhysics.Position, 0.35f)) return;

            bool ourPossession = matchManager.LastTouchTeam == teamSide;
            int touch = ourPossession ? matchManager.CurrentTouchCount : 0;
            float inaccuracy = GetInaccuracy();
            float oppZSign = teamSide == TeamSide.Home ? 1f : -1f;

            TouchType type;
            Vector3 target;
            float flightTime;
            Vector3 spin = Vector3.zero;

            if (touch == 0)
            {
                // First contact: bump high toward setter near the net
                type = TouchType.Bump;
                PlayerController setter = roster.GetSetter();
                target = setter != null
                    ? new Vector3(Mathf.Clamp(setter.transform.position.x, -2f, 2f), 3.1f, -oppZSign * 1.1f)
                    : new Vector3(0f, 3.1f, -oppZSign * 1.2f);
                flightTime = 1.05f;
            }
            else if (touch == 1)
            {
                // Second contact: set outside/opposite/middle
                type = TouchType.Set;
                float hitX = Random.Range(-3.2f, 3.2f);
                target = new Vector3(hitX, 3.25f, -oppZSign * 0.9f);
                flightTime = 0.95f;
            }
            else
            {
                // Third contact: attack over the net with topspin
                type = TouchType.Spike;
                p.TryJump(0.9f);
                target = new Vector3(
                    Random.Range(-3.6f, 3.6f) + Random.Range(-inaccuracy, inaccuracy),
                    0.15f,
                    oppZSign * Random.Range(3.2f, 8.2f)
                );
                flightTime = Mathf.Lerp(0.95f, 0.52f, (int)difficulty / 3f);
                spin = new Vector3(oppZSign * 18f, 0f, 0f);
            }

            Vector3 startPos = ballPhysics.Position;
            Vector3 velocity = VolleyballPhysics.SolveArcVelocity(startPos, target, flightTime);

            p.TriggerContactCooldown();
            matchManager.TryRegisterContact(new BallContactEvent
            {
                Team = teamSide,
                PlayerId = p.PlayerId,
                TouchType = type,
                HitPosition = startPos,
                LaunchVelocity = velocity,
                Spin = spin,
                ServerTime = Time.timeAsDouble
            });
        }

        private void ExecuteAIServe(PlayerController server)
        {
            float oppZSign = teamSide == TeamSide.Home ? 1f : -1f;
            float inaccuracy = GetInaccuracy();
            Vector3 startPos = server.transform.position + Vector3.up * 2.15f;
            Vector3 target = new Vector3(
                Random.Range(-3.2f, 3.2f) + Random.Range(-inaccuracy, inaccuracy),
                0.2f,
                oppZSign * Random.Range(4.0f, 7.8f)
            );
            float flightTime = Mathf.Lerp(1.35f, 0.85f, (int)difficulty / 3f);
            Vector3 velocity = VolleyballPhysics.SolveArcVelocity(startPos, target, flightTime);

            server.TriggerContactCooldown();
            matchManager.TryRegisterContact(new BallContactEvent
            {
                Team = teamSide,
                PlayerId = server.PlayerId,
                TouchType = TouchType.Serve,
                HitPosition = startPos,
                LaunchVelocity = velocity,
                Spin = new Vector3(oppZSign * 12f, 0f, 0f),
                ServerTime = Time.timeAsDouble
            });
        }

        private float GetSpeedMultiplier() => difficulty switch
        {
            AIDifficulty.Easy => 0.72f,
            AIDifficulty.Medium => 0.88f,
            AIDifficulty.Hard => 1.00f,
            _ => 1.12f
        };

        private float GetInaccuracy() => difficulty switch
        {
            AIDifficulty.Easy => 1.4f,
            AIDifficulty.Medium => 0.8f,
            AIDifficulty.Hard => 0.35f,
            _ => 0.12f
        };
    }
}
