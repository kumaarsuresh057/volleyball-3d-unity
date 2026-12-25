using UnityEngine;
using UnityEngine.UI;
using Volleyball3D.Ball;
using Volleyball3D.Core;

namespace Volleyball3D.UI
{
    /// <summary>
    /// Minimal zero-dependency HUD controller using Unity UI Text so it compiles cleanly
    /// before TextMeshPro or custom fonts are imported. Replace Text refs with TMP_Text later if desired.
    /// </summary>
    public class MatchHUDController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private MatchStateManager matchManager;

        [Header("Scoreboard UI")]
        [SerializeField] private Text homeScoreText;
        [SerializeField] private Text awayScoreText;
        [SerializeField] private Text setScoreText;
        [SerializeField] private Text serveIndicatorText;
        [SerializeField] private Text touchCounterText;
        [SerializeField] private Text calloutText;
        [SerializeField] private GameObject matchOverPanel;
        [SerializeField] private Text winnerText;

        private float calloutTimer;

        private void OnEnable()
        {
            if (matchManager == null) return;
            matchManager.OnScoreChanged += HandleScoreChanged;
            matchManager.OnPhaseChanged += HandlePhaseChanged;
            matchManager.OnPointScored += HandlePointScored;
            matchManager.OnTeamRotated += HandleTeamRotated;
            matchManager.OnValidContact += HandleValidContact;
            matchManager.OnMatchEnded += HandleMatchEnded;
        }

        private void OnDisable()
        {
            if (matchManager == null) return;
            matchManager.OnScoreChanged -= HandleScoreChanged;
            matchManager.OnPhaseChanged -= HandlePhaseChanged;
            matchManager.OnPointScored -= HandlePointScored;
            matchManager.OnTeamRotated -= HandleTeamRotated;
            matchManager.OnValidContact -= HandleValidContact;
            matchManager.OnMatchEnded -= HandleMatchEnded;
        }

        private void Start()
        {
            if (matchOverPanel != null)
                matchOverPanel.SetActive(false);
            RefreshScoreboard(0, 0, 0, 0);
            RefreshServeAndTouches();
        }

        private void Update()
        {
            if (calloutTimer > 0f)
            {
                calloutTimer -= Time.deltaTime;
                if (calloutTimer <= 0f && calloutText != null)
                    calloutText.text = string.Empty;
            }
        }

        public void OnRematchButtonPressed()
        {
            if (matchOverPanel != null)
                matchOverPanel.SetActive(false);
            matchManager?.StartNewMatch(TeamSide.Home);
        }

        private void HandleScoreChanged(int homePts, int awayPts, int homeSets, int awaySets)
        {
            RefreshScoreboard(homePts, awayPts, homeSets, awaySets);
            RefreshServeAndTouches();
        }

        private void HandlePhaseChanged(MatchPhase phase)
        {
            RefreshServeAndTouches();
            if (phase == MatchPhase.PreServe)
            {
                ShowCallout(matchManager.ServingTeam == TeamSide.Home ? "YOUR SERVE" : "OPPONENT SERVING", 1.2f);
            }
        }

        private void HandlePointScored(TeamSide winner, FaultReason reason)
        {
            string side = winner == TeamSide.Home ? "HOME" : "AWAY";
            string why = reason switch
            {
                FaultReason.FloorIn => "IN",
                FaultReason.OutOfBounds => "OUT",
                FaultReason.NetFault => "NET",
                FaultReason.FourTouches => "4 TOUCHES",
                FaultReason.DoubleContact => "DOUBLE",
                _ => "POINT"
            };
            ShowCallout($"{side} POINT ({why})", 1.7f);
        }

        private void HandleTeamRotated(TeamSide side)
        {
            if (side == TeamSide.Home)
                ShowCallout("ROTATE!", 1.0f);
        }

        private void HandleValidContact(BallContactEvent contact)
        {
            RefreshServeAndTouches();
            if (contact.TouchType == TouchType.Spike)
                ShowCallout("SPIKE!", 0.65f);
            else if (contact.TouchType == TouchType.Block)
                ShowCallout("BLOCK!", 0.75f);
        }

        private void HandleMatchEnded(TeamSide winner)
        {
            if (matchOverPanel != null)
                matchOverPanel.SetActive(true);
            if (winnerText != null)
                winnerText.text = winner == TeamSide.Home ? "VICTORY!" : "DEFEAT";
        }

        private void RefreshScoreboard(int homePts, int awayPts, int homeSets, int awaySets)
        {
            if (homeScoreText != null) homeScoreText.text = homePts.ToString("00");
            if (awayScoreText != null) awayScoreText.text = awayPts.ToString("00");
            if (setScoreText != null) setScoreText.text = $"SETS {homeSets} - {awaySets}";
        }

        private void RefreshServeAndTouches()
        {
            if (matchManager == null) return;
            if (serveIndicatorText != null)
                serveIndicatorText.text = matchManager.ServingTeam == TeamSide.Home ? "SERVE: HOME" : "SERVE: AWAY";
            if (touchCounterText != null)
                touchCounterText.text = $"TOUCH {matchManager.CurrentTouchCount}/{VolleyballConstants.MaxTouchesPerSide}";
        }

        private void ShowCallout(string message, float duration)
        {
            if (calloutText == null) return;
            calloutText.text = message;
            calloutTimer = duration;
        }
    }
}
