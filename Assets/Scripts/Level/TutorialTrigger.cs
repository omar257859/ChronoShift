using UnityEngine;

// Shows a hint the first time the player walks past (each trap is introduced alone - GDD 4.1.5)
public class TutorialTrigger : PlayerTriggerZone
{
    [TextArea] public string hint = "Hint";
    public float duration = 5f;

    protected override void OnPlayerEnter()
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowHint(hint, duration);
    }
}
