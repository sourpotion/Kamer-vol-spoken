using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

public sealed class GameSessionManager : MonoBehaviour
{
    public enum Screen { Home, Loading, Playing, Paused, Settings }
    public Screen State { get; private set; }
    public event System.Action<Screen> StateChanged;
    public event System.Action SessionReset;
    [SerializeField] Behaviour[] pauseWithGameplay = new Behaviour[0];
    bool[] resumeOnClose;
    void Awake() => resumeOnClose = new bool[pauseWithGameplay.Length];
    void OnApplicationPause(bool paused) { if (paused) PlayerPrefs.Save(); }
    public bool homeScene;
    public Transform head;
    public GameObject locomotion;
    public ContinuousMoveProvider move;
    public SnapTurnProvider turn;
    public TeleportationProvider teleport;
    public ControllerInputActionManager[] controllers;
    public TunnelingVignetteController vignette;
    public SmartwatchController[] watches;
    public PlayerHealth health;
    public CanvasGroup panel, fade;
    public GameObject home, pause, settings;
    public Button start, quit, mainMenu, configure, close, back, done, walk, hop;
    public Slider strength;
    public Text amount;
    public string gameScene = "Main Scene", menuScene = "Main Menu";
    bool walking;
    Coroutine animationRoutine;
    const string ModeKey = "VRPrototype.Walk", StrengthKey = "VRPrototype.Vignette";
    void Start()
    {
        walking = PlayerPrefs.GetInt(ModeKey, 0) == 1;
        strength.SetValueWithoutNotify(Mathf.Clamp01(PlayerPrefs.GetFloat(StrengthKey, .45f)));
        strength.onValueChanged.AddListener(SetStrength);
        start.onClick.AddListener(() => Load(gameScene));
        mainMenu.onClick.AddListener(() => Load(menuScene));
        quit.onClick.AddListener(Quit);
        configure.onClick.AddListener(() => Show(Screen.Settings));
        back.onClick.AddListener(() => Show(Screen.Paused));
        close.onClick.AddListener(Toggle);
        done.onClick.AddListener(Toggle);
        walk.onClick.AddListener(() => SetMode(true));
        hop.onClick.AddListener(() => SetMode(false));
        foreach (var watch in watches) watch.Bind(this, health);
        Show(homeScene ? Screen.Home : Screen.Playing);
        StartCoroutine(Fade(1, 0));
    }
    void SetStrength(float value)
    {
        PlayerPrefs.SetFloat(StrengthKey, value);
        UpdateComfort();
    }
    void UpdateComfort()
    {
        amount.text = $"Vignette  {Mathf.RoundToInt(strength.value * 100)}%";
        vignette.defaultParameters.apertureSize = Mathf.Lerp(1, .4f, strength.value);
        vignette.gameObject.SetActive(strength.value > 0);
        walk.interactable = !walking;
        hop.interactable = walking;
    }
    void SetMode(bool value)
    {
        walking = value;
        PlayerPrefs.SetInt(ModeKey, value ? 1 : 0);
        ApplyMovement();
        UpdateComfort();
    }
    void ApplyMovement()
    {
        bool playing = State == Screen.Playing;
        locomotion.SetActive(playing);
        foreach (var input in controllers)
        {
            input.smoothMotionEnabled = walking && input.gameObject.name == "Left Controller";
            input.SetTeleportAllowed(!walking && playing);
        }
        move.enabled = walking && playing;
        teleport.enabled = !walking && playing;
        turn.enabled = playing;
    }
    public void Toggle()
    {
        if (teleporting) return;
        if (State == Screen.Playing) Show(Screen.Paused);
        else if (State == Screen.Settings || State == Screen.Paused) Show(Screen.Playing);
    }
    void Show(Screen next)
    {
        var previous = State;
        State = next;
        if (previous == Screen.Playing && next == Screen.Paused)
        {
            for (int i = 0; i < pauseWithGameplay.Length; i++)
            {
                var component = pauseWithGameplay[i];
                resumeOnClose[i] = component && component.enabled;
                if (resumeOnClose[i]) component.enabled = false;
            }
        }
        if (next == Screen.Playing && previous != Screen.Home)
        {
            for (int i = 0; i < pauseWithGameplay.Length; i++)
                if (resumeOnClose[i] && pauseWithGameplay[i]) pauseWithGameplay[i].enabled = true;
        }
        StateChanged?.Invoke(next);
        ApplyMovement();
        UpdateComfort();
        bool visible = next != Screen.Playing;
        if (visible && (previous == Screen.Playing || next == Screen.Home))
        {
            var direction = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (direction.sqrMagnitude < .5f) direction = Vector3.forward;
            panel.transform.SetPositionAndRotation(head.position + direction + Vector3.down * .08f,
                Quaternion.LookRotation(direction));
            if (next == Screen.Home && head.position.y < .5f)
                panel.transform.position += Vector3.up * 1.45f;
        }
        if (visible)
        {
            home.SetActive(next == Screen.Home);
            pause.SetActive(next == Screen.Paused);
            settings.SetActive(next == Screen.Settings);
        }
        panel.blocksRaycasts = visible;
        panel.interactable = visible;
        if (animationRoutine != null) StopCoroutine(animationRoutine);
        animationRoutine = StartCoroutine(PanelFade(visible));
        if (!visible) PlayerPrefs.Save();
    }
    IEnumerator PanelFade(bool visible)
    {
        panel.gameObject.SetActive(true);
        float from = panel.alpha, target = visible ? 1 : 0;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .14f)
        {
            panel.alpha = Mathf.Lerp(from, target, t);
            panel.transform.localScale = Vector3.one * Mathf.Lerp(.00093f,.001f,panel.alpha);
            yield return null;
        }
        panel.alpha = target;
        panel.gameObject.SetActive(visible);
    }
    IEnumerator Fade(float from, float to)
    {
        fade.gameObject.SetActive(true);
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .18f)
        {
            fade.alpha = Mathf.Lerp(from,to,t);
            yield return null;
        }
        fade.alpha = to;
        fade.gameObject.SetActive(to > 0);
    }
    bool teleporting;
    public void BeginTeleportFade()
    {
        if (!teleporting) StartCoroutine(TeleportFade());
    }
    IEnumerator TeleportFade()
    {
        teleporting = true;
        yield return Fade(0,1);
        yield return new WaitForSecondsRealtime(.06f);
        yield return Fade(1,0);
        teleporting = false;
    }
    void Load(string destination)
    {
        if (State == Screen.Loading) return;
        State = Screen.Loading;
        StateChanged?.Invoke(State);
        panel.blocksRaycasts = false;
        ApplyMovement();
        StartCoroutine(Transition(destination));
    }
    IEnumerator Transition(string destination)
    {
        yield return Fade(0,1);
        PlayerPrefs.Save();
        SessionReset?.Invoke();
        if (health) health.ResetHealth();
        yield return SceneManager.LoadSceneAsync(destination);
    }
    void Quit()
    {
        if (State == Screen.Loading) return;
        State = Screen.Loading;
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}