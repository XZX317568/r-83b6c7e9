// =============================================================================
// TouchInputBridge.cs  —  Probably Stolen iOS 移植：触屏 => 鼠标/键盘 输入桥
// -----------------------------------------------------------------------------
// 背景：
//   本项目是 Unity 2021.3 (Mono) 的 Windows 游戏，全部操作依赖鼠标（左键拖拽、
//   右键菜单、滚轮缩放）与键盘（ESC 等热键）。iOS 上只有触摸屏，因此需要一层
//   适配：
//     * 单指拖拽            -> 鼠标左键拖拽（Unity 自带 simulateMouseWithTouches 已覆盖）
//     * 长按 400ms          -> 鼠标右键（游戏代码读 Input.GetMouseButton(1)，无法被模拟，
//                              所以这里把状态暴露成静态属性，供移植补丁读取）
//     * 双指捏合            -> 滚轮（ScrollDelta，单位“格”）
//     * 双指拖动            -> 平移（PanDelta，屏幕像素，无缩放依赖）
//     * 单击                -> 悬停/tooltip（HoverPos / IsHovering）
//     * 屏幕右下角虚拟按钮条 -> ESC / 确认 / 右键 三个虚拟按键
//
// 重要设计说明（给后续移植补丁的人看）：
//   1) Unity 的旧版 Input 不允许外部“注入”鼠标事件：Input.GetMouseButton(1)、
//      Input.mouseScrollDelta 只能由真实设备驱动。所以本桥不试图伪造它们，而是
//      提供统一的只读静态状态。若要让未修改的 934 个反编译脚本直接吃到右键/滚轮，
//      需要在编译期放一个“同名 Input 垫片类”（全局命名空间声明 class Input，
//      C# 名字解析会优先选它），垫片内部转发到本类暴露的 GetMouseButton /
//      GetKey / MousePosition / MouseScrollDelta 等兼容方法。本类已经准备好
//      这一套兼容 API（见文件末尾“兼容 API”区域）。
//   2) 本组件带 [DefaultExecutionOrder(-10000)]，保证它的 Update 比所有游戏脚本
//      先跑；这样 RightClickPressed / Tapped / ScrollDelta 之类的“本帧边沿”在
//      同一帧内就绪，游戏脚本读到的永远是精确的一帧边沿。
//   3) 组件用 [RuntimeInitializeOnLoadMethod] 自动装配（DontDestroyOnLoad），
//      不需要修改 EmporiumMenu / InventoryScene 两个巨型场景文件。
//   4) 整个实现包在 #if UNITY_IOS || UNITY_EDITOR 里；其它平台（Windows 打包版）
//      走文件末尾的桩实现：API 形状完全一致但全部返回默认值 + 只打一行日志，
//      这样 Windows 自测版也能正常编译。
// =============================================================================

using UnityEngine;

#if UNITY_IOS || UNITY_EDITOR

[DefaultExecutionOrder(-10000)]
public class TouchInputBridge : MonoBehaviour
{
    // =========================================================================
    // 1. 可调参数
    // =========================================================================

    [Header("手势参数")]
    [Tooltip("长按多久算右键（秒）。游戏里大量“右键 = 开菜单”的地方依赖它。")]
    public float rightClickDelay = 0.4f;

    [Tooltip("单击判定：按下到抬起的最长时间（秒）")]
    public float tapMaxDuration = 0.25f;

    [Tooltip("单击判定：允许的最大位移 / 长按期间的抖动容差（屏幕像素）")]
    public float tapMaxMovePixels = 14f;

    [Tooltip("超过该位移才算拖拽，避免手持抖动被当成拖动")]
    public float dragStartPixels = 10f;

    [Tooltip("单击后悬停状态保持多久（秒），用于让 tooltip 有足够时间显示")]
    public float hoverHoldSeconds = 3f;

    [Tooltip("捏合放大/缩小的灵敏度：屏幕高度的多少比例算一格滚轮")]
    public float scrollNotchScreenRatio = 0.06f;

    [Header("虚拟按键条")]
    [Tooltip("总开关：右下角虚拟按钮条（ESC / OK / RMB）")]
    public bool enableVirtualButtons = true;

