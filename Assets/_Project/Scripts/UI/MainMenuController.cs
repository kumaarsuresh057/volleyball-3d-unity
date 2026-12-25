using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Volleyball3D.AI;
using Volleyball3D.Backend;
using Volleyball3D.Core;
using Volleyball3D.Networking;

namespace Volleyball3D.UI
{
    /// <summary>
    /// Handles Main Menu, Mode Selection (Offline AI vs Online 1v1/Room),
    /// AI Difficulty, Relay Join-Code Lobby UI, and Firebase Leaderboard display.
    /// Zero extra dependencies (uses Unity UI Text/Button/InputField).
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Core Services")]
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private NetcodeMatchAdapter netcodeAdapter;
        [SerializeField] private RelayLobbyManager relayLobby;
        [SerializeField] private FirebasePlayerService firebaseService;
        [SerializeField] private TeamAIController awayAI;

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject lobbyPanel;
        [SerializeField] private GameObject leaderboardPanel;
        [SerializeField] private GameObject matchHudPanel;

        [Header("Lobby UI")]
        [SerializeField] private InputField joinCodeInput;
        [SerializeField] private Text lobbyStatusText;
        [SerializeField] private Text generatedCodeText;

        [Header("Leaderboard UI")]
        [SerializeField] private Text leaderboardText;

        [Header("Settings")]
        [SerializeField] private AIDifficulty selectedDifficulty = AIDifficulty.Medium;

        private void OnEnable()
        {
            if (relayLobby != null)
            {
                relayLobby.OnStatusChanged += HandleLobbyStatus;
                relayLobby.OnJoinCodeReady += HandleJoinCodeReady;
            }
        }

        private void OnDisable()
        {
            if (relayLobby != null)
            {
                relayLobby.OnStatusChanged -= HandleLobbyStatus;
                relayLobby.OnJoinCodeReady -= HandleJoinCodeReady;
            }
        }

        private void Start()
        {
            ShowPanel(mainMenuPanel);
        }

        public void SetDifficulty(int difficultyIndex)
        {
            selectedDifficulty = (AIDifficulty)Mathf.Clamp(difficultyIndex, 0, 3);
            if (awayAI != null)
                awayAI.SetDifficulty(selectedDifficulty);
        }

        public void OnPlayOfflineClicked()
        {
            if (awayAI != null)
            {
                awayAI.gameObject.SetActive(true);
                awayAI.SetDifficulty(selectedDifficulty);
            }

            matchManager?.Initialize(new OfflineMatchService(), GameMode.OfflineVsAI);
            ShowPanel(matchHudPanel);
        }

        public void OnOpenLobbyClicked()
        {
            ShowPanel(lobbyPanel);
            if (lobbyStatusText != null)
                lobbyStatusText.text = "Ready to host or join a room.";
            if (generatedCodeText != null)
                generatedCodeText.text = string.Empty;
        }

        public async void OnHostRoomClicked()
        {
            if (relayLobby == null)
            {
                HandleLobbyStatus("RelayLobbyManager missing on scene.");
                return;
            }

            if (awayAI != null)
                awayAI.gameObject.SetActive(false);

            string code = await relayLobby.HostRoomAsync(2);
            if (!string.IsNullOrEmpty(code))
            {
                matchManager?.Initialize(netcodeAdapter, GameMode.Online1v1WithAI);
                ShowPanel(matchHudPanel);
            }
        }

        public async void OnJoinRoomClicked()
        {
            if (relayLobby == null || joinCodeInput == null)
            {
                HandleLobbyStatus("Enter a valid room code.");
                return;
            }

            string code = joinCodeInput.text.Trim();
            if (string.IsNullOrEmpty(code))
            {
                HandleLobbyStatus("Room code cannot be empty.");
                return;
            }

            if (awayAI != null)
                awayAI.gameObject.SetActive(false);

            bool ok = await relayLobby.JoinRoomByCodeAsync(code);
            if (ok)
            {
                matchManager?.Initialize(netcodeAdapter, GameMode.Online1v1WithAI);
                ShowPanel(matchHudPanel);
            }
        }

        public async void OnOpenLeaderboardClicked()
        {
            ShowPanel(leaderboardPanel);
            if (leaderboardText == null) return;

            leaderboardText.text = "Loading leaderboard...";
            if (firebaseService == null)
            {
                leaderboardText.text = "FirebasePlayerService not attached.";
                return;
            }

            if (!firebaseService.IsReady)
                await firebaseService.InitializeAndSignInAsync();

            List<PlayerProfileData> entries = await firebaseService.FetchTopLeaderboardAsync(10);
            var lines = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                var p = entries[i];
                lines.Add($"{i + 1}. {p.DisplayName}  —  {p.RatingMMR} MMR  ({p.Wins}W-{p.Losses}L)");
            }
            leaderboardText.text = lines.Count > 0 ? string.Join("\n", lines) : "No ranked players yet.";
        }

        public void OnBackToMenuClicked()
        {
            ShowPanel(mainMenuPanel);
        }

        private void HandleLobbyStatus(string msg)
        {
            if (lobbyStatusText != null)
                lobbyStatusText.text = msg;
        }

        private void HandleJoinCodeReady(string code)
        {
            if (generatedCodeText != null)
                generatedCodeText.text = $"ROOM CODE: {code}";
        }

        private void ShowPanel(GameObject target)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(target == mainMenuPanel);
            if (lobbyPanel != null) lobbyPanel.SetActive(target == lobbyPanel);
            if (leaderboardPanel != null) leaderboardPanel.SetActive(target == leaderboardPanel);
            if (matchHudPanel != null) matchHudPanel.SetActive(target == matchHudPanel);
        }
    }
}
