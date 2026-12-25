using System.Collections.Generic;
using UnityEngine;
using Volleyball3D.Core;

namespace Volleyball3D.Players
{
    /// <summary>
    /// Manages the 6 active players on a side, zone rotation (1–6), base formations, and quick role lookups.
    /// </summary>
    public class TeamRoster : MonoBehaviour
    {
        [SerializeField] private TeamSide teamSide;
        [SerializeField] private List<PlayerController> players = new List<PlayerController>(VolleyballConstants.PlayersPerTeam);

        private static readonly PlayerRole[] DefaultLineup =
        {
            PlayerRole.Setter,         // Starts Zone 1
            PlayerRole.OutsideHitter1, // Starts Zone 2
            PlayerRole.MiddleBlocker1, // Starts Zone 3
            PlayerRole.Opposite,       // Starts Zone 4
            PlayerRole.OutsideHitter2, // Starts Zone 5
            PlayerRole.MiddleBlocker2  // Starts Zone 6
        };

        public TeamSide Side => teamSide;
        public IReadOnlyList<PlayerController> Players => players;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            int idBase = teamSide == TeamSide.Home ? 0 : 100;
            for (int i = 0; i < players.Count && i < VolleyballConstants.PlayersPerTeam; i++)
            {
                if (players[i] == null) continue;
                CourtZone zone = (CourtZone)(i + 1);
                players[i].Configure(idBase + i, teamSide, DefaultLineup[i], zone);
            }
        }

        public void ResetRotation()
        {
            for (int i = 0; i < players.Count && i < VolleyballConstants.PlayersPerTeam; i++)
            {
                if (players[i] != null)
                    players[i].SetZone((CourtZone)(i + 1));
            }
        }

        /// <summary>
        /// Standard clockwise indoor volleyball rotation on side-out: 1 -> 6 -> 5 -> 4 -> 3 -> 2 -> 1.
        /// </summary>
        public void RotateClockwise()
        {
            foreach (var p in players)
            {
                if (p == null) continue;
                int z = (int)p.CurrentZone;
                int nextZ = z == 1 ? 6 : z - 1;
                p.SetZone((CourtZone)nextZ);
            }
        }

        public void PlacePlayersInFormation(bool isServingTeam)
        {
            foreach (var p in players)
            {
                if (p == null) continue;
                Vector3 pos = GetZoneBasePosition(p.CurrentZone, isServingTeam && p.CurrentZone == CourtZone.Zone1_BackRight);
                p.SnapTo(pos);
            }
        }

        public PlayerController GetServer()
        {
            foreach (var p in players)
                if (p != null && p.CurrentZone == CourtZone.Zone1_BackRight) return p;
            return players.Count > 0 ? players[0] : null;
        }

        public PlayerController GetSetter()
        {
            foreach (var p in players)
                if (p != null && p.Role == PlayerRole.Setter) return p;
            return players.Count > 0 ? players[0] : null;
        }

        public PlayerController GetClosestTo(Vector3 worldPos, int excludePlayerId = -1)
        {
            PlayerController best = null;
            float bestDistSq = float.MaxValue;
            foreach (var p in players)
            {
                if (p == null || p.PlayerId == excludePlayerId) continue;
                float dSq = (p.transform.position - worldPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = p;
                }
            }
            return best;
        }

        public Vector3 GetZoneBasePosition(CourtZone zone, bool behindBaselineToServe = false)
        {
            // Coordinates defined relative to Home side (Z < 0); flipped for Away side (Z > 0).
            float x;
            float z;
            switch (zone)
            {
                case CourtZone.Zone1_BackRight:
                    x = 2.7f; z = behindBaselineToServe ? -9.55f : -6.4f;
                    break;
                case CourtZone.Zone2_FrontRight:
                    x = 2.7f; z = -2.2f;
                    break;
                case CourtZone.Zone3_FrontCenter:
                    x = 0.0f; z = -1.6f;
                    break;
                case CourtZone.Zone4_FrontLeft:
                    x = -2.7f; z = -2.2f;
                    break;
                case CourtZone.Zone5_BackLeft:
                    x = -2.7f; z = -6.4f;
                    break;
                default: // Zone6_BackCenter
                    x = 0.0f; z = -7.0f;
                    break;
            }

            if (teamSide == TeamSide.Away)
            {
                x = -x;
                z = -z;
            }

            return new Vector3(x, 0f, z);
        }
    }
}
