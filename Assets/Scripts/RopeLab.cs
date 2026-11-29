using UnityEngine;
using UnityEngine.Rendering;

namespace RopeParticleDemo
{
    /// <summary>
    /// Interactive Verlet / position-based rope. Implements distance constraints,
    /// fixed-step substepping, floor collision, wind, grabbing, cutting and a
    /// procedurally generated tube mesh.
    /// </summary>
    public class RopeLab : MonoBehaviour
    {
        DemoApp _app;
        Transform _root;
        Transform _bob;
        Transform _bobHalo;
        Transform _hoverMarker;
        Light _bobLight;
        Mesh _ropeMesh;
        MeshRenderer _ropeRenderer;
        Material _ropeMaterial;
        Material _markerMaterial;
        Material _markerCutMaterial;

        Vector3[] _positions;
        Vector3[] _previous;
        float[] _inverseMass;
        bool[] _links;
        int _nodeCount = 46;
        int _savedGrabMassIndex = -1;
        float _savedInverseMass;
        int _grabbed = -1;
        int _hover = -1;
        int _cutCount;
        float _accumulator;
        float _simTime;
        float _maxStretch;
        float _totalEnergy;
        Vector3 _grabTarget;
        Vector3 _lastGrabTarget;
        Vector3 _cutPoint;
        bool _hoveringCut;

        // Exposed parameters (also edited by the overlay).
        public int segments = 46;
        public float gravity = 9.81f;
        public float windStrength = 2.2f;
        public int iterations = 14;
        public float stiffness = 0.94f;

        const float FixedStep = 1f / 120f;
        const float RopeLength = 5.8f;
        readonly Vector3 _anchor = new Vector3(0f, 6.45f, 0f);
        const float BobRadius = 0.29f;

        public void Initialize(DemoApp app)
        {
            _app = app;
            BuildStage();
            ResetRope();
        }