    [Tooltip("是否绘制虚拟按钮条（关掉只保留手势，不影响虚拟按键状态）")]
    public bool showButtonBar = true;

    // =========================================================================
    // 2. 对外只读状态（游戏脚本 / Input 垫片读取）
    // =========================================================================

    /// <summary>当前活动的桥实例（可能为 null）。</summary>
    public static TouchInputBridge Instance { get; private set; }

    /// <summary>桥是否已经安装并在跑。</summary>
    public static bool IsRunning { get; private set; }

    /// <summary>本平台是否启用映射（iOS 真机/编辑器为 true）。</summary>
    public static bool Enabled { get; private set; }

    /// <summary>单指按住（等价鼠标左键按住）。</summary>
    public static bool LeftButtonHeld { get; private set; }

    /// <summary>本帧单指拖拽的位移（屏幕像素）。</summary>
    public static Vector2 LeftDragDelta { get; private set; }

    /// <summary>右键是否按住（长按手势 + 虚拟右键按钮，二者取或）。</summary>
    public static bool RightClickHeld => _longPressHeld || _virtualRightHeld;

    /// <summary>本帧右键按下的那一帧（边沿）。</summary>
    public static bool RightClickPressed => _rightPressFrame == Time.frameCount;

    /// <summary>本帧右键松开的那一帧（边沿）。</summary>
    public static bool RightClickReleased => _rightReleaseFrame == Time.frameCount;

    /// <summary>右键位置（屏幕像素，左下角原点，与 Input.mousePosition 同坐标系）。</summary>
    public static Vector2 RightClickPos { get; private set; }

    /// <summary>右键按住状态下拖拽的位移（屏幕像素）。</summary>
    public static Vector2 RightDragDelta { get; private set; }

    /// <summary>本帧滚轮量，单位“格”：捏合张开为正（放大），捏合收拢为负（缩小）。</summary>
    public static float ScrollDelta { get; private set; }

    /// <summary>本帧双指平移量（屏幕像素）。</summary>
    public static Vector2 PanDelta { get; private set; }

    /// <summary>本帧双指平移量（按屏幕高度归一化，便于换算世界坐标）。</summary>
    public static Vector2 PanDeltaNormalized { get; private set; }

    /// <summary>本帧双指间距变化比例（&gt;1 表示张开）。</summary>
    public static float PinchScale { get; private set; }

    /// <summary>悬停位置（屏幕像素）。</summary>
    public static Vector2 HoverPos { get; private set; }

    /// <summary>是否处于悬停状态（手指按住，或单击后 hoverHoldSeconds 秒内）。</summary>
    public static bool IsHovering { get; private set; }

    /// <summary>本帧是否完成了一次“单击/轻点”（边沿）。</summary>
    public static bool Tapped { get; private set; }

    /// <summary>当前是否处于双指手势中。</summary>
    public static bool TwoFingerActive { get; private set; }

    /// <summary>参与手势的手指数（不含按在虚拟按钮条上的手指）。</summary>
    public static int FingerCount { get; private set; }

    /// <summary>当前指针位置（屏幕像素）。</summary>
    public static Vector2 PointerPosition { get; private set; }

    /// <summary>合成后的鼠标位置（给 Input 垫片的 mousePosition 用）。</summary>
    public static Vector3 MousePosition { get; private set; }

    /// <summary>合成后的滚轮向量（给 Input 垫片的 mouseScrollDelta 用）。</summary>
    public static Vector2 MouseScrollDelta { get; private set; }

    /// <summary>长按已经触发（此时左键那一下应被视为右键，可用于抑制误操作）。</summary>
    public static bool LongPressActive => _longPressFired;

    /// <summary>虚拟按钮 ESC：本帧按下 / 是否按住。</summary>
    public static bool VirtualEscapePressed => _escPressFrame == Time.frameCount;
    public static bool VirtualEscapeHeld => _escHeld;

    /// <summary>虚拟按钮 确认（Enter）：本帧按下 / 是否按住。</summary>
    public static bool VirtualConfirmPressed => _confirmPressFrame == Time.frameCount;
    public static bool VirtualConfirmHeld => _confirmHeld;

    /// <summary>虚拟按钮 右键：本帧按下 / 是否按住。</summary>
    public static bool VirtualRightPressed => _vRightPressFrame == Time.frameCount;
    public static bool VirtualRightHeld => _virtualRightHeld;

