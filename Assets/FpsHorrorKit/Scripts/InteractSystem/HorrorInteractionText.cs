namespace FpsHorrorKit
{
    using UnityEngine;

    public enum HorrorDialogueCategory { Custom, Door, Key, Other }

    /// <summary>Put this on an interactable object and enter one or more lines in the Inspector.</summary>
    public class HorrorInteractionText : MonoBehaviour
    {
        [SerializeField] private HorrorDialogueCategory category = HorrorDialogueCategory.Other;
        public HorrorDialogueCategory Category => category;

        [TextArea(2, 4)]
        [SerializeField] private string[] lines = { "Do you really think this is the key...?" };

        private int lastLine = -1;

        public void ShowLine()
        {
            string[] dialogue = GetDialogue();
            if (dialogue == null || dialogue.Length == 0) return;

            int index = dialogue.Length == 1 ? 0 : Random.Range(0, dialogue.Length);
            if (dialogue.Length > 1 && index == lastLine) index = (index + 1) % dialogue.Length;
            lastLine = index;

            HorrorTextHUD hud = FindFirstObjectByType<HorrorTextHUD>();
            if (hud == null) return;

            string message = dialogue[index];
            bool isDoor = category == HorrorDialogueCategory.Door ||
                          GetComponentInParent<DoorSystem>() != null ||
                          GetComponentInParent<DrawerSystem>() != null ||
                          GetComponentInParent<HidingSystem>() != null ||
                          GetComponentInParent<DragToOpenSystem>() != null;
            bool canReturnToStart = GetComponentInParent<InspectSystem>() != null;

            if (!isDoor && canReturnToStart)
            {
                message += "\n\nPress [Q] to put it back where you found it.";
                hud.Show(message, 5f);
            }
            else
            {
                hud.Show(message);
            }
        }

        private string[] GetDialogue()
        {
            switch (category)
            {
                case HorrorDialogueCategory.Door: return HorrorDialogueLibrary.Doors;
                case HorrorDialogueCategory.Key: return HorrorDialogueLibrary.Keys;
                case HorrorDialogueCategory.Other: return HorrorDialogueLibrary.Other;
                default: return lines;
            }
        }
    }
}
