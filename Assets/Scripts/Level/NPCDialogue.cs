using UnityEngine;

// A friendly NPC: floats, faces the player, and starts a conversation the first time
// the player comes close. After that, press E near it to hear it again.
// Level 1: the Time Keeper (a ghost of the boy from the present) explains the whole game.
public class NPCDialogue : MonoBehaviour
{
    public string npcName = "Time Keeper";
    public Sprite npcPortrait;
    public Sprite playerPortrait;
    public float talkRadius = 2.5f;
    public KeyCode talkKey = KeyCode.E;

    [Tooltip("Lines that start with 'BOY:' are said by the player, the others by the NPC.")]
    [TextArea(2, 5)] public string[] lines;

    [Header("Look")]
    public Animator anim;
    public Transform visual;
    public SpriteRenderer glow;
    public float floatHeight = 0.15f;

    public bool HasTalked { get; private set; }

    private Transform player;
    private Vector3 visualStart;
    private bool facingRight = true;
    private bool hintShown;
    private bool faceSet;

    void Start()
    {
        PlayerController pc = FindObjectOfType<PlayerController>();
        if (pc != null) player = pc.transform;
        if (visual != null) visualStart = visual.localPosition;
    }

    void Update()
    {
        // floating + glowing (real time, so it keeps moving while the dialogue pauses the game)
        float t = Time.unscaledTime;
        if (visual != null) visual.localPosition = visualStart + Vector3.up * Mathf.Sin(t * 2f) * floatHeight;
        if (glow != null)
        {
            float s = 2.6f + Mathf.Sin(t * 3f) * 0.2f;
            glow.transform.localScale = new Vector3(s, s * 1.3f, 1f);
        }
        if (player == null || DialogueUI.IsOpen) return;

        // face the player
        bool right = player.position.x > transform.position.x;
        if (right != facingRight || !faceSet)
        {
            facingRight = right;
            faceSet = true;
            if (anim != null) anim.Play(right ? "Idle_Right" : "Idle_Left");
        }

        bool near = Mathf.Abs(player.position.x - transform.position.x) < talkRadius && Mathf.Abs(player.position.y - transform.position.y) < 3f;
        if (!near) return;

        if (!HasTalked)
        {
            Talk();
        }
        else
        {
            if (!hintShown && UIManager.Instance != null)
            {
                hintShown = true;
                UIManager.Instance.ShowHint("Press E to talk to the " + npcName + " again", 3f);
            }
            if (Input.GetKeyDown(talkKey) && !DialogueUI.BlocksInput) Talk();
        }
    }

    public void Talk()
    {
        if (DialogueUI.Instance == null || lines == null || lines.Length == 0) return;
        DialogueUI.Line[] conversation = new DialogueUI.Line[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            string l = lines[i];
            if (l.StartsWith("BOY:"))
                conversation[i] = new DialogueUI.Line("YOU", playerPortrait, l.Substring(4).Trim());
            else
                conversation[i] = new DialogueUI.Line(npcName.ToUpper(), npcPortrait, l);
        }
        DialogueUI.Instance.Show(conversation, () => { HasTalked = true; hintShown = false; });
    }
}
