using UnityEngine;

namespace RopeParticleDemo
{
    public enum DemoMode
    {
        Rope,
        Particles
    }

    /// <summary>
    /// Application shell: builds the shared stage and both interactive labs, handles
    /// switching, global shortcuts and the immediate-mode overlay.
    /// </summary>
    public class DemoApp : MonoBehaviour
    {
        public DemoMode startMode = DemoMode.Rope;

        public Camera MainCamera { get; private set; }
        public OrbitCamera Orbit { get; private set; }
        public DemoMode CurrentMode { get; private set; }
        public bool Paused { get; private set; }
        public float Fps { get; private set; }

        public Rect InfoPanelRect { get; private set; }
        public Rect ControlPanelRect { get; private set; }

        RopeLab _rope;
        ParticleLab _particles;
        GameObject _ropeRoot;
        GameObject _particleRoot;
        Font _font;
        bool _showHelp;
        Rect _topRect;
        Rect _hintRect;
        float _fpsSmooth = 60f;
        int _lastScreenHeight;
        float _uiScale = 1f;

        void Awake()
        {
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 0;

            SetupCamera();
            EnvironmentBuilder.Build(transform);

            _font = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "SimHei",
                "Noto Sans CJK SC", "Arial Unicode MS", "Arial"
            }, 22);
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            DemoUI.Initialize(_font);

            _ropeRoot = new GameObject("Rope Lab");
            _ropeRoot.transform.SetParent(transform, false);
            _rope = _ropeRoot.AddComponent<RopeLab>();
            _rope.Initialize(this);

            _particleRoot = new GameObject("Particle Lab");
            _particleRoot.transform.SetParent(transform, false);
            _particles = _particleRoot.AddComponent<ParticleLab>();
            _particles.Initialize(this);

            SetMode(startMode);

