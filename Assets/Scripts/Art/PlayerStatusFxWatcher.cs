using Deepbound.Player;
using UnityEngine;

namespace Deepbound.Art
{
    public class PlayerStatusFxWatcher : MonoBehaviour
    {
        private float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("PlayerStatusFxWatcher");
            DontDestroyOnLoad(go);
            go.AddComponent<PlayerStatusFxWatcher>();
        }

        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            foreach (var l in PlayerLife.All)
                if (l != null && !l.TryGetComponent<PlayerStatusFx>(out _)) l.gameObject.AddComponent<PlayerStatusFx>();
        }
    }
}