        void BuildStage()
        {
            _root = new GameObject("Rope Stage").transform;
            _root.SetParent(transform, false);

            Material metal = DemoMaterials.Lit("RopeFrameMetal",
                new Color(0.145f, 0.180f, 0.220f), 0.80f, 0.66f);
            Material dark = DemoMaterials.Lit("RopeFrameDark",
                new Color(0.050f, 0.066f, 0.084f), 0.65f, 0.48f);
            Material accent = DemoMaterials.Emissive("RopeAnchorGlow",
                new Color(1f, 0.55f, 0.20f), 2.8f);

            for (int s = -1; s <= 1; s += 2)
            {
                var post = CreateCylinder(_root, "Frame Post",
                    new Vector3(s * 4.35f, 3.5f, 0f),
                    new Vector3(0.16f, 3.5f, 0.16f), metal);
                post.transform.localRotation = Quaternion.identity;

                CreateCylinder(_root, "Post Base",
                    new Vector3(s * 4.35f, 0.09f, 0f),
                    new Vector3(0.5f, 0.09f, 0.5f), dark);
            }

            var beam = CreateCylinder(_root, "Frame Beam",
                new Vector3(0f, 7.02f, 0f),
                new Vector3(0.14f, 4.42f, 0.14f), metal);
            beam.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            for (int s = -1; s <= 1; s += 2)
            {
                var brace = CreateCylinder(_root, "Beam Brace",
                    new Vector3(s * 2.2f, 6.87f, 0f),
                    new Vector3(0.055f, 2.2f, 0.055f), dark);
                brace.transform.localRotation = Quaternion.Euler(0f, 0f, s * 12f);
            }

            CreateCylinder(_root, "Anchor Mount",
                _anchor + new Vector3(0f, 0.12f, 0f),
                new Vector3(0.13f, 0.13f, 0.13f), metal);
            var anchorGlow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            anchorGlow.name = "Anchor Glow";
            anchorGlow.transform.SetParent(_root, false);
            anchorGlow.transform.position = _anchor;
            anchorGlow.transform.localScale = Vector3.one * 0.14f;
            anchorGlow.GetComponent<MeshRenderer>().sharedMaterial = accent;
            Destroy(anchorGlow.GetComponent<Collider>());

            var ropeGo = new GameObject("Rope Mesh");
            ropeGo.transform.SetParent(_root, false);
            var filter = ropeGo.AddComponent<MeshFilter>();
            _ropeMesh = new Mesh { name = "Procedural Rope" };
            _ropeMesh.MarkDynamic();
            filter.sharedMesh = _ropeMesh;
            _ropeRenderer = ropeGo.AddComponent<MeshRenderer>();
            _ropeMaterial = DemoMaterials.Textured("RopeMaterial", Color.white,
                DemoMaterials.BraidedRopeTexture(), 0.08f, 0.50f);
            _ropeMaterial.EnableKeyword("_EMISSION");
            _ropeMaterial.SetColor("_EmissionColor", new Color(0.16f, 0.06f, 0.012f));
            _ropeRenderer.sharedMaterial = _ropeMaterial;
            _ropeRenderer.shadowCastingMode = ShadowCastingMode.On;
            _ropeRenderer.receiveShadows = true;

            var bobGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bobGo.name = "Pendulum Bob";
            bobGo.transform.SetParent(_root, false);
            bobGo.transform.localScale = Vector3.one * (BobRadius * 2f);
            Destroy(bobGo.GetComponent<Collider>());
            var bobRenderer = bobGo.GetComponent<MeshRenderer>();
            var bobMat = DemoMaterials.Lit("BobMetal",
                new Color(0.48f, 0.28f, 0.11f), 0.86f, 0.82f);
            bobMat.EnableKeyword("_EMISSION");
            bobMat.SetColor("_EmissionColor", new Color(0.42f, 0.14f, 0.035f));
            bobRenderer.sharedMaterial = bobMat;
            bobRenderer.shadowCastingMode = ShadowCastingMode.On;
            _bob = bobGo.transform;

            var haloGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            haloGo.name = "Bob Halo";
            haloGo.transform.SetParent(_root, false);
            haloGo.transform.localScale = Vector3.one * 2.1f;
            Destroy(haloGo.GetComponent<Collider>());
            var haloRenderer = haloGo.GetComponent<MeshRenderer>();
            haloRenderer.sharedMaterial = DemoMaterials.Particle("BobHalo",
                new Color(1f, 0.46f, 0.15f, 0.55f));
            haloRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _bobHalo = haloGo.transform;

            var bobGlow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bobGlow.name = "Bob Glow";
            bobGlow.transform.SetParent(_bob, false);
            bobGlow.transform.localScale = Vector3.one * 0.82f;
            Destroy(bobGlow.GetComponent<Collider>());
            var glowRenderer = bobGlow.GetComponent<MeshRenderer>();
            glowRenderer.sharedMaterial = DemoMaterials.Emissive("BobGlow",
                new Color(1f, 0.48f, 0.14f), 2.2f);
            glowRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var lightGo = new GameObject("Bob Light");
            lightGo.transform.SetParent(_bob, false);
            _bobLight = lightGo.AddComponent<Light>();
            _bobLight.type = LightType.Point;
            _bobLight.color = new Color(1f, 0.52f, 0.19f);
            _bobLight.range = 4.8f;
            _bobLight.intensity = 1.4f;
            _bobLight.shadows = LightShadows.None;

            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "Hover Marker";
            marker.transform.SetParent(_root, false);
            marker.transform.localScale = Vector3.one * 0.19f;
            Destroy(marker.GetComponent<Collider>());
            _markerMaterial = DemoMaterials.Emissive("HoverMarker",
                new Color(0.35f, 0.9f, 1f), 3f);
            _markerCutMaterial = DemoMaterials.Emissive("CutMarker",
                new Color(1f, 0.25f, 0.2f), 3f);
            _hoverMarker = marker.transform;
            _hoverMarker.gameObject.SetActive(false);
        }

        static GameObject CreateCylinder(Transform parent, string name, Vector3 pos,
            Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            Destroy(go.GetComponent<Collider>());
            return go;
        }