    // =========================================================================
    // 3. 内部状态
    // =========================================================================

    private const int MaxPointers = 5;
    private const int NoPointer = -1;
    private const int MousePointerId = -100;

    private static bool _longPressHeld;
    private static bool _longPressFired;
    private static bool _virtualRightHeld;
    private static bool _escHeld;
    private static bool _confirmHeld;

    private static int _leftPressFrame = -1;
    private static int _leftReleaseFrame = -1;
    private static int _rightPressFrame = -1;
    private static int _rightReleaseFrame = -1;
    private static int _escPressFrame = -1;
    private static int _confirmPressFrame = -1;
    private static int _vRightPressFrame = -1;

    // 手势机状态（实例级）
    private readonly Vector2[] _activePositions = new Vector2[MaxPointers];
    private readonly int[] _activeIds = new int[MaxPointers];
    private int _activeCount;

    private int _primaryId = NoPointer;
    private bool _primaryHeld;
    private bool _primarySuppressTap;
    private Vector2 _primaryDownPos;
    private Vector2 _primaryPrevPos;
    private float _primaryDownTime;

    private bool _twoFingerMode;
    private Vector2 _prevCentroid;
    private float _prevDistance = 1f;

    private float _hoverExpire;

    // 本帧聚合结果（Update 末尾写入对外只读状态）
    private Vector2 _frameLeftDrag;
    private Vector2 _frameRightDrag;
    private Vector2 _framePan;
    private float _frameScroll;
    private float _framePinchScale = 1f;
    private bool _frameTap;

    // 虚拟按钮条
    private int _barFingerId = NoPointer;
    private int _barIndex = -1;
    private bool _barMouseHeld;
    private Rect[] _buttonRects;
    private GUIStyle _boxStyle;
    private GUIStyle _labelStyle;
    private int _styleFontSize = -1;

    // =========================================================================
    // 4. 生命周期 / 自动装配
    // =========================================================================

    /// <summary>
    /// 自动装配：不修改场景文件也能让桥生效。编辑器与 iOS 构建里都会执行。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null)
        {
            return;
        }

        bool usable = Application.isEditor || Application.isMobilePlatform || Input.touchSupported;
        if (!usable)
        {
            Debug.Log("[iOSPort] TouchInputBridge: 当前平台没有触屏，触屏映射未启用（只打这一行日志）。");
            return;
        }

        var go = new GameObject("[iOSPort] TouchInputBridge");
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<TouchInputBridge>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Enabled = Application.isEditor || Application.isMobilePlatform || Input.touchSupported;
        IsRunning = Enabled;

        if (!Enabled)
        {
            Debug.Log("[iOSPort] TouchInputBridge: 当前平台没有触屏，触屏映射未启用（只打这一行日志）。");
            return;
        }

        // 关键：强制打开“触摸模拟鼠标”。多数 Unity 工程默认就是 true，
        // 但被插件改过之后单指点击就全废了，这里每帧也会再兜底一次。
        Input.simulateMouseWithTouches = true;
        Input.multiTouchEnabled = true;

