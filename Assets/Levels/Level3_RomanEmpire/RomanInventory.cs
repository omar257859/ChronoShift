namespace ChronoShiftLevels.Rome
{
    using UnityEngine;
    using UnityEngine.UI;
    using UnityEngine.EventSystems;

    [DefaultExecutionOrder(-150)]
    public class RomanInventory : MonoBehaviour
    {
        public RomanTimeline level;
        public GameObject panel;
        public Button openButton, closeButton, returnButton;
        public Button[] slots;
        public Image[] slotIcons, slotBorders;
        public Sprite[] items;
        public Sprite unknown;
        public Text count, itemName, description;
        public Image detailIcon;
        static RomanInventory instance;
        int selection, closedFrame = -1;
        float previousScale;
        bool open;
        public static bool BlocksGameplay => instance && (instance.open || Time.frameCount == instance.closedFrame);
        int Owned => level.Collected ? 3 : 2;
        static readonly string[] Names = { "Egypt Fragment", "Frontier Fragment", "Arena Gear" };
        static readonly string[] Descriptions = {
            "Recovered in Ancient Egypt. The first piece of the Chrono Device.",
            "Recovered in the Wild West. The second piece of the Chrono Device.",
            "Claimed from the Arena Champion. This bronze gear opens the portal to the Samurai era."
        };

        void Awake()
        {
            instance=this;
            panel.SetActive(false);
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            returnButton.onClick.AddListener(Close);
            for(int i=0;i<slots.Length;i++){int index=i;slots[i].onClick.AddListener(()=>SelectItem(index));}
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.I)){if(open)Close();else Open();return;}
            if(!open)return;
            if(Input.GetKeyDown(KeyCode.Escape)){Close();return;}
            if(Input.GetKeyDown(KeyCode.RightArrow))SelectItem((selection+1)%slots.Length);
            if(Input.GetKeyDown(KeyCode.LeftArrow))SelectItem((selection+slots.Length-1)%slots.Length);
            for(int i=0;i<slots.Length;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))SelectItem(i);
        }
        public void Open()
        {
            if(open)return;
            open=true;previousScale=Time.timeScale;Time.timeScale=0;
            panel.SetActive(true);SelectItem(Owned-1);
        }
        public void Close()
        {
            if(!open)return;
            open=false;closedFrame=Time.frameCount;panel.SetActive(false);Time.timeScale=previousScale;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        }
        void OnDisable(){if(open)Close();if(instance==this)instance=null;}
        public void SelectItem(int index)
        {
            selection=Mathf.Clamp(index,0,slots.Length-1);
            count.text="FRAGMENTS   "+Owned+" / "+slots.Length;
            for(int i=0;i<slots.Length;i++){
                slotIcons[i].sprite=i<Owned?items[i]:unknown;
                slotBorders[i].color=i==selection?new Color32(255,218,136,255):i<Owned?new Color32(163,120,71,255):new Color32(83,75,90,255);
            }
            bool acquired=selection<Owned;
            detailIcon.sprite=acquired?items[selection]:unknown;
            itemName.text=acquired?Names[selection]:selection==2?"Arena Gear":"Unknown fragment";
            description.text=acquired?Descriptions[selection]:selection==2?"Defeat the Arena Champion and collect the gear he leaves behind.":"This socket is empty. Its fragment lies in a later timeline.";
        }
    }

}