        public void ResetRope()
        {
            if (_app == null) return;
            segments = Mathf.Clamp(segments, 16, 72);
            _nodeCount = segments;
            _positions = new Vector3[_nodeCount];
            _previous = new Vector3[_nodeCount];
            _inverseMass = new float[_nodeCount];
            _links = new bool[_nodeCount - 1];
            _accumulator = 0f;
            _cutCount = 0;
            _grabbed = -1;
            _hover = -1;
            _savedGrabMassIndex = -1;
            _simTime = 0f;

            float angle = 35f * Mathf.Deg2Rad;
            for (int i = 0; i < _nodeCount; i++)
            {
                float t = i / (float)(_nodeCount - 1);
                Vector3 p = _anchor + new Vector3(
                    Mathf.Sin(angle) * RopeLength * t,
                    -Mathf.Cos(angle) * RopeLength * t,
                    Mathf.Sin(t * Mathf.PI) * 0.06f);
                _positions[i] = p;
                _previous[i] = p;
                _inverseMass[i] = 1f / 0.08f;
            }
            _inverseMass[0] = 0f;
            _inverseMass[_nodeCount - 1] = 1f / 4.5f;
            for (int i = 0; i < _links.Length; i++) _links[i] = true;

            UpdateVisuals();
        }

        void Update()
        {
            if (_app == null) return;

            HandlePointer();
            if (!_app.Paused)
            {
                _accumulator += Mathf.Min(Time.deltaTime, 0.05f);
                int guard = 0;
                while (_accumulator >= FixedStep && guard < 6)
                {
                    Simulate(FixedStep);
                    _accumulator -= FixedStep;
                    guard++;
                }
            }
            else
            {
                _accumulator = 0f;
            }

            UpdateHover();
            UpdateVisuals();
        }

        void Simulate(float dt)
        {
            _simTime += dt;
            Vector3 gravityVec = Vector3.down * gravity;
            float gust = 0.65f + 0.35f * Mathf.Sin(_simTime * 0.83f) +
                         0.22f * Mathf.Sin(_simTime * 2.31f + 1.7f);
            Vector3 windBase = new Vector3(windStrength * gust, 0f,
                windStrength * 0.28f * Mathf.Sin(_simTime * 1.37f));

            for (int i = 0; i < _nodeCount; i++)
            {
                if (_inverseMass[i] <= 0f || i == _grabbed) continue;
                Vector3 velocity = (_positions[i] - _previous[i]) * 0.9985f;
                _previous[i] = _positions[i];

                float phase = i * 0.41f;
                Vector3 localWind = windBase * (0.65f + 0.35f * Mathf.Sin(phase + _simTime * 1.9f));
                Vector3 acceleration = gravityVec + localWind;
                _positions[i] += velocity + acceleration * dt * dt;
            }

            if (_grabbed >= 0)
            {
                _positions[_grabbed] = _grabTarget;
                _previous[_grabbed] = _grabTarget;
            }

            float restLength = RopeLength / (_nodeCount - 1);
            for (int iter = 0; iter < iterations; iter++)
            {
                for (int i = 0; i < _links.Length; i++)
                {
                    if (!_links[i]) continue;
                    int a = i;
                    int b = i + 1;
                    Vector3 delta = _positions[b] - _positions[a];
                    float length = delta.magnitude;
                    if (length < 1e-6f) continue;
                    float error = (length - restLength) / length;
                    float wSum = _inverseMass[a] + _inverseMass[b];
                    if (wSum < 1e-7f) continue;
                    Vector3 correction = delta * (error * stiffness);
                    _positions[a] += correction * (_inverseMass[a] / wSum);
                    _positions[b] -= correction * (_inverseMass[b] / wSum);
                }

                _positions[0] = _anchor;
                _previous[0] = _anchor;
                if (_grabbed >= 0) _positions[_grabbed] = _grabTarget;
            }

            ResolveCollisions();

            _maxStretch = 0f;
            float stretchSum = 0f;
            int activeSegments = 0;
            for (int i = 0; i < _links.Length; i++)
            {
                if (!_links[i]) continue;
                float len = Vector3.Distance(_positions[i], _positions[i + 1]);
                float stretch = Mathf.Abs(len - restLength) / restLength;
                stretchSum += stretch;
                activeSegments++;
                if (stretch > _maxStretch) _maxStretch = stretch;
            }
            _maxStretch = activeSegments > 0 ? _maxStretch * 100f : 0f;
            _totalEnergy = 0f;
            for (int i = 1; i < _nodeCount; i++)
            {
                Vector3 v = (_positions[i] - _previous[i]) / dt;
                float mass = _inverseMass[i] > 0f ? 1f / _inverseMass[i] : 0f;
                _totalEnergy += 0.5f * mass * v.sqrMagnitude;
            }
        }

