using UnityEngine;
using UnityEngine.UI;

// Inventory screen (team design "ChronoShift Egyptian Fragment Inventory"):
//  PLAYER panel (outfit + weapon), CHRONO DEVICE with 6 fragment slots, FRAGMENTS n / 6,
//  SELECTED ITEM details, "I: Inventory  ESC: Close" and a RETURN TO GAME button.
public class InventoryUI : MonoBehaviour
{
    public GameObject panel;
    public KeyCode toggleKey = KeyCode.I;
    public PauseMenu pauseMenu;

    [Header("Chrono Device slots")]
    public Image[] slotIcons = new Image[6];
    public Image[] slotFrames = new Image[6];
    public Text fragmentsText;
    public Sprite fragmentSprite;
    public Color filledFrameColor = new Color(0.95f, 0.7f, 0.15f);
    public Color emptyFrameColor = new Color(0.35f, 0.38f, 0.55f);
    public Color selectedFrameColor = new Color(1f, 0.95f, 0.6f);

    [Header("Selected item")]
    public Image selectedIcon;
    public Text selectedName;
    public Text selectedDescription;

    private int selected = 0;

    public bool IsOpen { get { return panel != null && panel.activeSelf; } }

    void Start()
    {
        panel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (IsOpen) Close();
            else if (CanOpen()) Open();
        }

        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) SelectSlot((selected + 1) % 6);
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) SelectSlot((selected + 5) % 6);
        }
    }

    bool CanOpen()
    {
        if (pauseMenu != null && pauseMenu.IsPaused) return false;
        if (UIManager.Instance != null && (UIManager.Instance.IsStoryOpen || UIManager.Instance.IsEndScreenOpen)) return false;
        return true;
    }

    public void Open()
    {
        // select the first collected fragment
        selected = 0;
        for (int i = 0; i < 6; i++)
        {
            if (GameProgress.HasFragment(i)) { selected = i; break; }
        }
        panel.SetActive(true);
        Time.timeScale = 0f;
        Refresh();
        AudioManager.Play("click");
    }

    public void Close()
    {
        panel.SetActive(false);
        if (pauseMenu == null || !pauseMenu.IsPaused) Time.timeScale = 1f;
        AudioManager.Play("click");
    }

    // called by the slot buttons (0..5)
    public void SelectSlot(int index)
    {
        selected = index;
        Refresh();
    }

    public void Refresh()
    {
        int count = GameProgress.FragmentCount();
        fragmentsText.text = "FRAGMENTS: " + count + " / " + GameProgress.TotalFragments;

        for (int i = 0; i < 6; i++)
        {
            bool has = GameProgress.HasFragment(i);
            slotIcons[i].sprite = fragmentSprite;
            slotIcons[i].color = has ? Color.white : new Color(0.22f, 0.24f, 0.4f, 1f);   // dark silhouette = empty socket
            slotFrames[i].color = i == selected ? selectedFrameColor : (has ? filledFrameColor : emptyFrameColor);
        }

        bool selectedHas = GameProgress.HasFragment(selected);
        string era = GameProgress.EraNames[selected];
        selectedIcon.sprite = fragmentSprite;
        selectedIcon.color = selectedHas ? Color.white : new Color(0.22f, 0.24f, 0.4f, 1f);
        selectedName.text = selectedHas ? era + " FRAGMENT" : era + " FRAGMENT  (MISSING)";
        selectedDescription.text = selectedHas
            ? "A piece of the Chrono Device.\nRecovered from the " + GameProgress.BossNames[selected] + "."
            : "Not found yet. It is guarded by the\n" + GameProgress.BossNames[selected] + " in the " + era.ToLower() + " timeline.";
    }
}
