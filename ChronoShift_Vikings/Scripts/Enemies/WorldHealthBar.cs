using UnityEngine;

namespace ChronoShift.Vikings
{
    // Small health bar floating above an enemy (two stretched white sprites).
    public class WorldHealthBar : MonoBehaviour
    {
        public Transform fill;
        public SpriteRenderer fillRenderer;
        public float width = 1.2f;
        public Color highColor = new Color(0.35f, 0.85f, 0.2f, 1f);
        public Color lowColor = new Color(0.9f, 0.2f, 0.15f, 1f);

        public void SetFraction(float f)
        {
            f = Mathf.Clamp01(f);
            if (fill != null)
            {
                fill.localScale = new Vector3(width * f, fill.localScale.y, 1f);
                fill.localPosition = new Vector3(-width * (1f - f) * 0.5f, fill.localPosition.y, fill.localPosition.z);
            }
            if (fillRenderer != null) fillRenderer.color = f > 0.35f ? highColor : lowColor;
        }
    }
}
