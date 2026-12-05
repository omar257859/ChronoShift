using System;
using UnityEngine;
using UnityEngine.UI;

// NPC conversation box: portrait + name + text that types itself.
// SPACE / ENTER / E / left click: finish the line, or go to the next one.
// The game is paused while a conversation is open.
public class DialogueUI : MonoBehaviour
{
    [Serializable]
    public struct Line
    {
        public string speaker;
        public Sprite portrait;
        [TextArea(2, 5)] public string text;
        public Line(string speaker, Sprite portrait, string text) { this.speaker = speaker; this.portrait = portrait; this.text = text; }
    }

    public static DialogueUI Instance;
    public static bool IsOpen { get { return Instance != null && Instance.panel != null && Instance.panel.activeSelf; } }
    // also blocks the frame right after closing, so the key that closed it does not make the player jump
    public static bool BlocksInput { get { return IsOpen || (Instance != null && Time.frameCount - Instance.closedFrame < 2); } }

    public GameObject panel;
    public Image portrait;
    public Text speakerText;
    public Text bodyText;
    public Text continueText;
    public float charactersPerSecond = 45f;

    private Line[] lines;
    private int index;
    private float shown;          // how many characters are visible
    private Action onFinished;
    private int closedFrame = -10;
    private int openedFrame;

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    public void Show(Line[] conversation, Action finished)
    {
        if (conversation == null || conversation.Length == 0) return;
        lines = conversation;
        onFinished = finished;
        index = 0;
        openedFrame = Time.frameCount;
        panel.SetActive(true);
        Time.timeScale = 0f;
        ShowLine();
    }

    void ShowLine()
    {
        Line l = lines[index];
        speakerText.text = l.speaker;
        portrait.sprite = l.portrait;
        portrait.enabled = l.portrait != null;
        bodyText.text = "";
        shown = 0f;
        AudioManager.Play("click");
    }

    void Update()
    {
        if (!IsOpen) return;
        string full = lines[index].text;

        // typewriter (real time, because the game is paused)
        if (shown < full.Length)
        {
            shown += charactersPerSecond * Time.unscaledDeltaTime;
            bodyText.text = full.Substring(0, Mathf.Min(full.Length, Mathf.FloorToInt(shown)));
        }
        bool done = shown >= full.Length;
        continueText.text = done ? (index < lines.Length - 1 ? "SPACE  >" : "SPACE  to close") : "";
        if (done) continueText.color = new Color(1f, 1f, 1f, 0.5f + 0.5f * Mathf.PingPong(Time.unscaledTime * 2f, 1f));

        bool pressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                       || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0);
        if (pressed && Time.frameCount != openedFrame) Advance();
    }

    // also used by the AutoTest
    public void Advance()
    {
        if (!IsOpen) return;
        string full = lines[index].text;
        if (shown < full.Length)
        {
            shown = full.Length;               // first press: show the whole line
            bodyText.text = full;
            return;
        }
        index++;
        if (index >= lines.Length) Close();
        else ShowLine();
    }

    public void Close()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        closedFrame = Time.frameCount;
        Action done = onFinished;
        onFinished = null;
        if (done != null) done();
    }
}
