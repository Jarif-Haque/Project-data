using UnityEngine;
using UnityEngine.Events;

namespace HoarderHero.Core
{
    /// <summary>
    /// Defines ONE room (Kitchen, Living, Bedroom, Bathroom) using a trigger BoxCollider.
    /// Tracks how many "mess" items remain and fires onRoomCleaned when the room is clear.
    /// Built for Task 2.6 and reused by 3.3 (polished floor), 3.8 (repair box), 3.10 (design phase).
    ///
    /// Usage:
    ///   - Add a BoxCollider (this script auto-adds one as a trigger if missing).
    ///   - Size/position the box to cover the room's floor + air volume.
    ///   - ItemScatterer calls SetInitialMess(count) after spawning.
    ///   - Your disposal/clean systems call NotifyItemRemoved() when an item is cleared.
    /// </summary>
    public class RoomVolume : MonoBehaviour
    {
        [Header("Room Identity")]
        public string roomName = "Room";

        [Header("Events")]
        [Tooltip("Fired once when remaining mess reaches zero")]
        public UnityEvent onRoomCleaned;

        [Header("Debug")]
        public bool logToTablet = true;

        private int remainingMess = 0;
        private bool wasClean = false;

        private void Awake()
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
        }

        /// <summary>Add N mess items to this room's count. Called by ItemScatterer AND StainPlacer.</summary>
        public void AddMess(int count)
        {
            remainingMess += count;
            wasClean = remainingMess <= 0;
        }

        /// <summary>Call this from trash/clean/repair systems when one mess item is removed.</summary>
        public void NotifyItemRemoved()
        {
            remainingMess = Mathf.Max(0, remainingMess - 1);

            if (remainingMess <= 0 && !wasClean)
            {
                wasClean = true;
                if (onRoomCleaned != null) onRoomCleaned.Invoke();
                if (logToTablet && VRMenuTablet.Instance != null)
                    VRMenuTablet.Instance.SetActiveTaskInstruction($"{roomName} cleaned!");
                // Persist room-clean progress (2.7)
                if (ProgressionManager.Instance != null)
                    ProgressionManager.Instance.MarkRoomCleaned(roomName);
            }
        }

        public bool IsClean => remainingMess <= 0;
        public int RemainingMess => remainingMess;

        /// <summary>
        /// Finds the room whose trigger collider contains the given world position.
        /// Used by stains (which are NOT parented to the room) and other systems to notify
        /// the correct room that an item was removed.
        /// </summary>
        public static RoomVolume FindContaining(Vector3 worldPos)
        {
            foreach (var rv in FindObjectsByType<RoomVolume>(FindObjectsSortMode.None))
            {
                var col = rv.GetComponent<Collider>();
                if (col != null && col.bounds.Contains(worldPos))
                    return rv;
            }
            return null;
        }
    }
}
