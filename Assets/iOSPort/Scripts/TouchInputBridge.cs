using System;
using System.Collections.Generic;
using System.Linq;
using ProbablyStolen.Port;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using RawInput = UnityEngine.Input;

// Raw device collection only. Every game/UI consumer reads the single published frame.
[DefaultExecutionOrder(-10000)]
public sealed class TouchInputBridge : MonoBehaviour
{
    public static TouchInputBridge Instance { get; private set; }
    public static bool Enabled => PortInput.TouchMode;
    public static bool IsRunning => Instance != null && Enabled;
    private readonly PortGestureMachine gestures = new PortGestureMachine();
    private readonly List<PortContact> contacts = new List<PortContact>();
    private readonly List<PortContact> gameContacts = new List<PortContact>();
    private readonly PortContactRouter contactRouter = new PortContactRouter();
    private readonly PortTwoFingerRouter twoFinger = new PortTwoFingerRouter();
    private bool mousePreview, previousSimulation;
    private EventSystem installedSystem;
    private readonly List<RaycastResult> holdHits = new List<RaycastResult>();
    public float PixelsPerPoint => PortScreen.PixelsPerPoint;
#if PORT_OFFLINE_DESKTOP
    // Test seam replaces raw contacts only; the production state machine, facade,
    // action manager and UGUI processing remain active in the real player.
    internal Func<IReadOnlyList<PortContact>> TestContacts;
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        bool preview = Environment.GetCommandLineArgs().Contains("-port-touch-preview");
        if (Application.platform != RuntimePlatform.IPhonePlayer && !preview) return;
        if (Instance != null) return;
        var bridge = new GameObject("[iOSPort] TouchInputBridge").AddComponent<TouchInputBridge>();
        bridge.mousePreview = preview;
    }
    private void Awake()
    {
        Instance = this; DontDestroyOnLoad(gameObject);
        previousSimulation = RawInput.simulateMouseWithTouches;
        RawInput.simulateMouseWithTouches = false; RawInput.multiTouchEnabled = true;
        PortInput.TouchMode = true;
        gestures.RequiresLeftHold = RequiresLeftHold;
        gameObject.AddComponent<PortTouchToolbar>();
        gameObject.AddComponent<PortPhoneFocus>();
        SceneManager.sceneLoaded += SceneLoaded;
    }
    private void SceneLoaded(Scene scene, LoadSceneMode mode) { ResetState(); InstallUI(); }
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        if (Instance != this) return;
        PortInput.SnapshotKeys(true); PortInput.TouchMode = false;
        RawInput.simulateMouseWithTouches = previousSimulation; Instance = null;
    }
    private void OnApplicationFocus(bool value) { if (!value) ResetState(); }
    private void OnApplicationPause(bool value) { if (value) ResetState(); }
    private bool RequiresLeftHold(Vector2 position)
    {
        var system = EventSystem.current;
        if (system == null || Interactable.isPaused) return false;
        holdHits.Clear();
        system.RaycastAll(new PointerEventData(system) { position = position }, holdHits);
        if (holdHits.Count == 0) return false;
        var target = holdHits[0].gameObject.GetComponentInParent<Interactable>();
        return target != null && target.isAvailable && !target.isControlable &&
            target.TryGetComponent<IHoldClickable>(out var hold) && hold.ShouldRequireHold();
    }
    public static void ResetState()
    {
        if (Instance == null) return;
        Instance.gestures.Cancel();
        Instance.contactRouter.Cancel();
        PortInput.SnapshotKeys(true);
        if (InputActionManager.current != null) InputActionManager.current.CancelPointerActions();
        // On focus loss Unity may stop Updates. Clear UI press targets immediately,
        // without executing click or drop, before its own focus handler runs.
        if (Instance.installedSystem != null)
            Instance.installedSystem.GetComponent<PortStandaloneInputModule>()?.CancelPointers();
    }
    private void Update()
    {
        InstallUI();
        contacts.Clear();
#if PORT_OFFLINE_DESKTOP
        if (TestContacts != null) contacts.AddRange(TestContacts());
        else
#endif
        if (RawInput.touchCount > 0)
        {
            for (int i = 0; i < RawInput.touchCount; i++)
            {
                var t = RawInput.GetTouch(i);
                contacts.Add(new PortContact(t.fingerId, t.position, t.phase));
            }
        }
        else if (mousePreview && (RawInput.GetMouseButton(0) || RawInput.GetMouseButtonUp(0)))
            contacts.Add(new PortContact(-100, RawInput.mousePosition, RawInput.GetMouseButtonDown(0) ? TouchPhase.Began :
                RawInput.GetMouseButtonUp(0) ? TouchPhase.Ended : TouchPhase.Moved));
        contactRouter.Filter(contacts, gameContacts);
        PortInput.Pointer = gestures.Step(gameContacts, Time.unscaledTime, PixelsPerPoint);
        PortInput.Scroll = Vector2.zero;
        twoFinger.Update(PortInput.Pointer, PixelsPerPoint);
        PortInput.SnapshotKeys(PortInput.Cancelled);
    }
    private void InstallUI()
    {
        var system = EventSystem.current;
        if (system == null || installedSystem == system) return;
        var original = system.GetComponent<StandaloneInputModule>();
        if (original == null) throw new InvalidOperationException("Touch mode requires the scene's StandaloneInputModule");
        var adapter = system.GetComponent<PortUIInput>() ?? system.gameObject.AddComponent<PortUIInput>();
        var module = system.GetComponent<PortStandaloneInputModule>() ?? system.gameObject.AddComponent<PortStandaloneInputModule>();
        module.inputOverride = adapter;
        if (original != module)
        {
            module.horizontalAxis = original.horizontalAxis; module.verticalAxis = original.verticalAxis;
            module.submitButton = original.submitButton; module.cancelButton = original.cancelButton;
            module.inputActionsPerSecond = original.inputActionsPerSecond; module.repeatDelay = original.repeatDelay;
            original.enabled = false;
        }
        installedSystem = system;
    }
}
