using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Volleyball3D.Backend;

#if FIREBASE_ENABLED
using Firebase.Firestore;
using Firebase.Functions;
#endif

namespace Volleyball3D.Networking
{
    /// <summary>
    /// Client bridge for Firebase real-time MMR matchmaking queue & server-authoritative Elo updates.
    /// Pairs with backend/firebase/functions/src/index.ts and backend/firebase/firestore.rules.
    /// Guarded by FIREBASE_ENABLED so fresh Unity imports compile with zero errors.
    /// </summary>
    public class FirebaseMatchmakingClient : MonoBehaviour
    {
        [SerializeField] private FirebasePlayerService playerService;

        public string ActiveMatchId { get; private set; } = string.Empty;
        public bool IsWaitingInQueue { get; private set; }

        public event Action<string, bool, string> OnMatchFound; // matchId, isHost, opponentUid
        public event Action<string> OnJoinCodeReceived;
        public event Action<string> OnMatchmakingStatus;

        #if FIREBASE_ENABLED
        private ListenerRegistration queueListener;
        private ListenerRegistration matchListener;
        #endif

        public async Task EnqueueAsync(string mode = "1v1_ai")
        {
            #if FIREBASE_ENABLED
            if (playerService == null || !playerService.IsReady)
            {
                OnMatchmakingStatus?.Invoke("Sign in to Firebase first.");
                return;
            }

            var profile = playerService.LocalProfile;
            var db = FirebaseFirestore.DefaultInstance;
            var queueRef = db.Collection("matchmaking_queue").Document(profile.PlayerId);

            await queueRef.SetAsync(new Dictionary<string, object>
            {
                { "uid", profile.PlayerId },
                { "displayName", profile.DisplayName },
                { "ratingMMR", profile.RatingMMR },
                { "mode", mode },
                { "status", "waiting" },
                { "createdAt", FieldValue.ServerTimestamp }
            });

            IsWaitingInQueue = true;
            OnMatchmakingStatus?.Invoke("Searching for opponent...");

            queueListener?.Stop();
            queueListener = queueRef.Listen(snapshot =>
            {
                if (!snapshot.Exists) return;
                if (snapshot.TryGetValue("status", out string status) && status == "matched")
                {
                    IsWaitingInQueue = false;
                    ActiveMatchId = snapshot.TryGetValue("matchId", out string mid) ? mid : string.Empty;
                    bool isHost = snapshot.TryGetValue("isHost", out bool h) && h;
                    string oppUid = snapshot.TryGetValue("opponentUid", out string o) ? o : string.Empty;
                    queueListener?.Stop();
                    OnMatchFound?.Invoke(ActiveMatchId, isHost, oppUid);
                    if (!isHost && !string.IsNullOrEmpty(ActiveMatchId))
                        ListenForHostJoinCode(ActiveMatchId);
                }
            });
            #else
            await Task.CompletedTask;
            OnMatchmakingStatus?.Invoke("Enable FIREBASE_ENABLED after importing Firebase SDK.");
            #endif
        }

        public async Task CancelQueueAsync()
        {
            #if FIREBASE_ENABLED
            queueListener?.Stop();
            matchListener?.Stop();
            IsWaitingInQueue = false;
            if (playerService != null && playerService.IsReady)
            {
                await FirebaseFirestore.DefaultInstance
                    .Collection("matchmaking_queue")
                    .Document(playerService.LocalProfile.PlayerId)
                    .DeleteAsync();
            }
            OnMatchmakingStatus?.Invoke("Queue canceled.");
            #else
            await Task.CompletedTask;
            #endif
        }

        public async Task PublishJoinCodeAsync(string matchId, string joinCode)
        {
            #if FIREBASE_ENABLED
            var fn = FirebaseFunctions.DefaultInstance.GetHttpsCallable("publishRelayJoinCode");
            await fn.CallAsync(new Dictionary<string, object>
            {
                { "matchId", matchId },
                { "joinCode", joinCode }
            });
            #else
            await Task.CompletedTask;
            #endif
        }

        public async Task ReportResultAsync(string matchId, string winnerUid, int homeScore, int awayScore)
        {
            #if FIREBASE_ENABLED
            var fn = FirebaseFunctions.DefaultInstance.GetHttpsCallable("reportMatchResult");
            await fn.CallAsync(new Dictionary<string, object>
            {
                { "matchId", matchId },
                { "winnerUid", winnerUid },
                { "homeScore", homeScore },
                { "awayScore", awayScore }
            });
            #else
            await Task.CompletedTask;
            #endif
        }

        #if FIREBASE_ENABLED
        private void ListenForHostJoinCode(string matchId)
        {
            matchListener?.Stop();
            var matchRef = FirebaseFirestore.DefaultInstance.Collection("matches").Document(matchId);
            matchListener = matchRef.Listen(snapshot =>
            {
                if (!snapshot.Exists) return;
                if (snapshot.TryGetValue("joinCode", out string code) && !string.IsNullOrEmpty(code))
                {
                    matchListener?.Stop();
                    OnJoinCodeReceived?.Invoke(code);
                }
            });
        }

        private void OnDestroy()
        {
            queueListener?.Stop();
            matchListener?.Stop();
        }
        #endif
    }
}