            foreach (string arg in System.Environment.GetCommandLineArgs())
            {
                if (arg == "-autocapture")
                {
                    gameObject.AddComponent<RuntimeCapture>();
                    break;
                }
            }
        }

        void SetupCamera()
        {
            MainCamera = Camera.main;
            if (MainCamera == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                MainCamera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            MainCamera.clearFlags = CameraClearFlags.SolidColor;
            MainCamera.backgroundColor = new Color(0.012f, 0.018f, 0.026f);
            MainCamera.nearClipPlane = 0.08f;
            MainCamera.farClipPlane = 220f;
            MainCamera.fieldOfView = 40f;
            MainCamera.allowMSAA = true;
            MainCamera.allowHDR = true;

            Orbit = MainCamera.GetComponent<OrbitCamera>();
            if (Orbit == null) Orbit = MainCamera.gameObject.AddComponent<OrbitCamera>();
            Orbit.Initialize(MainCamera, this);
        }

        void Update()
        {
            float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / dt, 1f - Mathf.Exp(-5f * dt));
            Fps = _fpsSmooth;

            if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.H))
            {
                _showHelp = !_showHelp;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _showHelp = false;
            }

            if (!_showHelp)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                    SetMode(DemoMode.Rope);
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                    SetMode(DemoMode.Particles);
                if (Input.GetKeyDown(KeyCode.R))
                    ResetCurrent();
                if (Input.GetKeyDown(KeyCode.Space))
                    TogglePause();
            }
        }

        public void SetMode(DemoMode mode)
        {
            CurrentMode = mode;
            if (_ropeRoot != null) _ropeRoot.SetActive(mode == DemoMode.Rope);
            if (_particleRoot != null) _particleRoot.SetActive(mode == DemoMode.Particles);

            if (Orbit != null)
            {
                if (mode == DemoMode.Rope)
                    Orbit.SetView(new Vector3(1.05f, 3.30f, 0f), -3f, 11f, 14.9f, 39f);
                else
                    Orbit.SetView(new Vector3(0f, 3.65f, 0f), -6f, 14f, 16.2f, 42f);
            }
        }

        public void ResetCurrent()
        {
            if (CurrentMode == DemoMode.Rope) _rope?.ResetRope();
            else _particles?.ResetSystem();
        }

        public void TogglePause()
        {
            Paused = !Paused;
        }

        public void SetPanelRects(Rect info, Rect controls)
        {
            InfoPanelRect = info;
            ControlPanelRect = controls;
        }

        public void SetHelpVisible(bool visible)
        {
            _showHelp = visible;
        }

        public bool IsPointerOverUI()
        {
            if (_showHelp) return true;
            if (Screen.width <= 0 || Screen.height <= 0) return false;
            Vector2 p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            return _topRect.Contains(p) || _hintRect.Contains(p) ||
                   InfoPanelRect.Contains(p) || ControlPanelRect.Contains(p);
        }

        public Vector3 PointerOnPlane(float z = 0f)
        {
            if (MainCamera == null) return Vector3.zero;
            Ray ray = MainCamera.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.back, new Vector3(0f, 0f, z));
            return plane.Raycast(ray, out float enter) ? ray.GetPoint(enter) : Vector3.zero;
        }

        public bool MouseInsideStage()
        {
            if (IsPointerOverUI()) return false;
            return Input.mousePosition.x > 0f && Input.mousePosition.y > 0f &&
                   Input.mousePosition.x < Screen.width && Input.mousePosition.y < Screen.height;
        }

        void OnGUI()
        {
            if (_font == null) return;
            if (Screen.height != _lastScreenHeight)
            {
                _lastScreenHeight = Screen.height;
                _uiScale = Mathf.Clamp(Screen.height / 1080f, 0.66f, 1.35f);
            }
            DemoUI.SetScale(_uiScale);

            DrawTopBar();

            if (CurrentMode == DemoMode.Rope) _rope.DrawGUI();
            else _particles.DrawGUI();

            DrawHintBar();
            if (_showHelp) DrawHelpOverlay();
        }

        void DrawTopBar()
        {
            float u = DemoUI.U;
            float h = Screen.height;
            float w = Screen.width;
            _topRect = new Rect(0f, 0f, w, 82f * u);

            DemoUI.Fill(_topRect, new Color(0.017f, 0.026f, 0.037f, 0.96f));
            DemoUI.Divider(new Rect(0f, _topRect.height - 1f * u, w, 1f * u),
                new Color(1f, 1f, 1f, 0.055f));

            Rect logo = new Rect(28f * u, 22f * u, 38f * u, 38f * u);
            DemoUI.Panel(logo, new Color(1f, 0.67f, 0.31f, 0.14f),
                new Color(1f, 0.67f, 0.31f, 0.5f));
            DemoUI.Label(logo, "CA", 14, DemoUI.Amber, TextAnchor.MiddleCenter, true);

            DemoUI.Label(new Rect(78f * u, 15f * u, 620f * u, 18f * u),
                "COMPUTER ANIMATION  /  UNITY LAB", 9, DemoUI.Faint);
            DemoUI.Label(new Rect(78f * u, 31f * u, 720f * u, 34f * u),
                "绳索与粒子系统 · 程序化动画实验", 22, DemoUI.Ink, TextAnchor.UpperLeft, true);

            float tabW = 168f * u;
            float tabH = 42f * u;
            float tabY = 20f * u;
            float right = w - 28f * u;
            Rect particleTab = new Rect(right - tabW, tabY, tabW, tabH);
            Rect ropeTab = new Rect(particleTab.x - tabW - 8f * u, tabY, tabW, tabH);
            if (DemoUI.Tab(ropeTab, "绳索模拟", "1", CurrentMode == DemoMode.Rope, DemoUI.Amber))
                SetMode(DemoMode.Rope);
            if (DemoUI.Tab(particleTab, "粒子系统", "2", CurrentMode == DemoMode.Particles, DemoUI.Cyan))
                SetMode(DemoMode.Particles);

            Color accent = CurrentMode == DemoMode.Rope ? DemoUI.Amber : DemoUI.Cyan;
            DemoUI.Label(new Rect(ropeTab.x - 128f * u, 22f * u, 112f * u, 18f * u),
                "LIVE SIMULATION", 8, DemoUI.Faint, TextAnchor.UpperRight);
            DemoUI.Label(new Rect(ropeTab.x - 128f * u, 38f * u, 112f * u, 24f * u),
                Mathf.RoundToInt(Fps) + " FPS", 15, accent, TextAnchor.UpperRight, true);

            if (Paused)
            {
                Rect pause = new Rect(w * 0.5f - 40f * u, 28f * u, 80f * u, 26f * u);
                DemoUI.Panel(pause, new Color(1f, 0.55f, 0.25f, 0.18f),
                    new Color(1f, 0.55f, 0.25f, 0.55f));
                DemoUI.Label(pause, "已暂停", 10, DemoUI.Amber, TextAnchor.MiddleCenter, true);
            }
        }

        void DrawHintBar()
        {
            float u = DemoUI.U;
            float w = Screen.width;
            float h = Screen.height;
            float width = Mathf.Min(1060f * u, w - 760f * u);
            width = Mathf.Max(width, 420f * u);
            _hintRect = new Rect((w - width) * 0.5f, h - 53f * u, width, 34f * u);
            DemoUI.Panel(_hintRect, new Color(0.02f, 0.03f, 0.042f, 0.82f),
                new Color(1f, 1f, 1f, 0.06f));

            string hints = CurrentMode == DemoMode.Rope
                ? "<color=#FFAE4D>左键</color> 抓取 / 拖拽    <color=#FFAE4D>Shift + 左键</color> 剪断    <color=#8EA3B8>右键拖拽</color> 旋转    <color=#8EA3B8>滚轮</color> 缩放    <color=#8EA3B8>R</color> 重置    <color=#8EA3B8>空格</color> 暂停    <color=#8EA3B8>H</color> 说明"
                : "<color=#5FDFFF>左键按住</color> 吸引粒子    <color=#8EA3B8>右键拖拽</color> 旋转    <color=#8EA3B8>滚轮</color> 缩放    <color=#8EA3B8>R</color> 重置    <color=#8EA3B8>空格</color> 暂停    <color=#8EA3B8>H</color> 说明";
            DemoUI.Label(_hintRect, hints, 11, new Color(0.72f, 0.79f, 0.85f),
                TextAnchor.MiddleCenter);
        }

        void DrawHelpOverlay()
        {
            float u = DemoUI.U;
            float w = Screen.width;
            float h = Screen.height;
            DemoUI.Fill(new Rect(0f, 0f, w, h), new Color(0.005f, 0.008f, 0.012f, 0.82f));

            float pw = Mathf.Min(980f * u, w - 60f * u);
            float ph = Mathf.Min(760f * u, h - 70f * u);
            Rect panel = new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);
            DemoUI.Panel(panel, new Color(0.035f, 0.052f, 0.072f, 0.98f),
                new Color(1f, 1f, 1f, 0.14f));

            float x = panel.x + 38f * u;
            float y = panel.y + 30f * u;
            DemoUI.Label(new Rect(x, y, pw - 76f * u, 16f * u),
                "ALGORITHM NOTES  /  实现说明", 9, DemoUI.Faint);
            y += 22f * u;
            DemoUI.Label(new Rect(x, y, pw - 76f * u, 38f * u),
                "两个程序，同一套物理动画思路", 25, DemoUI.Ink, TextAnchor.UpperLeft, true);
            y += 44f * u;
            DemoUI.Divider(new Rect(x, y, pw - 76f * u, 1f * u),
                new Color(1f, 1f, 1f, 0.09f));
            y += 18f * u;

            float colW = (pw - 76f * u - 34f * u) * 0.5f;
            float leftX = x;
            float rightX = x + colW + 34f * u;
            float textTop = y;

            DemoUI.Label(new Rect(leftX, textTop, colW, 20f * u),
                "01  绳索动力学", 14, DemoUI.Amber, TextAnchor.UpperLeft, true);
            string ropeText =
                "Verlet 积分以位置历史隐式表达速度：\n" +
                "<color=#8EA3B8>vₜ = (xₜ − xₜ₋₁)·d，xₜ₊₁ = xₜ + vₜ + a·Δt²</color>\n\n" +
                "每段绳索是一条距离约束，通过 Gauss–Seidel 式迭代把相邻节点拉回静止长度；固定步长与子步保证稳定性。节点具有不同逆质量：顶端固定，末端摆锤质量更大。\n\n" +
                "碰撞阶段把节点投影到地面，并根据隐式速度做阻尼反弹；鼠标抓取时把节点逆质量临时置零，释放时把鼠标速度写入位置历史，形成抛掷。\n\n" +
                "剪切通过停用指定段约束实现，网格生成器把连续段拆成带端盖的独立管段，因此断裂处有真实缺口。";
            DemoUI.Wrap(new Rect(leftX, textTop + 26f * u, colW, 300f * u),
                ropeText, 12, new Color(0.76f, 0.82f, 0.88f));

            DemoUI.Label(new Rect(rightX, textTop, colW, 20f * u),
                "02  自定义粒子系统", 14, DemoUI.Cyan, TextAnchor.UpperLeft, true);
            string particleText =
                "粒子存储为紧凑的结构数组，死亡粒子用尾部交换删除，避免每帧分配与 GC。每个粒子保存位置、速度、寿命、尺寸与颜色。\n\n" +
                "每帧按模式施加力场：重力、风、Perlin 湍流、涡旋切向/向心力，以及鼠标吸引场；随后用半隐式 Euler 积分并处理地面碰撞。\n\n" +
                "渲染阶段为每颗粒子生成面向相机的 billboard 四边形，按速度方向拉伸成光迹，写入动态网格的颜色与 UV；自定义 Additive Shader 绘制柔和光晕。\n\n" +
                "三种模式分别展示连续发射、定时爆炸和涡旋轨道，覆盖发射器、生命周期、力场与碰撞等典型粒子系统组成。";
            DemoUI.Wrap(new Rect(rightX, textTop + 26f * u, colW, 300f * u),
                particleText, 12, new Color(0.76f, 0.82f, 0.88f));

            y = panel.y + ph - 154f * u;
            DemoUI.Divider(new Rect(x, y, pw - 76f * u, 1f * u),
                new Color(1f, 1f, 1f, 0.09f));
            y += 16f * u;
            DemoUI.Label(new Rect(x, y, pw - 76f * u, 20f * u),
                "操作与验收", 12, DemoUI.Ink, TextAnchor.UpperLeft, true);
            DemoUI.Wrap(new Rect(x, y + 22f * u, pw - 76f * u, 74f * u),
                "1 / 2 切换绳索与粒子     R 重置     空格 暂停     H / Esc 关闭本页\n" +
                "绳索：左键拖拽节点，Shift + 左键在任意段剪断，观察下端与摆锤坠落、碰撞。\n" +
                "粒子：选择喷泉 / 烟花 / 漩涡，调整发射率、寿命、重力、风与湍流，左键按住产生吸引场。",
                11, new Color(0.67f, 0.75f, 0.83f));

            Rect close = new Rect(panel.x + pw - 168f * u, panel.y + 24f * u,
                132f * u, 34f * u);
            if (DemoUI.Button(close, "关闭  H", false, DemoUI.Ink, 12)) _showHelp = false;
        }
    }
}
