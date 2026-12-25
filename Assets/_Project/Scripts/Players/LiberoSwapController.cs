using UnityEngine;
using Volleyball3D.Core;

namespace Volleyball3D.Players
{
    /// <summary>
    /// Automates indoor 6v6 Libero substitutions:
    /// - Swaps the designated Libero in whenever a Middle Blocker (MB1/MB2) is in the back row
    ///   (Zones 5, 6, or Zone 1 while NOT serving).
    /// - Automatically restores the Middle Blocker when rotating back to the front row (Zone 4).
    /// - Applies a contrasting jersey color so the Libero is instantly readable from the broadcast camera.
    /// </summary>
    public class LiberoSwapController : MonoBehaviour
    {
        [SerializeField] private TeamRoster roster;
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private Color normalJerseyColor = new Color(0.14f, 0.45f, 0.95f);
        [SerializeField] private Color liberoJerseyColor = new Color(0.98f, 0.78f, 0.14f);

        private int activeLiberoSlotPlayerId = -1;
        private PlayerRole originalRole = PlayerRole.MiddleBlocker1;

        public int ActiveLiberoPlayerId => activeLiberoSlotPlayerId;

        private void OnEnable()
        {
            if (matchManager != null)
            {
                matchManager.OnTeamRotated += HandleTeamRotated;
                matchManager.OnPhaseChanged += HandlePhaseChanged;
            }
        }

        private void OnDisable()
        {
            if (matchManager != null)
            {
                matchManager.OnTeamRotated -= HandleTeamRotated;
                matchManager.OnPhaseChanged -= HandlePhaseChanged;
            }
        }

        private void HandleTeamRotated(TeamSide side)
        {
            if (roster != null && side == roster.Side)
                EvaluateLiberoSwap();
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            if (phase == MatchPhase.PreServe)
                EvaluateLiberoSwap();
        }

        public void ConfigureColors(Color normal, Color libero)
        {
            normalJerseyColor = normal;
            liberoJerseyColor = libero;
        }

        public void EvaluateLiberoSwap()
        {
            if (roster == null || matchManager == null) return;

            bool isServingTeam = matchManager.ServingTeam == roster.Side;

            // 1. Restore any existing Libero who moved to the front row or onto the serve line (Zone 1 serving)
            PlayerController currentLibero = FindPlayerById(activeLiberoSlotPlayerId);
            if (currentLibero != null)
            {
                bool mustExit = currentLibero.IsFrontRow
                             || (isServingTeam && currentLibero.CurrentZone == CourtZone.Zone1_BackRight);
                if (mustExit)
                {
                    currentLibero.Configure(currentLibero.PlayerId, currentLibero.Team, originalRole, currentLibero.CurrentZone);
                    SetJerseyColor(currentLibero, normalJerseyColor);
                    activeLiberoSlotPlayerId = -1;
                }
            }

            // 2. If no Libero is currently on court, swap into the first eligible back-row Middle Blocker
            if (activeLiberoSlotPlayerId != -1) return;

            foreach (var p in roster.Players)
            {
                if (p == null) continue;
                bool isMiddle = p.Role == PlayerRole.MiddleBlocker1 || p.Role == PlayerRole.MiddleBlocker2;
                bool isEligibleBackRow = !p.IsFrontRow && !(isServingTeam && p.CurrentZone == CourtZone.Zone1_BackRight);

                if (isMiddle && isEligibleBackRow)
                {
                    originalRole = p.Role;
                    activeLiberoSlotPlayerId = p.PlayerId;
                    p.Configure(p.PlayerId, p.Team, PlayerRole.Libero, p.CurrentZone);
                    SetJerseyColor(p, liberoJerseyColor);
                    break;
                }
            }
        }

        private PlayerController FindPlayerById(int id)
        {
            if (id < 0 || roster == null) return null;
            foreach (var p in roster.Players)
                if (p != null && p.PlayerId == id) return p;
            return null;
        }

        private static void SetJerseyColor(PlayerController player, Color color)
        {
            Transform body = player.transform.Find("Body");
            if (body == null) return;
            var renderer = body.GetComponent<Renderer>();
            if (renderer != null && renderer.material != null)
                renderer.material.color = color;
        }
    }
}
