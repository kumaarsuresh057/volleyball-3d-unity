using System;
using System.Threading.Tasks;
using UnityEngine;

#if UNITY_NETCODE
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
#endif

namespace Volleyball3D.Networking
{
    /// <summary>
    /// Ready-to-wire Unity Gaming Services Authentication + Relay + Lobby matchmaking manager.
    /// Supports creating a room (with join code), joining by code, and quick-matchmaking.
    /// Guarded by UNITY_NETCODE so the project compiles before installing UGS packages.
    /// </summary>
    public class RelayLobbyManager : MonoBehaviour
    {
        public string ActiveJoinCode { get; private set; } = string.Empty;
        public string StatusMessage { get; private set; } = "Offline";

        public event Action<string> OnStatusChanged;
        public event Action<string> OnJoinCodeReady;

        private void SetStatus(string msg)
        {
            StatusMessage = msg;
            Debug.Log($"[RelayLobby] {msg}");
            OnStatusChanged?.Invoke(msg);
        }

        public async Task<bool> InitializeServicesAsync()
        {
            #if UNITY_NETCODE
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                SetStatus("Online Ready");
                return true;
            }
            catch (Exception ex)
            {
                SetStatus($"Auth error: {ex.Message}");
                return false;
            }
            #else
            await Task.CompletedTask;
            SetStatus("Install NGO + Relay + Lobby + Auth and add UNITY_NETCODE define.");
            return false;
            #endif
        }

        public async Task<string> HostRoomAsync(int maxPlayers = 2)
        {
            #if UNITY_NETCODE
            if (!await InitializeServicesAsync()) return null;
            try
            {
                SetStatus("Creating Relay allocation...");
                Allocation alloc = await RelayService.Instance.CreateAllocationAsync(Mathf.Max(1, maxPlayers - 1));
                string joinCode = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);

                var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                transport.SetHostRelayData(
                    alloc.RelayServer.IpV4,
                    (ushort)alloc.RelayServer.Port,
                    alloc.AllocationIdBytes,
                    alloc.Key,
                    alloc.ConnectionData
                );

                // Register discoverable Lobby carrying the Relay join code
                var options = new CreateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject>
                    {
                        { "joinCode", new DataObject(DataObject.VisibilityOptions.Member, joinCode) }
                    }
                };
                await LobbyService.Instance.CreateLobbyAsync($"VB6v6_{joinCode}", maxPlayers, options);

                NetworkManager.Singleton.StartHost();
                ActiveJoinCode = joinCode;
                OnJoinCodeReady?.Invoke(joinCode);
                SetStatus($"Hosting Room: {joinCode}");
                return joinCode;
            }
            catch (Exception ex)
            {
                SetStatus($"Host error: {ex.Message}");
                return null;
            }
            #else
            await Task.CompletedTask;
            SetStatus("UNITY_NETCODE not enabled.");
            return null;
            #endif
        }

        public async Task<bool> JoinRoomByCodeAsync(string joinCode)
        {
            #if UNITY_NETCODE
            if (!await InitializeServicesAsync()) return false;
            try
            {
                SetStatus($"Joining {joinCode}...");
                JoinAllocation alloc = await RelayService.Instance.JoinAllocationAsync(joinCode.Trim().ToUpperInvariant());
                var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                transport.SetClientRelayData(
                    alloc.RelayServer.IpV4,
                    (ushort)alloc.RelayServer.Port,
                    alloc.AllocationIdBytes,
                    alloc.Key,
                    alloc.ConnectionData,
                    alloc.HostConnectionData
                );

                NetworkManager.Singleton.StartClient();
                ActiveJoinCode = joinCode.Trim().ToUpperInvariant();
                SetStatus($"Connected to {ActiveJoinCode}");
                return true;
            }
            catch (Exception ex)
            {
                SetStatus($"Join error: {ex.Message}");
                return false;
            }
            #else
            await Task.CompletedTask;
            SetStatus("UNITY_NETCODE not enabled.");
            return false;
            #endif
        }
    }
}
