using UnityEngine;
using Volleyball3D.AI;
using Volleyball3D.Networking;

namespace Volleyball3D.Core
{
    /// <summary>
    /// Scene entry point that initializes Offline vs AI or Online Multiplayer cleanly.
    /// Attach to a root GameObject and wire MatchStateManager + NetcodeMatchAdapter (optional).
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private MatchStateManager matchManager;
        [SerializeField] private NetcodeMatchAdapter netcodeAdapter;
        [SerializeField] private TeamAIController awayAI;
        [SerializeField] private GameMode startMode = GameMode.OfflineVsAI;
        [SerializeField] private AIDifficulty aiDifficulty = AIDifficulty.Medium;
        [SerializeField] private int targetFrameRate = 60;

        private void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Start()
        {
            if (awayAI != null)
                awayAI.SetDifficulty(aiDifficulty);

            INetworkMatchService service = (startMode == GameMode.OfflineVsAI || netcodeAdapter == null)
                ? new OfflineMatchService()
                : netcodeAdapter;

            matchManager?.Initialize(service, startMode);
        }
    }
}
