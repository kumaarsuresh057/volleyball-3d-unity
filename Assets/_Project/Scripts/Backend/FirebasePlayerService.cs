using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

#if FIREBASE_ENABLED
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
#endif

namespace Volleyball3D.Backend
{
    [Serializable]
    public class PlayerProfileData
    {
        public string PlayerId;
        public string DisplayName = "Rookie";
        public int RatingMMR = 1000;
        public int Wins;
        public int Losses;
        public string EquippedJersey = "default_blue";
    }

    /// <summary>
    /// Firebase Auth + Cloud Firestore service for player profiles, MMR trophies, and leaderboards.
    /// Compiles cleanly before Firebase Unity SDK is imported.
    /// Once FirebaseAuth & FirebaseFirestore Unity packages are installed, add FIREBASE_ENABLED
    /// to Project Settings > Player > Android > Scripting Define Symbols.
    /// </summary>
    public class FirebasePlayerService : MonoBehaviour
    {
        public PlayerProfileData LocalProfile { get; private set; } = new PlayerProfileData();
        public bool IsReady { get; private set; }

        #if FIREBASE_ENABLED
        private FirebaseAuth auth;
        private FirebaseFirestore db;
        #endif

        public async Task<bool> InitializeAndSignInAsync()
        {
            #if FIREBASE_ENABLED
            try
            {
                var deps = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (deps != DependencyStatus.Available)
                {
                    Debug.LogError($"[Firebase] Dependencies unavailable: {deps}");
                    return false;
                }

                auth = FirebaseAuth.DefaultInstance;
                db = FirebaseFirestore.DefaultInstance;

                if (auth.CurrentUser == null)
                    await auth.SignInAnonymouslyAsync();

                IsReady = true;
                await LoadOrCreateProfileAsync(auth.CurrentUser.UserId);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Firebase] Init failed: {ex.Message}");
                return false;
            }
            #else
            await Task.CompletedTask;
            LocalProfile.PlayerId = "local_offline";
            IsReady = false;
            Debug.Log("[FirebasePlayerService] Using local profile stub. Add FIREBASE_ENABLED after importing Firebase SDK.");
            return false;
            #endif
        }

        public async Task RecordMatchResultAsync(bool won, int mmrDelta)
        {
            if (won) LocalProfile.Wins++;
            else LocalProfile.Losses++;
            LocalProfile.RatingMMR = Mathf.Max(0, LocalProfile.RatingMMR + mmrDelta);

            #if FIREBASE_ENABLED
            if (!IsReady || string.IsNullOrEmpty(LocalProfile.PlayerId)) return;
            var docRef = db.Collection("players").Document(LocalProfile.PlayerId);
            await docRef.SetAsync(new Dictionary<string, object>
            {
                { "displayName", LocalProfile.DisplayName },
                { "ratingMMR", LocalProfile.RatingMMR },
                { "wins", LocalProfile.Wins },
                { "losses", LocalProfile.Losses },
                { "equippedJersey", LocalProfile.EquippedJersey },
                { "updatedAt", FieldValue.ServerTimestamp }
            }, SetOptions.MergeAll);
            #else
            await Task.CompletedTask;
            #endif
        }

        public async Task<List<PlayerProfileData>> FetchTopLeaderboardAsync(int limit = 20)
        {
            var results = new List<PlayerProfileData>();
            #if FIREBASE_ENABLED
            if (!IsReady) return results;
            var snapshot = await db.Collection("players")
                .OrderByDescending("ratingMMR")
                .Limit(limit)
                .GetSnapshotAsync();

            foreach (var doc in snapshot.Documents)
            {
                results.Add(new PlayerProfileData
                {
                    PlayerId = doc.Id,
                    DisplayName = doc.TryGetValue("displayName", out string n) ? n : "Player",
                    RatingMMR = doc.TryGetValue("ratingMMR", out int r) ? r : 1000,
                    Wins = doc.TryGetValue("wins", out int w) ? w : 0,
                    Losses = doc.TryGetValue("losses", out int l) ? l : 0
                });
            }
            #else
            await Task.CompletedTask;
            results.Add(LocalProfile);
            #endif
            return results;
        }

        #if FIREBASE_ENABLED
        private async Task LoadOrCreateProfileAsync(string uid)
        {
            var docRef = db.Collection("players").Document(uid);
            var snap = await docRef.GetSnapshotAsync();
            if (snap.Exists)
            {
                LocalProfile = new PlayerProfileData
                {
                    PlayerId = uid,
                    DisplayName = snap.TryGetValue("displayName", out string n) ? n : "Rookie",
                    RatingMMR = snap.TryGetValue("ratingMMR", out int r) ? r : 1000,
                    Wins = snap.TryGetValue("wins", out int w) ? w : 0,
                    Losses = snap.TryGetValue("losses", out int l) ? l : 0,
                    EquippedJersey = snap.TryGetValue("equippedJersey", out string j) ? j : "default_blue"
                };
            }
            else
            {
                LocalProfile = new PlayerProfileData { PlayerId = uid };
                await RecordMatchResultAsync(false, 0);
            }
        }
        #endif
    }
}
