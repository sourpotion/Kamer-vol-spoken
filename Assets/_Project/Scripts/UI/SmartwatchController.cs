using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public sealed class SmartwatchController : MonoBehaviour, IPointerClickHandler
{
    public Text label;
    public Image fill;
    [SerializeField] float cooldown = .35f;
    float nextTap;
    GameSessionManager session;
    PlayerHealth health;
    public void Bind(GameSessionManager owner, PlayerHealth source)
    {
        session = owner;
        health = source;
        health.Changed += Refresh;
        Refresh();
    }
    void OnDestroy() { if (health) health.Changed -= Refresh; }
    void Refresh()
    {
        label.text = $"HP  {health.Current} / {health.Maximum}";
        fill.fillAmount = (float)health.Current / health.Maximum;
    }
    public void OnPointerClick(PointerEventData data)
    {
        if (data is not TrackedDeviceEventData tracked || tracked.interactor is not XRBaseInteractor input ||
            input.handedness != InteractorHandedness.Right || Time.unscaledTime < nextTap) return;
        nextTap = Time.unscaledTime + cooldown;
        var haptics = input.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics.HapticImpulsePlayer>();
        if (haptics) haptics.SendHapticImpulse(.22f,.035f);
        session.Toggle();
    }
}