        void ResolveCollisions()
        {
            for (int i = 0; i < _nodeCount; i++)
            {
                if (_inverseMass[i] <= 0f) continue;
                float radius = i == _nodeCount - 1 ? BobRadius : 0.055f;
                Vector3 velocity = _positions[i] - _previous[i];

                if (_positions[i].y < radius)
                {
                    _positions[i].y = radius;
                    if (velocity.y < 0f)
                    {
                        velocity.y = -velocity.y * (i == _nodeCount - 1 ? 0.14f : 0.24f);
                        velocity.x *= 0.78f;
                        velocity.z *= 0.78f;
                        _previous[i] = _positions[i] - velocity;
                    }
                }

                if (_positions[i].x < -8.5f) _positions[i].x = -8.5f;
                if (_positions[i].x > 8.5f) _positions[i].x = 8.5f;
                if (_positions[i].z < -5f) _positions[i].z = -5f;
                if (_positions[i].z > 5f) _positions[i].z = 5f;
            }
        }

        void HandlePointer()
        {
            if (_app == null || _positions == null) return;

            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetMouseButtonDown(0) && _app.MouseInsideStage())
            {
                if (shift)
                {
                    CutNearest();
                }
                else
                {
                    TryGrab();
                }
            }

            if (_grabbed >= 0)
            {
                if (Input.GetMouseButton(0) && _app.MouseInsideStage())
                {
                    _lastGrabTarget = _grabTarget;
                    _grabTarget = _app.PointerOnPlane(0f);
                }

                if (Input.GetMouseButtonUp(0))
                {
                    Vector3 velocity = (_grabTarget - _lastGrabTarget) /
                                       Mathf.Max(1e-4f, Time.deltaTime);
                    velocity = Vector3.ClampMagnitude(velocity, 20f);
                    if (_savedGrabMassIndex >= 0 && _savedGrabMassIndex < _inverseMass.Length)
                        _inverseMass[_savedGrabMassIndex] = _savedInverseMass;
                    _previous[_grabbed] = _positions[_grabbed] - velocity * FixedStep;
                    _grabbed = -1;
                    _savedGrabMassIndex = -1;
                }
            }
        }

        void TryGrab()
        {
            Vector3 cursor = _app.PointerOnPlane(0f);
            float best = 42f * DemoUI.U;
            int bestIndex = -1;
            for (int i = 1; i < _nodeCount; i++)
            {
                Vector3 screen = _app.MainCamera.WorldToScreenPoint(_positions[i]);
                if (screen.z <= 0f) continue;
                float d = Vector2.Distance(new Vector2(screen.x, screen.y), Input.mousePosition);
                if (d < best)
                {
                    best = d;
                    bestIndex = i;
                }
            }
            if (bestIndex < 0) return;

            _grabbed = bestIndex;
            _savedGrabMassIndex = bestIndex;
            _savedInverseMass = _inverseMass[bestIndex];
            _inverseMass[bestIndex] = 0f;
            _grabTarget = cursor;
            _lastGrabTarget = cursor;
            _positions[bestIndex] = cursor;
        }

