using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
#if UNITY_EDITOR
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

public sealed class GameSessionManager : MonoBehaviour
{
    public enum Screen { Home, Loading, Playing, Paused, Settings, Dead, Ended }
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
    [SerializeField] Button homeSettings, homeQuit;
    [SerializeField] Text homeTitle;
    [SerializeField] Shader deathBackground;
    DeathBackdrop backdrop;
    float? previousTimeScale;
    bool usingFloorFallback;
    public Slider strength;
    public Text amount;
    public string gameScene = "Main Scene", menuScene = "Main Menu";
    bool walking;
    Coroutine animationRoutine;
    const string ModeKey = "VRPrototype.Walk", StrengthKey = "VRPrototype.Vignette";
    void Start()
    {
#if UNITY_EDITOR
        // The desktop input simulator has no output device for XRI selection or proximity pulses.
        if (!UnityEngine.XR.XRSettings.isDeviceActive && FindAnyObjectByType<XRDeviceSimulator>())
        {
            foreach (var player in head.root.GetComponentsInChildren<HapticImpulsePlayer>(true))
            {
                if (player.hapticOutput.inputSourceMode == XRInputHapticImpulseProvider.InputSourceMode.InputActionReference)
                    player.hapticOutput.inputSourceMode = XRInputHapticImpulseProvider.InputSourceMode.Unused;
            }
        }
#endif
        panel.GetComponent<Canvas>().worldCamera = head.GetComponent<Camera>();
        walking = PlayerPrefs.GetInt(ModeKey, 0) == 1;
        strength.SetValueWithoutNotify(Mathf.Clamp01(PlayerPrefs.GetFloat(StrengthKey, .45f)));
        strength.onValueChanged.AddListener(SetStrength);
        start.onClick.AddListener(() => Load(gameScene));
        homeSettings.onClick.AddListener(() =>
        {
            if (State == Screen.Dead) Load(menuScene);
            else Show(Screen.Settings);
        });
        homeQuit.onClick.AddListener(Quit);
        mainMenu.onClick.AddListener(() => Load(menuScene));
        quit.onClick.AddListener(Quit);
        configure.onClick.AddListener(() => Show(Screen.Settings));
        back.onClick.AddListener(() => Show(homeScene ? Screen.Home : Screen.Paused));
        done.gameObject.SetActive(!homeScene);
        close.onClick.AddListener(Toggle);
        done.onClick.AddListener(Toggle);
        walk.onClick.AddListener(() => SetMode(true));
        hop.onClick.AddListener(() => SetMode(false));
        foreach (var watch in watches) watch.Bind(this, health);
        if (health) health.Changed += CheckForDeath;
        Show(homeScene ? Screen.Home : Screen.Playing);
        StartCoroutine(Fade(1, 0));
    }
    void CheckForDeath()
    {
        if (health.Current > 0 || State != Screen.Playing) return;

        homeTitle.text = "You died";
        start.GetComponentInChildren<Text>(true).text = "Retry";
        homeSettings.GetComponentInChildren<Text>(true).text = "Back To Main Menu";
        backdrop = new DeathBackdrop(head.GetComponent<Camera>(), deathBackground);
        Show(Screen.Dead);
    }

    void LateUpdate()
    {
        // The rig can switch between its prefab height and the XR origin during startup.
        if (homeScene && State != Screen.Loading && usingFloorFallback != (head.position.y < .5f))
            PlacePanel();
    }

    void PlacePanel()
    {
        var direction = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (direction.sqrMagnitude < .5f) direction = Vector3.forward;
        usingFloorFallback = homeScene && head.position.y < .5f;
        float offset = usingFloorFallback ? .21f : -.08f;
        float distance = usingFloorFallback ? 1.25f : 1f;
        panel.transform.SetPositionAndRotation(head.position + direction * distance + Vector3.up * offset,
            Quaternion.LookRotation(direction));
    }

    void FreezeGameplay(bool freeze)
    {
        if (freeze)
        {
            previousTimeScale ??= Time.timeScale;
            Time.timeScale = 0f;
        }
        else if (previousTimeScale.HasValue)
        {
            Time.timeScale = previousTimeScale.Value;
            previousTimeScale = null;
        }
    }

    void OnDestroy()
    {
        if (health) health.Changed -= CheckForDeath;
        backdrop?.Dispose();
        FreezeGameplay(false);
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
        if (teleporting || homeScene) return;
        if (State == Screen.Playing) Show(Screen.Paused);
        else if (State == Screen.Settings || State == Screen.Paused) Show(Screen.Playing);
    }
    public void EndGame()
    {
        if (State == Screen.Playing) Show(Screen.Ended);
    }

    void Show(Screen next)
    {
        var previous = State;
        if (previous == Screen.Dead || previous == Screen.Loading) return;
        State = next;
        FreezeGameplay(!homeScene && next != Screen.Playing);
        if (previous == Screen.Playing && next != Screen.Playing)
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
        bool visible = next != Screen.Playing && next != Screen.Ended;
        if (visible && (previous == Screen.Playing || next == Screen.Home))
            PlacePanel();
        if (visible)
        {
            home.SetActive(next == Screen.Home || next == Screen.Dead);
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
        if (State == Screen.Playing && !teleporting) StartCoroutine(TeleportFade());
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
