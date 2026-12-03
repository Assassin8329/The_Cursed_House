using TMPro;
using UnityEngine;

namespace FpsHorrorKit
{
    public class Interactable : MonoBehaviour, IInteractable
    {
        public enum Kind { Key, Clue, Door }

        public Kind kind;

        [TextArea]
        public string clueText;

        public TMP_Text hintText;
        public HintManager hints;

        public void Interact()
        {
            switch (kind)
            {
                case Kind.Key:
                    if (hints != null && !hints.AllHintsFound)
                    {
                        Show("Something is still hidden. Keep looking.");
                        return;
                    }

                    Key.Take();
                    Show("Got the key.");
                    gameObject.SetActive(false);
                    break;

                case Kind.Clue:
                    Show(clueText);
                    break;

                case Kind.Door:
                    Show(Key.HasKey ? "Get to the exit!" : "Locked. Find the key.");
                    break;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            Debug.Log($"{name} touched by {other.name}, tag={other.tag}", this);

            if (kind != Kind.Key || !other.CompareTag("Player")) return;
            Interact();
        }

        void Show(string message)
        {
            if (hints != null)
            {
                hints.Show(message);
            }
            else if (hintText != null)
            {
                hintText.text = message;
            }
        }

        public void HoldInteract() { }

        public void Highlight() { }

        public void UnHighlight() { }
    }
}