        void CutNearest()
        {
            Vector3 cursor = _app.PointerOnPlane(0f);
            int bestSegment = -1;
            float bestDistance = 0.5f;
            Vector3 bestPoint = Vector3.zero;

            for (int i = 0; i < _links.Length; i++)
            {
                if (!_links[i]) continue;
                Vector3 a = _positions[i];
                Vector3 b = _positions[i + 1];
                Vector3 ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(cursor - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                Vector3 p = a + ab * t;
                float d = Vector3.Distance(cursor, p);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    bestSegment = i;
                    bestPoint = p;
                }
            }

            if (bestSegment < 0) return;
            _links[bestSegment] = false;
            _cutCount++;
            _cutPoint = bestPoint;
            if (_grabbed == bestSegment || _grabbed == bestSegment + 1)
            {
                if (_savedGrabMassIndex >= 0)
                    _inverseMass[_savedGrabMassIndex] = _savedInverseMass;
                _grabbed = -1;
                _savedGrabMassIndex = -1;
            }
        }

        /// <summary>Cuts a link at a normalized position along the rope (0 = top, 1 = bob).</summary>
        public void CutAtFraction(float fraction)
        {
            if (_links == null || _links.Length == 0) return;
            int index = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(fraction) *
                (_links.Length - 1)), 0, _links.Length - 1);
            if (!_links[index]) return;
            _links[index] = false;
            _cutCount++;
            _cutPoint = (_positions[index] + _positions[index + 1]) * 0.5f;
            if (_grabbed == index || _grabbed == index + 1)
            {
                if (_savedGrabMassIndex >= 0)
                    _inverseMass[_savedGrabMassIndex] = _savedInverseMass;
                _grabbed = -1;
                _savedGrabMassIndex = -1;
            }
        }

        void UpdateHover()
        {
            _hoveringCut = false;
            _hover = -1;
            if (_app == null || _positions == null || _app.IsPointerOverUI())
            {
                if (_hoverMarker != null) _hoverMarker.gameObject.SetActive(false);
                return;
            }

            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Vector3 cursor = _app.PointerOnPlane(0f);

            if (shift)
            {
                int bestSegment = -1;
                float bestDistance = 0.5f;
                Vector3 bestPoint = Vector3.zero;
                for (int i = 0; i < _links.Length; i++)
                {
                    if (!_links[i]) continue;
                    Vector3 a = _positions[i];
                    Vector3 b = _positions[i + 1];
                    Vector3 ab = b - a;
                    float t = Mathf.Clamp01(Vector3.Dot(cursor - a, ab) /
                                             Mathf.Max(1e-5f, ab.sqrMagnitude));
                    Vector3 p = a + ab * t;
                    float d = Vector3.Distance(cursor, p);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        bestSegment = i;
                        bestPoint = p;
                    }
                }
                if (bestSegment >= 0)
                {
                    _hoveringCut = true;
                    _hoverMarker.position = bestPoint;
                    _hoverMarker.localScale = Vector3.one * 0.23f;
                    _hoverMarker.GetComponent<MeshRenderer>().sharedMaterial = _markerCutMaterial;
                    _hoverMarker.gameObject.SetActive(true);
                    return;
                }
            }

            float threshold = 36f * DemoUI.U;
            int bestNode = -1;
            float bestScreen = threshold;
            for (int i = 1; i < _nodeCount; i++)
            {
                Vector3 screen = _app.MainCamera.WorldToScreenPoint(_positions[i]);
                if (screen.z <= 0f) continue;
                float d = Vector2.Distance(new Vector2(screen.x, screen.y), Input.mousePosition);
                if (d < bestScreen)
                {
                    bestScreen = d;
                    bestNode = i;
                }
            }
            if (bestNode >= 0)
            {
                _hover = bestNode;
                _hoverMarker.position = _positions[bestNode];
                _hoverMarker.localScale = Vector3.one * 0.19f;
                _hoverMarker.GetComponent<MeshRenderer>().sharedMaterial = _markerMaterial;
                _hoverMarker.gameObject.SetActive(true);
            }
            else
            {
                _hoverMarker.gameObject.SetActive(false);
            }
        }

        void UpdateVisuals()
        {
            if (_ropeMesh == null || _positions == null) return;
            RopeMeshBuilder.Build(_ropeMesh, _positions, _links, 0.068f, 0.090f, 8);
            if (_bob != null)
            {
                _bob.position = _positions[_nodeCount - 1];
                if (_bobHalo != null)
                {
                    _bobHalo.position = _bob.position + Vector3.back * 0.06f;
                    if (_app != null && _app.MainCamera != null)
                        _bobHalo.rotation = Quaternion.LookRotation(
                            _bobHalo.position - _app.MainCamera.transform.position);
                }
                if (_bobLight != null)
                {
                    float pulse = 0.86f + 0.14f * Mathf.Sin(Time.time * 3.2f);
                    _bobLight.intensity = 1.65f * pulse;
                }
            }
        }

        public void DrawGUI()
        {
            float u = DemoUI.U;
            float w = Screen.width;
            float leftW = 330f * u;
            float rightW = 330f * u;
            Rect left = new Rect(26f * u, 106f * u, leftW, 512f * u);
            Rect right = new Rect(w - 26f * u - rightW, 106f * u, rightW, 568f * u);
            _app.SetPanelRects(left, right);

            DrawInfoPanel(left);
            DrawControlPanel(right);
        }

        void DrawInfoPanel(Rect panel)
        {
            float u = DemoUI.U;
            DemoUI.Panel(panel, DemoUI.PanelFill, DemoUI.PanelBorder);
            float x = panel.x + 24f * u;
            float y = panel.y + 20f * u;
            float cw = panel.width - 48f * u;

            DemoUI.Label(new Rect(x, y, cw, 15f * u), "DEMO 01  /  ROPE DYNAMICS", 9,
                DemoUI.Amber, TextAnchor.UpperLeft, true);
            y += 20f * u;
            DemoUI.Label(new Rect(x, y, cw, 34f * u), "Verlet 绳索模拟", 25,
                DemoUI.Ink, TextAnchor.UpperLeft, true);
            y += 40f * u;
            DemoUI.Wrap(new Rect(x, y, cw, 48f * u),
                "基于位置约束的柔体绳索：摆动、抓取、风场扰动与可剪断的实时动力学。",
                12, new Color(0.67f, 0.75f, 0.82f));
            y += 52f * u;

            DemoUI.Divider(new Rect(x, y, cw, 1f * u), new Color(1f, 1f, 1f, 0.08f));
            y += 14f * u;
            DemoUI.Label(new Rect(x, y, cw, 16f * u), "算法管线", 10, DemoUI.Faint);
            y += 22f * u;
            string[] steps =
            {
                "01   Verlet 积分 + 固定子步",
                "02   Gauss–Seidel 距离约束",
                "03   地面投影 · 阻尼反弹",
                "04   抓取 / 剪切 / 风场"
            };
            for (int i = 0; i < steps.Length; i++)
            {
                DemoUI.Dot(new Rect(x, y + 6f * u, 5f * u, 5f * u),
                    i == 0 ? DemoUI.Amber : new Color(0.43f, 0.57f, 0.68f));
                DemoUI.Label(new Rect(x + 14f * u, y, cw - 14f * u, 20f * u),
                    steps[i], 12, new Color(0.78f, 0.84f, 0.9f));
                y += 25f * u;
            }

            y += 4f * u;
            DemoUI.Divider(new Rect(x, y, cw, 1f * u), new Color(1f, 1f, 1f, 0.08f));
            y += 14f * u;
            DemoUI.Label(new Rect(x, y, cw, 16f * u), "实时状态", 10, DemoUI.Faint);
            y += 22f * u;

            float statW = cw * 0.5f;
            DemoUI.Stat(new Rect(x, y, statW, 40f * u), "节点 / 段数",
                _nodeCount + " / " + (_nodeCount - 1), DemoUI.Ink);
            DemoUI.Stat(new Rect(x + statW, y, statW, 40f * u), "最大拉伸",
                _maxStretch.ToString("F2") + " %", _maxStretch > 8f ? DemoUI.Rose : DemoUI.Cyan);
            y += 48f * u;
            DemoUI.Stat(new Rect(x, y, statW, 40f * u), "约束迭代",
                iterations + " × " + Mathf.RoundToInt(1f / FixedStep / 60f), DemoUI.Ink);
            string state = _grabbed >= 0 ? "抓取中" : (_cutCount > 0 ? "已断裂" : "自由摆动");
            Color stateColor = _grabbed >= 0 ? DemoUI.Cyan :
                (_cutCount > 0 ? DemoUI.Rose : DemoUI.Amber);
            DemoUI.Stat(new Rect(x + statW, y, statW, 40f * u), "状态", state, stateColor);

            Rect tip = new Rect(x, panel.y + panel.height - 70f * u, cw, 52f * u);
            DemoUI.Panel(tip, new Color(1f, 0.67f, 0.31f, 0.075f),
                new Color(1f, 0.67f, 0.31f, 0.2f));
            string tipText = _hoveringCut
                ? "红色标记：点击即可剪断此段绳索"
                : "按住 Shift 悬停可预览剪切位置；拖拽摆锤可体验约束传播。";
            DemoUI.Wrap(new Rect(tip.x + 12f * u, tip.y + 9f * u, tip.width - 24f * u,
                tip.height - 16f * u), tipText, 10,
                _hoveringCut ? new Color(1f, 0.67f, 0.56f) : new Color(0.76f, 0.68f, 0.58f));
        }

        void DrawControlPanel(Rect panel)
        {
            float u = DemoUI.U;
            DemoUI.Panel(panel, DemoUI.PanelFill, DemoUI.PanelBorder);
            float x = panel.x + 24f * u;
            float y = panel.y + 20f * u;
            float cw = panel.width - 48f * u;

            DemoUI.Label(new Rect(x, y, cw, 26f * u), "交互参数", 18, DemoUI.Ink,
                TextAnchor.UpperLeft, true);
            DemoUI.Label(new Rect(x, y, cw, 19f * u), "PHYSICS CONTROLS", 8,
                DemoUI.Faint, TextAnchor.UpperRight);
            y += 38f * u;

            float oldSegments = segments;
            gravity = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "重力",
                gravity, 0f, 20f, gravity.ToString("F1") + " m/s²", DemoUI.Amber, "rope_g");
            y += 54f * u;
            windStrength = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "风场强度",
                windStrength, 0f, 14f, windStrength.ToString("F1"), DemoUI.Amber, "rope_wind");
            y += 54f * u;
            float iterationFloat = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "约束迭代",
                iterations, 2f, 28f, iterations.ToString(), DemoUI.Cyan, "rope_iter");
            int newIterations = Mathf.RoundToInt(iterationFloat);
            if (newIterations != iterations) iterations = newIterations;
            y += 54f * u;
            stiffness = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "约束刚度",
                stiffness, 0.25f, 1f, stiffness.ToString("F2"), DemoUI.Cyan, "rope_stiff");
            y += 54f * u;
            float segFloat = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "绳索段数",
                segments, 16f, 72f, segments.ToString(), DemoUI.Violet, "rope_seg");
            int newSegments = Mathf.RoundToInt(segFloat);
            if (newSegments != segments)
            {
                segments = newSegments;
                ResetRope();
            }
            y += 62f * u;

            DemoUI.Divider(new Rect(x, y, cw, 1f * u), new Color(1f, 1f, 1f, 0.08f));
            y += 16f * u;

            float bw = (cw - 10f * u) * 0.5f;
            if (DemoUI.Button(new Rect(x, y, bw, 40f * u), "重置  R", false,
                DemoUI.Amber, 12))
                ResetRope();
            if (DemoUI.Button(new Rect(x + bw + 10f * u, y, bw, 40f * u),
                _app.Paused ? "继续  Space" : "暂停  Space", _app.Paused,
                DemoUI.Amber, 12))
                _app.TogglePause();
            y += 54f * u;

            DemoUI.Label(new Rect(x, y, cw, 18f * u),
                "切割段数  " + _cutCount + "    ·    当前模型质量比 4.5 : 0.08", 10,
                DemoUI.Faint);
            y += 24f * u;
            DemoUI.Wrap(new Rect(x, y, cw, 50f * u),
                "提示：剪断后两段仍独立参与约束求解；末端摆锤会拖着下半段坠落并在地面堆积。",
                10, new Color(0.55f, 0.64f, 0.73f));
        }
    }
}