        if (_buttonRects == null)
        {
            _buttonRects = new Rect[3];
        }
    }

    private void OnEnable()
    {
        if (!Enabled)
        {
            return;
        }
        Input.simulateMouseWithTouches = true;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsRunning = false;
            ClearAllState();
        }
    }

    private void OnApplicationFocus(bool focus)
    {
        // 来电话 / 切后台时手指状态会丢失，必须清空，否则会卡在“按住”状态
        if (!focus)
        {
            ClearAllState();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            ClearAllState();
        }
    }

    // =========================================================================
    // 5. 每帧主循环
    // =========================================================================

    private void Update()
    {
        if (!Enabled)
        {
            return;
        }

        if (!Input.simulateMouseWithTouches)
        {
            Input.simulateMouseWithTouches = true;
        }

        // 每帧清零“增量/边沿”类数据
        _frameLeftDrag = Vector2.zero;
        _frameRightDrag = Vector2.zero;
        _framePan = Vector2.zero;
        _frameScroll = 0f;
        _framePinchScale = 1f;
        _frameTap = false;

        Rect[] bar = ComputeButtonRects();
        UpdateVirtualButtons(bar);
        CollectGesturePointers();

        if (_activeCount >= 2)
        {
            UpdateTwoFinger();
        }
        else if (_activeCount == 1)
        {
            UpdateSingleFinger();
        }
        else
        {
            EndPointers();
        }

        // ---------------- 写回对外只读状态 ----------------
        LeftButtonHeld = _primaryHeld;
        LeftDragDelta = _frameLeftDrag;
        RightDragDelta = _frameRightDrag;
        ScrollDelta = Mathf.Clamp(_frameScroll, -8f, 8f);
        MouseScrollDelta = new Vector2(0f, ScrollDelta);
        PanDelta = _framePan;
        PanDeltaNormalized = new Vector2(
            Screen.height > 0 ? _framePan.x / Screen.height : 0f,
            Screen.height > 0 ? _framePan.y / Screen.height : 0f);
        PinchScale = _framePinchScale;
        Tapped = _frameTap;
        TwoFingerActive = _twoFingerMode;
        FingerCount = _activeCount;
        IsHovering = _primaryHeld || Time.realtimeSinceStartup <= _hoverExpire;
        MousePosition = PointerPosition;
    }

    // =========================================================================
    // 6. 指针采集
    // =========================================================================

    /// <summary>采集参与手势的手指：跳过按在虚拟按钮条上的那根，跳过已抬起的手指。</summary>
    private void CollectGesturePointers()
    {
        _activeCount = 0;

        if (Input.touchCount > 0)
        {
            int count = Input.touchCount;
            for (int i = 0; i < count && _activeCount < MaxPointers; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.fingerId == _barFingerId)
                {
                    continue; // 被按钮条吃掉
                }
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    continue; // 本帧已抬起，不算“按住”
                }

                _activePositions[_activeCount] = t.position;
                _activeIds[_activeCount] = t.fingerId;
                _activeCount++;
            }
        }
        else
        {
            // 编辑器 / 无触屏设备：拿鼠标左键当“一根手指”，方便在 Windows 上自测单指路径
            if (Input.GetMouseButton(0) && !_barMouseHeld)
            {
                _activePositions[0] = Input.mousePosition;
                _activeIds[0] = MousePointerId;
                _activeCount = 1;
            }
        }

    }

    // =========================================================================
    // 7. 手势状态机
    // =========================================================================

    private void UpdateSingleFinger()
    {
        Vector2 pos = _activePositions[0];
        int id = _activeIds[0];

        if (_twoFingerMode)
        {
            // 双指里抬起一根：剩下的这根不参与单击判定
            _twoFingerMode = false;
            BeginPress(id, pos, true);
        }
        else if (!_primaryHeld || id != _primaryId)
        {
            BeginPress(id, pos, false);
        }
        else
        {
            Vector2 delta = pos - _primaryPrevPos;
            _primaryPrevPos = pos;

            float moveFromStart = (pos - _primaryDownPos).magnitude;
            float heldTime = Time.realtimeSinceStartup - _primaryDownTime;

            if (!_longPressFired && heldTime >= rightClickDelay && moveFromStart <= tapMaxMovePixels)
            {
                FireLongPress(pos);
            }

            if (_longPressHeld)
            {
                _frameRightDrag += delta;
                RightClickPos = pos;
            }
            else if (moveFromStart > dragStartPixels)
            {
                _frameLeftDrag += delta;
            }
        }

        PointerPosition = pos;
        HoverPos = pos;
        _hoverExpire = Time.realtimeSinceStartup + hoverHoldSeconds;
    }

    private void UpdateTwoFinger()
    {
        Vector2 centro = (_activePositions[0] + _activePositions[1]) * 0.5f;
        float distance = Vector2.Distance(_activePositions[0], _activePositions[1]);

        if (!_twoFingerMode)
        {
            // 第二根手指落下：取消单击候选，若长按已触发则立刻松开右键
            _twoFingerMode = true;
            _primarySuppressTap = true;
            _longPressFired = false;
            if (_longPressHeld)
            {
                _longPressHeld = false;
                _rightReleaseFrame = Time.frameCount;
            }

            _prevCentroid = centro;
            _prevDistance = Mathf.Max(distance, 1f);
            PointerPosition = centro;
            return;
        }

        Vector2 deltaCentroid = centro - _prevCentroid;
        float deltaDistance = distance - _prevDistance;
        float notchPixels = Mathf.Max(Screen.height * scrollNotchScreenRatio, 32f);

        _framePinchScale = _prevDistance > 1f ? distance / _prevDistance : 1f;
        _prevCentroid = centro;
        _prevDistance = Mathf.Max(distance, 1f);

        _framePan += deltaCentroid;
        _frameScroll += deltaDistance / notchPixels;

        PointerPosition = centro;
        HoverPos = centro;
    }

    private void EndPointers()
    {
        _barMouseHeld = false;

        if (!_primaryHeld)
        {
            _twoFingerMode = false;
            return;
        }

        float duration = Time.realtimeSinceStartup - _primaryDownTime;
        float moved = (_primaryPrevPos - _primaryDownPos).magnitude;
        bool isTap = !_longPressFired
                     && !_primarySuppressTap
                     && !_twoFingerMode
                     && duration <= tapMaxDuration
                     && moved <= tapMaxMovePixels;

        if (_longPressHeld)
        {
            _longPressHeld = false;
            _rightReleaseFrame = Time.frameCount;
        }

        if (isTap)
        {
            _frameTap = true;
            HoverPos = _primaryPrevPos;
            _hoverExpire = Time.realtimeSinceStartup + hoverHoldSeconds;
        }

        _primaryHeld = false;
        _primaryId = NoPointer;
        _leftReleaseFrame = Time.frameCount;
        _primarySuppressTap = false;
        _longPressFired = false;
        _twoFingerMode = false;
    }

    private void BeginPress(int id, Vector2 pos, bool suppressTap)
    {
        _primaryId = id;
        _primaryHeld = true;
        _primarySuppressTap = suppressTap;
        _primaryDownPos = pos;
        _primaryPrevPos = pos;
        _primaryDownTime = Time.realtimeSinceStartup;
        _longPressFired = false;
        _leftPressFrame = Time.frameCount;

        PointerPosition = pos;
        HoverPos = pos;
        _hoverExpire = Time.realtimeSinceStartup + hoverHoldSeconds;
    }

    private void FireLongPress(Vector2 pos)
    {
        _longPressFired = true;
        _longPressHeld = true;
        _rightPressFrame = Time.frameCount;
        RightClickPos = pos;
        _frameRightDrag = Vector2.zero;
    }

    // =========================================================================
    // 8. 右下角虚拟按钮条（ESC / OK / RMB）
    // =========================================================================

    private static readonly string[] ButtonLabels = { "ESC", "OK", "RMB" };

    private float GetBarScale()
    {
        return Mathf.Clamp(Screen.height / 1080f, 0.65f, 2.6f);
    }

    private Rect[] ComputeButtonRects()
    {
        if (_buttonRects == null)
        {
            _buttonRects = new Rect[3];
        }

        Rect safe = Screen.safeArea;
        if (safe.width < 1f || safe.height < 1f)
        {
            safe = new Rect(0f, 0f, Screen.width, Screen.height);
        }

        float s = GetBarScale();
        float bw = 150f * s;
        float bh = 84f * s;
        float gap = 14f * s;
        float margin = 22f * s;
        float totalWidth = bw * 3f + gap * 2f;
        float x0 = safe.xMax - margin - totalWidth;
        float y0 = safe.y + margin;

        _buttonRects[0] = new Rect(x0, y0, bw, bh);
        _buttonRects[1] = new Rect(x0 + bw + gap, y0, bw, bh);
        _buttonRects[2] = new Rect(x0 + (bw + gap) * 2f, y0, bw, bh);
        return _buttonRects;
    }

    /// <summary>命中测试：返回命中的按钮索引，未命中返回 -1。</summary>
    private static int HitTest(Rect[] rects, Vector2 pos)
    {
        if (rects == null)
        {
            return -1;
        }
        for (int i = 0; i < rects.Length; i++)
        {
            if (rects[i].Contains(pos))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// 虚拟按钮的输入处理放在 Update 里（而不是 OnGUI 的 GUI.Button），
    /// 这样按键的“按下帧”是确定的，不受 IMGUI 多次 Layout/Repaint 的影响。
    /// </summary>
    private void UpdateVirtualButtons(Rect[] bar)
    {
        if (!enableVirtualButtons)
        {
            if (_barIndex >= 0)
            {
                BarUp(_barIndex);
                _barIndex = -1;
            }
            _barFingerId = NoPointer;
            _barMouseHeld = false;
            return;
        }

        bool pressedNow = false;
        bool releasedNow = false;

        if (Input.touchCount > 0)
        {
            int count = Input.touchCount;
            bool capturedStillDown = false;

            if (_barFingerId != NoPointer)
            {
                for (int i = 0; i < count; i++)
                {
                    Touch t = Input.GetTouch(i);
                    if (t.fingerId != _barFingerId)
                    {
                        continue;
                    }
                    capturedStillDown = true;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        releasedNow = true;
                    }
                    else if (HitTest(bar, t.position) != _barIndex)
                    {
                        // 手指滑出按钮：立即松开虚拟键（不做“滑回来继续按”的花活）
                        releasedNow = true;
                    }
                    break;
                }
                if (!capturedStillDown)
                {
                    releasedNow = true;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    Touch t = Input.GetTouch(i);
                    if (t.phase != TouchPhase.Began)
                    {
                        continue;
                    }
                    int hit = HitTest(bar, t.position);
                    if (hit >= 0)
                    {
                        _barFingerId = t.fingerId;
                        _barIndex = hit;
                        pressedNow = true;
                        break;
                    }
                }
            }
        }
        else
        {
            Vector2 mouse = Input.mousePosition;
            if (!_barMouseHeld && Input.GetMouseButtonDown(0))
            {
                int hit = HitTest(bar, mouse);
                if (hit >= 0)
                {
                    _barMouseHeld = true;
                    _barIndex = hit;
                    pressedNow = true;
                }
            }
            else if (_barMouseHeld && Input.GetMouseButtonUp(0))
            {
                releasedNow = true;
            }
        }

        if (pressedNow && _barIndex >= 0)
        {
            BarDown(_barIndex);
        }

        if (releasedNow && _barIndex >= 0)
        {
            BarUp(_barIndex);
            _barIndex = -1;
            _barFingerId = NoPointer;
            _barMouseHeld = false;
        }
    }

    private void BarDown(int index)
    {
        if (index == 0)
        {
            _escHeld = true;
            _escPressFrame = Time.frameCount;
        }
        else if (index == 1)
        {
            _confirmHeld = true;
            _confirmPressFrame = Time.frameCount;
        }
        else if (index == 2)
        {
            _virtualRightHeld = true;
            _vRightPressFrame = Time.frameCount;
            if (!_longPressHeld)
            {
                _rightPressFrame = Time.frameCount;
                RightClickPos = PointerPosition;
            }
        }
    }

    private void BarUp(int index)
    {
        if (index == 0)
        {
            _escHeld = false;
        }
        else if (index == 1)
        {
            _confirmHeld = false;
        }
        else if (index == 2)
        {
            _virtualRightHeld = false;
            if (!_longPressHeld)
            {
                _rightReleaseFrame = Time.frameCount;
            }
        }
    }

    private void EnsureStyles(float scale)
    {
        int fontSize = Mathf.RoundToInt(30f * scale);
        if (_boxStyle == null)
        {
            _boxStyle = new GUIStyle(GUI.skin.box);
            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.alignment = TextAnchor.MiddleCenter;
            _labelStyle.fontStyle = FontStyle.Bold;
        }
        if (_styleFontSize != fontSize)
        {
            _styleFontSize = fontSize;
            _labelStyle.fontSize = fontSize;
        }
    }

    private void OnGUI()
    {
        if (!Enabled || !enableVirtualButtons || !showButtonBar)
        {
            return;
        }

        Rect[] rects = ComputeButtonRects();
        float scale = GetBarScale();
        EnsureStyles(scale);

        Color oldColor = GUI.color;
        Color oldBackground = GUI.backgroundColor;
        GUI.depth = -1000;

        for (int i = 0; i < rects.Length; i++)
        {
            bool pressed = (i == _barIndex) && (_barFingerId != NoPointer || _barMouseHeld);
            GUI.color = new Color(1f, 1f, 1f, pressed ? 1f : 0.6f);
            GUI.backgroundColor = pressed
                ? new Color(0.35f, 0.8f, 1f, 0.95f)
                : new Color(0.08f, 0.08f, 0.1f, 0.8f);
            GUI.Box(rects[i], GUIContent.none, _boxStyle);
            GUI.Label(rects[i], ButtonLabels[i], _labelStyle);
        }

        GUI.color = oldColor;
        GUI.backgroundColor = oldBackground;
    }

    // =========================================================================
    // 9. 兼容 API —— 给“同名 Input 垫片”调用
    // -------------------------------------------------------------------------
    // 用法（另开一个文件，全局命名空间）：
    //   public static class Input
    //   {
    //       public static Vector3 mousePosition => TouchInputBridge.MousePosition;
    //       public static Vector2 mouseScrollDelta => TouchInputBridge.MouseScrollDelta;
    //       public static bool GetMouseButton(int b) => TouchInputBridge.GetMouseButton(b);
    //       ... 其余成员转发 UnityEngine.Input
    //   }
    // 注意：全局命名空间里的 Input 会遮蔽 using UnityEngine 导入的 Input，
    //      因此 934 个反编译脚本不用改一行就能吃到触屏映射。
    // =========================================================================

    public static bool GetMouseButton(int button)
    {
        if (button == 0)
        {
            return LeftButtonHeld;
        }
        if (button == 1)
        {
            return RightClickHeld;
        }
        return Input.GetMouseButton(button);
    }

    public static bool GetMouseButtonDown(int button)
    {
        if (button == 0)
        {
            return _leftPressFrame == Time.frameCount;
        }
        if (button == 1)
        {
            return RightClickPressed;
        }
        return Input.GetMouseButtonDown(button);
    }

    public static bool GetMouseButtonUp(int button)
    {
        if (button == 0)
        {
            return _leftReleaseFrame == Time.frameCount;
        }
        if (button == 1)
        {
            return RightClickReleased;
        }
        return Input.GetMouseButtonUp(button);
    }

    public static bool GetKey(KeyCode key)
    {
        if (key == KeyCode.Escape)
        {
            return VirtualEscapeHeld || Input.GetKey(key);
        }
        if (key == KeyCode.Return || key == KeyCode.KeypadEnter || key == KeyCode.Space)
        {
            return VirtualConfirmHeld || Input.GetKey(key);
        }
        return Input.GetKey(key);
    }

    public static bool GetKeyDown(KeyCode key)
    {
        if (key == KeyCode.Escape)
        {
            return VirtualEscapePressed || Input.GetKeyDown(key);
        }
        if (key == KeyCode.Return || key == KeyCode.KeypadEnter || key == KeyCode.Space)
        {
            return VirtualConfirmPressed || Input.GetKeyDown(key);
        }
        return Input.GetKeyDown(key);
    }

    public static bool GetKeyUp(KeyCode key)
    {
        if (key == KeyCode.Escape)
        {
            return !VirtualEscapeHeld && Input.GetKeyUp(key);
        }
        if (key == KeyCode.Return || key == KeyCode.KeypadEnter || key == KeyCode.Space)
        {
            return !VirtualConfirmHeld && Input.GetKeyUp(key);
        }
        return Input.GetKeyUp(key);
    }

    /// <summary>消费掉当前帧的“单击”事件（返回 true 表示这一帧确实被点了一下）。</summary>
    public static bool ConsumeTap()
    {
        if (!Tapped)
        {
            return false;
        }
        Tapped = false;
        return true;
    }

    /// <summary>清空所有输入状态（切后台、退出场景时调用）。</summary>
    public static void ResetState()
    {
        if (Instance != null)
        {
            Instance.ClearAllState();
        }
        else
        {
            ClearAllStateStatic();
        }
    }

    private void ClearAllState()
    {
        _primaryHeld = false;
        _primaryId = NoPointer;
        _primarySuppressTap = false;
        _longPressFired = false;
        _twoFingerMode = false;
        _activeCount = 0;
        _barFingerId = NoPointer;
        _barIndex = -1;
        _barMouseHeld = false;
        _frameTap = false;
        _frameScroll = 0f;
        _framePan = Vector2.zero;
        _frameLeftDrag = Vector2.zero;
        _frameRightDrag = Vector2.zero;
        _framePinchScale = 1f;
        _leftPressFrame = -1;
        _leftReleaseFrame = -1;
        _hoverExpire = 0f;

        ClearAllStateStatic();
    }

    private static void ClearAllStateStatic()
    {
        _longPressHeld = false;
        _longPressFired = false;
        _virtualRightHeld = false;
        _escHeld = false;
        _confirmHeld = false;
        _leftPressFrame = -1;
        _leftReleaseFrame = -1;
        _rightPressFrame = -1;
        _rightReleaseFrame = -1;
        _escPressFrame = -1;
        _confirmPressFrame = -1;
        _vRightPressFrame = -1;

        LeftButtonHeld = false;
        LeftDragDelta = Vector2.zero;
        RightDragDelta = Vector2.zero;
        ScrollDelta = 0f;
        MouseScrollDelta = Vector2.zero;
        PanDelta = Vector2.zero;
        PanDeltaNormalized = Vector2.zero;
        PinchScale = 1f;
        Tapped = false;
        TwoFingerActive = false;
        FingerCount = 0;
        IsHovering = false;
    }


}

