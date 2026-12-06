using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ChronoShift.Vikings
{
    // Lab 9 Dialogue Manager: a panel with text that is typed letter by letter (coroutine),
    // and a Next button. Short messages (hints) can also close by themselves.
    public class VikingDialogueManager : MonoBehaviour
    {
        public GameObject dialogueBox;
        public Text dialogueText;
        public float typingSpeed = 0.02f;
        public string[] dialogueSentences;

        int index;
        float autoCloseTime;
        Coroutine typing;

        void Awake()
        {
            dialogueBox.SetActive(false);
        }

        public void Set(string[] sentences)
        {
            dialogueSentences = sentences;
            index = 0;
            autoCloseTime = 0f;
            StartTyping();
        }

        // A one-line message that disappears after some seconds.
        public void ShowMessage(string sentence, float seconds)
        {
            dialogueSentences = new string[] { sentence };
            index = 0;
            autoCloseTime = seconds;
            StartTyping();
        }

        void StartTyping()
        {
            dialogueBox.SetActive(true);
            if (typing != null) StopCoroutine(typing);
            typing = StartCoroutine(TypeDialogue());
        }

        IEnumerator TypeDialogue()
        {
            dialogueText.text = "";
            foreach (char letter in dialogueSentences[index].ToCharArray())
            {
                dialogueText.text += letter;
                yield return new WaitForSeconds(typingSpeed);
            }
            if (autoCloseTime > 0f)
            {
                yield return new WaitForSeconds(autoCloseTime);
                dialogueBox.SetActive(false);
            }
        }

        // Next button (Lab 9)
        public void NextSentence()
        {
            if (index < dialogueSentences.Length - 1)
            {
                index++;
                StartTyping();
            }
            else
            {
                if (typing != null) StopCoroutine(typing);
                dialogueBox.SetActive(false);
            }
        }
    }
}
