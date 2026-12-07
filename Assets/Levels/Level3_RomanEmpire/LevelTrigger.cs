namespace ChronoShiftLevels.Rome
{
    using UnityEngine;

    [RequireComponent(typeof(BoxCollider2D))]
    public class LevelTrigger : MonoBehaviour
    {
        public enum Action { Checkpoint, Fragment, Portal, Hazard, Dialogue, Relay }
        public Action action;
        public RomanTimeline level;
        [TextArea] public string dialogue;
        public string checkpointName;
        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.GetComponent<PlayerMovement>()) return;
            switch (action)
            {
                case Action.Relay: level.ActivateRelay(transform, checkpointName, dialogue); break;
                case Action.Checkpoint: level.ActivateCheckpoint(); break;
                case Action.Fragment: level.CollectGear(); break;
                case Action.Portal: level.EnterPortal(); break;
                case Action.Dialogue: level.ShowMessage(dialogue); break;
            }
        }
        void OnTriggerStay2D(Collider2D other)
        {
            if (action == Action.Hazard && other.TryGetComponent(out PlayerStats stats)) stats.TakeDamage(1);
        }
    }

}