#else

// =============================================================================
// 非 iOS / 非编辑器平台（例如 Windows 打包版）：
// 触屏映射不启用，只保留与 iOS 版完全一致的 API 形状，方便其它代码照常编译。
// 只打一行日志，不产生任何运行时开销。
// =============================================================================

public class TouchInputBridge : MonoBehaviour
{
    [Header("手势参数")]
    public float rightClickDelay = 0.4f;
    public float tapMaxDuration = 0.25f;
    public float tapMaxMovePixels = 14f;
    public float dragStartPixels = 10f;
    public float hoverHoldSeconds = 3f;
    public float scrollNotchScreenRatio = 0.06f;

    [Header("虚拟按键条")]
    public bool enableVirtualButtons = true;
    public bool showButtonBar = true;

    public static TouchInputBridge Instance => null;
    public static bool IsRunning => false;
    public static bool Enabled => false;

    public static bool LeftButtonHeld => false;
    public static Vector2 LeftDragDelta => Vector2.zero;
    public static bool RightClickHeld => false;
    public static bool RightClickPressed => false;
    public static bool RightClickReleased => false;
    public static Vector2 RightClickPos => Vector2.zero;
    public static Vector2 RightDragDelta => Vector2.zero;
    public static float ScrollDelta => 0f;
    public static Vector2 PanDelta => Vector2.zero;
    public static Vector2 PanDeltaNormalized => Vector2.zero;
    public static float PinchScale => 1f;
    public static Vector2 HoverPos => Vector2.zero;
    public static bool IsHovering => false;
    public static bool Tapped => false;
    public static bool TwoFingerActive => false;
    public static int FingerCount => 0;
    public static Vector2 PointerPosition => Input.mousePosition;
    public static Vector3 MousePosition => Input.mousePosition;
    public static Vector2 MouseScrollDelta => Input.mouseScrollDelta;
    public static bool LongPressActive => false;
    public static bool VirtualEscapePressed => false;
    public static bool VirtualEscapeHeld => false;
    public static bool VirtualConfirmPressed => false;
    public static bool VirtualConfirmHeld => false;
    public static bool VirtualRightPressed => false;
    public static bool VirtualRightHeld => false;

    public static bool GetMouseButton(int button) => Input.GetMouseButton(button);
    public static bool GetMouseButtonDown(int button) => Input.GetMouseButtonDown(button);
    public static bool GetMouseButtonUp(int button) => Input.GetMouseButtonUp(button);
    public static bool GetKey(KeyCode key) => Input.GetKey(key);
    public static bool GetKeyDown(KeyCode key) => Input.GetKeyDown(key);
    public static bool GetKeyUp(KeyCode key) => Input.GetKeyUp(key);

    public static bool ConsumeTap() => false;
    public static void ResetState() { }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LogDisabledOnce()
    {
        Debug.Log("[iOSPort] TouchInputBridge: 当前平台未启用触屏映射（非 UNITY_IOS / UNITY_EDITOR），只打这一行日志。");
    }
}

#endif
