namespace ChronoShiftLevels.Rome
{
    using UnityEngine;
    using UnityEngine.UI;

    public class LevelHud : MonoBehaviour
    {
        public PlayerStats player;
        public RomanTimeline level;
        public Image healthBar;
        public RomanEnemy champion;
        public Image bossHealthBar;
        [SerializeField] Color healthyColor = new Color32(83, 213, 125, 255);
        [SerializeField] Color lowHealthColor = new Color32(241, 56, 63, 255);
        public Text fragments, message, bossHealth;
        void Awake()
        {
            bossHealthBar.sprite = null;
            bossHealthBar.type = Image.Type.Simple;
            var track = (RectTransform)bossHealthBar.transform.parent;
            track.sizeDelta = new Vector2(268, 19);
        }

        void LateUpdate()
        {
            healthBar.fillAmount = (float)player.Health / player.maxHealth;
            healthBar.color = healthBar.fillAmount <= .5f ? lowHealthColor : healthyColor;
            fragments.text = level.Collected ? "FRAGMENTS  3 / 5" : "FRAGMENTS  2 / 5";
            bool showBoss = level.BossEncounterActive;
            if (bossHealth.gameObject.activeSelf != showBoss)
                bossHealth.gameObject.SetActive(showBoss);
            if (showBoss)
            {
                float fraction = Mathf.Clamp01((float)champion.health / champion.maxHealth);
                var fill = bossHealthBar.rectTransform;
                fill.anchorMax = new Vector2(fraction, 1f);
                fill.offsetMin = new Vector2(2f, 2f);
                fill.offsetMax = new Vector2(Mathf.Lerp(2f, -2f, fraction), -2f);
                bossHealthBar.color = fraction <= .5f ? lowHealthColor : healthyColor;
                bossHealth.text = "Arena Champion   " + champion.health + " / " + champion.maxHealth + " HP";
            }
            message.text = level.DisplayMessage;
        }
    }

}
