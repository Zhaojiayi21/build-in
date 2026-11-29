using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RopeParticleDemo
{
    public enum ParticleMode
    {
        Fountain,
        Fireworks,
        Vortex
    }

    /// <summary>
    /// CPU particle system with a compact particle pool, lifetime management,
    /// force fields, floor collision and a dynamic camera-facing billboard mesh.
    /// Three emitters demonstrate continuous, burst and vortex motion.
    /// </summary>
    public class ParticleLab : MonoBehaviour
    {
        const int Capacity = 6000;

        struct Particle
        {
            public Vector3 position;
            public Vector3 velocity;
            public Color color;
            public float age;
            public float life;
            public float size;
            public float rotation;
            public float spin;
            public float seed;
            public float drag;
        }

        DemoApp _app;
        Transform _stage;
        Transform _emitterRing;
        Transform _attractorRing;
        LineRenderer _ringLine;
        LineRenderer _attractorLine;
        Mesh _mesh;
        MeshRenderer _meshRenderer;
        Light _emitterLight;
        Light _burstLight;
        Material _ringMaterial;
        Material _emitterDiscMat;
        Color _accent = DemoUI.Cyan;

        Particle[] _particles = new Particle[Capacity];
        int _count;
        long _totalEmitted;
        ParticleMode _mode = ParticleMode.Fountain;
        float _time;
        float _emitAccumulator;
        float _burstTimer = 0.2f;
        float _warmupTime;
        bool _attracting;
        Vector3 _attractorPoint;

        // Exposed parameters.
        public float emissionRate = 340f;
        public float lifetime = 3.2f;
        public float gravity = 9.81f;
        public float wind;
        public float turbulence = 1.1f;
        public float particleSize = 1f;
        public float bounce = 0.35f;

        readonly List<Vector3> _vertices = new List<Vector3>(Capacity * 4);
        readonly List<Color> _colors = new List<Color>(Capacity * 4);
        readonly List<Vector2> _uvs = new List<Vector2>(Capacity * 4);
        readonly List<int> _triangles = new List<int>(Capacity * 6);

        static readonly Color[] FountainColors =
        {
            new Color(0.45f, 0.86f, 1f),
            new Color(0.66f, 0.48f, 1f),
            new Color(1f, 0.76f, 0.36f),
            new Color(1f, 0.42f, 0.60f),
            new Color(0.82f, 0.96f, 1f)
        };

        static readonly Color[] VortexColors =
        {
            new Color(0.28f, 0.92f, 1f),
            new Color(0.55f, 0.55f, 1f),
            new Color(0.95f, 0.35f, 0.75f),
            new Color(0.65f, 0.95f, 1f)
        };

        public ParticleMode Mode => _mode;
        public Color Accent => _accent;
        public int AliveCount => _count;
        public long TotalEmitted => _totalEmitted;

        public void Initialize(DemoApp app)
        {
            _app = app;
            BuildStage();
            ApplyModeDefaults(_mode, true);
            ResetSystem();
        }

        void BuildStage()
        {
            _stage = new GameObject("Particle Stage").transform;
            _stage.SetParent(transform, false);

            Material body = DemoMaterials.Lit("EmitterBody",
                new Color(0.045f, 0.062f, 0.082f), 0.82f, 0.62f);
            Material ringDark = DemoMaterials.Lit("EmitterRing",
                new Color(0.09f, 0.13f, 0.16f), 0.75f, 0.55f);

            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.name = "Emitter Base";
            baseGo.transform.SetParent(_stage, false);
            baseGo.transform.position = new Vector3(0f, 0.11f, 0f);
            baseGo.transform.localScale = new Vector3(1.25f, 0.11f, 1.25f);
            Destroy(baseGo.GetComponent<Collider>());
            baseGo.GetComponent<MeshRenderer>().sharedMaterial = body;

            var plateGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plateGo.name = "Emitter Plate";
            plateGo.transform.SetParent(_stage, false);
            plateGo.transform.position = new Vector3(0f, 0.24f, 0f);
            plateGo.transform.localScale = new Vector3(1.06f, 0.025f, 1.06f);
            Destroy(plateGo.GetComponent<Collider>());
            _emitterDiscMat = DemoMaterials.Emissive("EmitterPlateGlow",
                _accent, 1.4f);
            plateGo.GetComponent<MeshRenderer>().sharedMaterial = _emitterDiscMat;

            var collarGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collarGo.name = "Emitter Collar";
            collarGo.transform.SetParent(_stage, false);
            collarGo.transform.position = new Vector3(0f, 0.36f, 0f);
            collarGo.transform.localScale = new Vector3(0.62f, 0.08f, 0.62f);
            Destroy(collarGo.GetComponent<Collider>());
            collarGo.GetComponent<MeshRenderer>().sharedMaterial = ringDark;

            _ringMaterial = DemoMaterials.Line("Emitter Ring Material", _accent);
            var ringGo = new GameObject("Emitter Ring");
            ringGo.transform.SetParent(_stage, false);
            ringGo.transform.position = new Vector3(0f, 0.265f, 0f);
            ringGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _ringLine = ringGo.AddComponent<LineRenderer>();
            _ringLine.loop = true;
            _ringLine.useWorldSpace = false;
            _ringLine.positionCount = 72;
            _ringLine.startWidth = 0.026f;
            _ringLine.endWidth = 0.026f;
            _ringLine.startColor = _accent;
            _ringLine.endColor = new Color(_accent.r, _accent.g, _accent.b, 0.2f);
            _ringLine.numCapVertices = 0;
            _ringLine.alignment = LineAlignment.TransformZ;
            _ringLine.material = _ringMaterial;
            _ringLine.shadowCastingMode = ShadowCastingMode.Off;
            _ringLine.receiveShadows = false;
            for (int i = 0; i < _ringLine.positionCount; i++)
            {
                float a = i / (float)_ringLine.positionCount * Mathf.PI * 2f;
                _ringLine.SetPosition(i, new Vector3(Mathf.Cos(a) * 1.25f,
                    Mathf.Sin(a) * 1.25f, 0f));
            }
            _emitterRing = ringGo.transform;

            var lightGo = new GameObject("Emitter Light");
            lightGo.transform.SetParent(_stage, false);
            lightGo.transform.position = new Vector3(0f, 1.1f, 0f);
            _emitterLight = lightGo.AddComponent<Light>();
            _emitterLight.type = LightType.Point;
            _emitterLight.range = 5.5f;
            _emitterLight.intensity = 1.8f;
            _emitterLight.color = _accent;
            _emitterLight.shadows = LightShadows.None;

            var burstGo = new GameObject("Burst Light");
            burstGo.transform.SetParent(_stage, false);
            _burstLight = burstGo.AddComponent<Light>();
            _burstLight.type = LightType.Point;
            _burstLight.range = 12f;
            _burstLight.intensity = 0f;
            _burstLight.shadows = LightShadows.None;

            // Cursor force-field ring.
            var attractorGo = new GameObject("Attractor Ring");
            attractorGo.transform.SetParent(_stage, false);
            _attractorLine = attractorGo.AddComponent<LineRenderer>();
            _attractorLine.loop = true;
            _attractorLine.useWorldSpace = false;
            _attractorLine.positionCount = 64;
            _attractorLine.startWidth = 0.020f;
            _attractorLine.endWidth = 0.020f;
            _attractorLine.startColor = new Color(0.35f, 0.88f, 1f, 0.5f);
            _attractorLine.endColor = new Color(0.35f, 0.88f, 1f, 0.05f);
            _attractorLine.numCapVertices = 0;
            _attractorLine.alignment = LineAlignment.View;
            _attractorLine.material = DemoMaterials.Line("Attractor Mat",
                new Color(0.35f, 0.88f, 1f, 0.45f));
            _attractorLine.shadowCastingMode = ShadowCastingMode.Off;
            _attractorLine.receiveShadows = false;
            for (int i = 0; i < _attractorLine.positionCount; i++)
            {
                float a = i / (float)_attractorLine.positionCount * Mathf.PI * 2f;
                _attractorLine.SetPosition(i, new Vector3(Mathf.Cos(a) * 4f,
                    Mathf.Sin(a) * 4f, 0f));
            }
            _attractorRing = attractorGo.transform;
            _attractorRing.gameObject.SetActive(false);

            var meshGo = new GameObject("Particle Billboard Mesh");
            meshGo.transform.SetParent(_stage, false);
            var filter = meshGo.AddComponent<MeshFilter>();
            _mesh = new Mesh { name = "ParticleBillboards" };
            _mesh.MarkDynamic();
            _mesh.indexFormat = IndexFormat.UInt32;
            filter.sharedMesh = _mesh;
            _meshRenderer = meshGo.AddComponent<MeshRenderer>();
            _meshRenderer.sharedMaterial = DemoMaterials.Particle("ParticleMaterial",
                Color.white);
            _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
            _meshRenderer.sortingOrder = 10;
        }

        public void ResetSystem()
        {
            _count = 0;
            _totalEmitted = 0;
            _emitAccumulator = 0f;
            _time = 0f;
            _burstTimer = 0.18f;
            _attracting = false;
            if (_burstLight != null) _burstLight.intensity = 0f;
            if (_attractorRing != null) _attractorRing.gameObject.SetActive(false);

            if (_mode != ParticleMode.Fireworks)
                Warmup(1.8f);
            BuildMesh();
        }

        public void SetMode(ParticleMode mode)
        {
            if (_mode == mode) return;
            _mode = mode;
            ApplyModeDefaults(mode, true);
            ResetSystem();
        }

        void ApplyModeDefaults(ParticleMode mode, bool updateFields)
        {
            _accent = mode == ParticleMode.Fountain ? DemoUI.Cyan :
                (mode == ParticleMode.Fireworks ? DemoUI.Amber : DemoUI.Violet);

            if (!updateFields) return;
            switch (mode)
            {
                case ParticleMode.Fountain:
                    emissionRate = 340f;
                    lifetime = 3.2f;
                    gravity = 9.81f;
                    wind = 0.5f;
                    turbulence = 0.8f;
                    particleSize = 1f;
                    bounce = 0.38f;
                    break;
                case ParticleMode.Fireworks:
                    emissionRate = 320f;
                    lifetime = 2.1f;
                    gravity = 3.2f;
                    wind = 0f;
                    turbulence = 0.18f;
                    particleSize = 1.15f;
                    bounce = 0.2f;
                    break;
                case ParticleMode.Vortex:
                    emissionRate = 440f;
                    lifetime = 3.7f;
                    gravity = 2.2f;
                    wind = 0f;
                    turbulence = 0.45f;
                    particleSize = 0.95f;
                    bounce = 0.2f;
                    break;
            }
        }

        void Update()
        {
            if (_app == null) return;
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);

            if (!_app.Paused)
            {
                _time += dt;
                Spawn(dt);
                Step(dt);
                if (_burstLight != null)
                    _burstLight.intensity = Mathf.Lerp(_burstLight.intensity, 0f,
                        1f - Mathf.Exp(-3.4f * dt));
            }

            _attracting = !_app.Paused && Input.GetMouseButton(0) &&
                          _app.MouseInsideStage();
            UpdateEmitterVisual();
            UpdateAttractorVisual();
            BuildMesh();
        }

        void Spawn(float dt)
        {
            switch (_mode)
            {
                case ParticleMode.Fountain:
                case ParticleMode.Vortex:
                    _emitAccumulator += emissionRate * dt;
                    int n = Mathf.Min(90, Mathf.FloorToInt(_emitAccumulator));
                    _emitAccumulator -= n;
                    for (int i = 0; i < n; i++)
                    {
                        if (_mode == ParticleMode.Fountain) SpawnFountain();
                        else SpawnVortex();
                    }
                    break;

                case ParticleMode.Fireworks:
                    _burstTimer -= dt;
                    if (_burstTimer <= 0f)
                    {
                        _burstTimer = Random.Range(0.82f, 1.32f);
                        SpawnFireworkBurst();
                    }
                    break;
            }
        }

        void SpawnFountain()
        {
            if (_count >= Capacity) return;
            float yaw = Random.value * Mathf.PI * 2f;
            float spread = Random.Range(0f, 19f) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(spread) * Mathf.Cos(yaw),
                Mathf.Cos(spread), Mathf.Sin(spread) * Mathf.Sin(yaw));
            float speed = Random.Range(5.8f, 9.5f);

            var p = new Particle
            {
                position = new Vector3(0f, 0.42f, 0f) + Random.insideUnitSphere * 0.10f,
                velocity = dir * speed + new Vector3(Random.Range(-0.35f, 0.35f), 0f,
                    Random.Range(-0.35f, 0.35f)),
                color = FountainColors[Random.Range(0, FountainColors.Length)],
                age = 0f,
                life = lifetime * Random.Range(0.80f, 1.16f),
                size = Random.Range(0.030f, 0.072f) * particleSize,
                rotation = Random.value * Mathf.PI * 2f,
                spin = Random.Range(-2.5f, 2.5f),
                seed = Random.value * 10f,
                drag = 0.20f
            };
            p.color = Color.Lerp(p.color, Color.white, Random.Range(0f, 0.18f));
            Emit(p);
        }

        void SpawnVortex()
        {
            if (_count >= Capacity) return;
            float angle = Random.value * Mathf.PI * 2f;
            float radius = Random.Range(2.2f, 2.9f);
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));

            var p = new Particle
            {
                position = radial * radius + new Vector3(0f, Random.Range(0.35f, 0.85f), 0f),
                velocity = tangent * Random.Range(3.0f, 4.8f) +
                            Vector3.up * Random.Range(0.9f, 1.8f),
                color = VortexColors[Random.Range(0, VortexColors.Length)],
                age = 0f,
                life = lifetime * Random.Range(0.84f, 1.10f),
                size = Random.Range(0.034f, 0.074f) * particleSize,
                rotation = Random.value * Mathf.PI * 2f,
                spin = Random.Range(-3f, 3f),
                seed = Random.value * 10f,
                drag = 0.12f
            };
            Emit(p);
        }

        void SpawnFireworkBurst()
        {
            Vector3 center = new Vector3(Random.Range(-4.6f, 4.6f),
                Random.Range(4.4f, 7.2f), Random.Range(-2.0f, 2.0f));
            Color baseColor = Color.HSVToRGB(Random.value, Random.Range(0.72f, 0.95f), 1f);
            float amount = Mathf.InverseLerp(50f, 1000f, emissionRate);
            int pieces = Mathf.RoundToInt(Mathf.Lerp(190f, 520f, amount));

            for (int i = 0; i < pieces; i++)
            {
                if (_count >= Capacity) break;
                Vector3 dir = Random.onUnitSphere;
                float speed = Mathf.Lerp(1.8f, 5.2f, Mathf.Pow(Random.value, 0.45f));
                Color c = Random.value < 0.08f
                    ? Color.Lerp(Color.white, baseColor, 0.22f)
                    : Color.Lerp(baseColor, Color.white, Random.Range(0f, 0.16f));

                var p = new Particle
                {
                    position = center + Random.insideUnitSphere * 0.08f,
                    velocity = dir * speed,
                    color = c,
                    age = 0f,
                    life = lifetime * Random.Range(0.78f, 1.16f),
                    size = Random.Range(0.050f, 0.102f) * particleSize,
                    rotation = Random.value * Mathf.PI * 2f,
                    spin = Random.Range(-4f, 4f),
                    seed = Random.value * 10f,
                    drag = 1.05f
                };
                Emit(p);
            }

            if (_burstLight != null)
            {
                _burstLight.transform.position = center;
                _burstLight.color = baseColor;
                _burstLight.intensity = 3.2f;
            }
        }

        void Emit(Particle p)
        {
            if (_count >= Capacity) return;
            _particles[_count++] = p;
            _totalEmitted++;
        }

        void Warmup(float duration)
        {
            const float dt = 1f / 60f;
            int steps = Mathf.CeilToInt(duration / dt);
            for (int i = 0; i < steps; i++)
            {
                _time += dt;
                Spawn(dt);
                Step(dt);
            }
        }

        void Step(float dt)
        {
            Vector3 windVec = new Vector3(wind, 0f, 0f);
            Vector3 vortexCenter = new Vector3(0f, 3.1f, 0f);
            Vector3 mousePoint = _attracting ? _app.PointerOnPlane(0f) : Vector3.zero;

            for (int i = 0; i < _count; i++)
            {
                Particle p = _particles[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    _particles[i] = _particles[_count - 1];
                    _count--;
                    i--;
                    continue;
                }

                Vector3 acceleration = Vector3.down * gravity;
                float gust = 0.75f + 0.25f * Mathf.Sin(_time * 0.9f + p.seed);
                acceleration += windVec * gust;

                if (turbulence > 0.001f)
                {
                    float nx = Mathf.PerlinNoise(p.position.y * 0.38f + _time * 0.45f,
                        p.position.z * 0.38f) - 0.5f;
                    float ny = Mathf.PerlinNoise(p.position.z * 0.42f + 5.3f,
                        p.position.x * 0.42f + _time * 0.37f) - 0.5f;
                    float nz = Mathf.PerlinNoise(p.position.x * 0.36f + 11.7f,
                        p.position.y * 0.36f + _time * 0.52f) - 0.5f;
                    acceleration += new Vector3(nx, ny, nz) * (turbulence * 8f);
                }

                if (_mode == ParticleMode.Vortex)
                {
                    Vector3 toCenter = vortexCenter - p.position;
                    toCenter.y = 0f;
                    float radius = toCenter.magnitude;
                    if (radius > 0.25f)
                    {
                        Vector3 radial = toCenter / radius;
                        Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                        float tangentialSpeed = Mathf.Abs(Vector3.Dot(p.velocity, tangent));
                        acceleration += radial * (tangentialSpeed * tangentialSpeed / radius);
                        acceleration += tangent * 2.8f;
                        acceleration += radial * ((radius - 2.3f) * 2.0f);
                    }
                    acceleration.y += 3.6f;
                }

                if (_attracting)
                {
                    Vector3 toMouse = mousePoint - p.position;
                    float d = toMouse.magnitude;
                    if (d < 7f && d > 0.001f)
                        acceleration += toMouse / d * (22f * (1f - d / 7f));
                }

                p.velocity += acceleration * dt;
                p.velocity *= Mathf.Exp(-p.drag * dt);
                p.position += p.velocity * dt;
                p.rotation += p.spin * dt;

                if (p.position.y < 0.04f)
                {
                    p.position.y = 0.04f;
                    if (p.velocity.y < 0f)
                    {
                        p.velocity.y = -p.velocity.y * bounce;
                        p.velocity.x *= 0.72f;
                        p.velocity.z *= 0.72f;
                    }
                }

                if (p.position.y < -2f || Mathf.Abs(p.position.x) > 18f ||
                    Mathf.Abs(p.position.z) > 18f)
                {
                    _particles[i] = _particles[_count - 1];
                    _count--;
                    i--;
                    continue;
                }

                _particles[i] = p;
            }
        }

        void UpdateEmitterVisual()
        {
            if (_ringLine == null) return;
            _ringLine.startColor = _accent;
            _ringLine.endColor = new Color(_accent.r, _accent.g, _accent.b, 0.15f);
            float pulse = 1f + 0.03f * Mathf.Sin(_time * 3.8f);
            _emitterRing.localScale = new Vector3(pulse, pulse, 1f) *
                                      (_mode == ParticleMode.Vortex ? 1.90f : 0.88f);
            if (_emitterDiscMat != null)
            {
                _emitterDiscMat.EnableKeyword("_EMISSION");
                _emitterDiscMat.SetColor("_EmissionColor",
                    _accent * (1.1f + 0.35f * Mathf.Sin(_time * 2.7f)));
            }
            if (_emitterLight != null)
            {
                _emitterLight.color = _accent;
                _emitterLight.intensity = _mode == ParticleMode.Fireworks
                    ? 0.65f
                    : 1.5f + 0.25f * Mathf.Sin(_time * 2.4f);
            }
        }

        void UpdateAttractorVisual()
        {
            if (_attractorRing == null) return;
            _attractorRing.gameObject.SetActive(_attracting);
            if (!_attracting) return;
            _attractorPoint = _app.PointerOnPlane(0f);
            _attractorRing.position = _attractorPoint;
            float s = 1f + 0.04f * Mathf.Sin(Time.time * 6f);
            _attractorRing.localScale = new Vector3(s, s, s);
            _attractorLine.startColor = new Color(_accent.r, _accent.g, _accent.b, 0.55f);
        }

        void BuildMesh()
        {
            if (_mesh == null || _app == null || _app.MainCamera == null) return;

            _vertices.Clear();
            _colors.Clear();
            _uvs.Clear();
            _triangles.Clear();

            Camera cam = _app.MainCamera;
            Vector3 camForward = cam.transform.forward;
            Vector3 camRight = cam.transform.right;
            Vector3 camUp = cam.transform.up;

            for (int i = 0; i < _count; i++)
            {
                Particle p = _particles[i];
                float t = Mathf.Clamp01(p.age / Mathf.Max(0.001f, p.life));
                float fadeIn = Mathf.Clamp01(t / 0.08f);
                float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, t));
                float alpha = fadeIn * fadeOut;
                if (alpha <= 0.002f) continue;

                Vector3 velocityOnScreen = p.velocity - camForward *
                                           Vector3.Dot(p.velocity, camForward);
                Vector3 axisX;
                if (velocityOnScreen.sqrMagnitude > 0.0025f)
                    axisX = velocityOnScreen.normalized;
                else
                    axisX = camRight;
                Vector3 axisY = Vector3.Cross(camForward, axisX).normalized;
                if (axisY.sqrMagnitude < 0.001f) axisY = camUp;

                float c = Mathf.Cos(p.rotation);
                float s = Mathf.Sin(p.rotation);
                Vector3 rx = axisX * c + axisY * s;
                Vector3 ry = -axisX * s + axisY * c;

                float stretch = Mathf.Clamp(1f + p.velocity.magnitude * 0.055f, 1f, 2.3f);
                float halfW = p.size * (0.8f + 0.5f * (1f - t));
                float halfL = p.size * stretch;

                Vector3 bl = p.position - rx * halfL - ry * halfW;
                Vector3 br = p.position - rx * halfL + ry * halfW;
                Vector3 tr = p.position + rx * halfL + ry * halfW;
                Vector3 tl = p.position + rx * halfL - ry * halfW;

                int baseIndex = _vertices.Count;
                _vertices.Add(bl);
                _vertices.Add(br);
                _vertices.Add(tr);
                _vertices.Add(tl);

                Color color = p.color;
                color.a *= alpha;
                color = Color.Lerp(color, color * 0.34f, t * 0.55f);
                float opacity = _mode == ParticleMode.Fountain ? 0.72f :
                    (_mode == ParticleMode.Fireworks ? 0.82f : 0.66f);
                color.a *= opacity;
                if (_mode == ParticleMode.Fireworks)
                    color = Color.Lerp(Color.white, color, Mathf.Clamp01(p.age / 0.12f));
                _colors.Add(color);
                _colors.Add(color);
                _colors.Add(color);
                _colors.Add(color);

                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(1f, 0f));
                _uvs.Add(new Vector2(1f, 1f));
                _uvs.Add(new Vector2(0f, 1f));

                _triangles.Add(baseIndex);
                _triangles.Add(baseIndex + 1);
                _triangles.Add(baseIndex + 2);
                _triangles.Add(baseIndex);
                _triangles.Add(baseIndex + 2);
                _triangles.Add(baseIndex + 3);
            }

            _mesh.Clear();
            if (_vertices.Count > 0)
            {
                _mesh.SetVertices(_vertices);
                _mesh.SetColors(_colors);
                _mesh.SetUVs(0, _uvs);
                _mesh.SetTriangles(_triangles, 0);
            }
            _mesh.bounds = new Bounds(new Vector3(0f, 4f, 0f), new Vector3(40f, 30f, 40f));
            _meshRenderer.enabled = _vertices.Count > 0;
        }

        public void DrawGUI()
        {
            float u = DemoUI.U;
            float w = Screen.width;
            Rect left = new Rect(26f * u, 106f * u, 330f * u, 512f * u);
            Rect right = new Rect(w - 26f * u - 342f * u, 106f * u, 342f * u, 630f * u);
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

            DemoUI.Label(new Rect(x, y, cw, 15f * u), "DEMO 02  /  PARTICLE SYSTEM", 9,
                DemoUI.Cyan, TextAnchor.UpperLeft, true);
            y += 20f * u;
            DemoUI.Label(new Rect(x, y, cw, 34f * u), "自定义粒子系统", 25,
                DemoUI.Ink, TextAnchor.UpperLeft, true);
            y += 40f * u;
            DemoUI.Wrap(new Rect(x, y, cw, 48f * u),
                "从粒子池到 billboard 渲染全部手写：连续喷泉、定时烟花与涡旋力场。",
                12, new Color(0.67f, 0.75f, 0.82f));
            y += 52f * u;

            DemoUI.Divider(new Rect(x, y, cw, 1f * u), new Color(1f, 1f, 1f, 0.08f));
            y += 14f * u;
            DemoUI.Label(new Rect(x, y, cw, 16f * u), "算法管线", 10, DemoUI.Faint);
            y += 22f * u;
            string[] steps =
            {
                "01   紧凑粒子池 / 寿命回收",
                "02   重力 · 风 · 湍流力场",
                "03   涡旋 / 鼠标吸引场",
                "04   动态 billboard + Additive"
            };
            for (int i = 0; i < steps.Length; i++)
            {
                DemoUI.Dot(new Rect(x, y + 6f * u, 5f * u, 5f * u),
                    i == 0 ? _accent : new Color(0.43f, 0.57f, 0.68f));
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
            DemoUI.Stat(new Rect(x, y, statW, 40f * u), "活跃粒子",
                _count.ToString("N0"), _accent);
            DemoUI.Stat(new Rect(x + statW, y, statW, 40f * u), "累计发射",
                _totalEmitted.ToString("N0"), DemoUI.Ink);
            y += 48f * u;
            DemoUI.Stat(new Rect(x, y, statW, 40f * u), "系统模式",
                ModeName(_mode), DemoUI.Ink);
            DemoUI.Stat(new Rect(x + statW, y, statW, 40f * u), "上屏 FPS",
                Mathf.RoundToInt(_app.Fps).ToString(), DemoUI.Cyan);

            Rect tip = new Rect(x, panel.y + panel.height - 70f * u, cw, 52f * u);
            DemoUI.Panel(tip, new Color(_accent.r, _accent.g, _accent.b, 0.06f),
                new Color(_accent.r, _accent.g, _accent.b, 0.18f));
            DemoUI.Wrap(new Rect(tip.x + 12f * u, tip.y + 9f * u, tip.width - 24f * u,
                tip.height - 16f * u),
                _mode == ParticleMode.Fireworks
                    ? "烟花模式：发射率控制每次爆炸的粒子数；建议观察重力与湍流对轨迹的影响。"
                    : "粒子受重力、风、Perlin 湍流与鼠标吸引场共同作用，落地后按弹性系数反弹。",
                10, new Color(0.66f, 0.76f, 0.84f));
        }

        void DrawControlPanel(Rect panel)
        {
            float u = DemoUI.U;
            DemoUI.Panel(panel, DemoUI.PanelFill, DemoUI.PanelBorder);
            float x = panel.x + 24f * u;
            float y = panel.y + 20f * u;
            float cw = panel.width - 48f * u;

            DemoUI.Label(new Rect(x, y, cw, 26f * u), "发射与力场", 18, DemoUI.Ink,
                TextAnchor.UpperLeft, true);
            DemoUI.Label(new Rect(x, y, cw, 19f * u), "EMITTER CONTROLS", 8,
                DemoUI.Faint, TextAnchor.UpperRight);
            y += 34f * u;

            float bw = (cw - 12f * u) / 3f;
            if (DemoUI.Button(new Rect(x, y, bw, 34f * u), "喷泉", _mode == ParticleMode.Fountain,
                DemoUI.Cyan, 11))
                SetMode(ParticleMode.Fountain);
            if (DemoUI.Button(new Rect(x + bw + 6f * u, y, bw, 34f * u), "烟花",
                _mode == ParticleMode.Fireworks, DemoUI.Amber, 11))
                SetMode(ParticleMode.Fireworks);
            if (DemoUI.Button(new Rect(x + (bw + 6f * u) * 2f, y, bw, 34f * u), "漩涡",
                _mode == ParticleMode.Vortex, DemoUI.Violet, 11))
                SetMode(ParticleMode.Vortex);
            y += 50f * u;

            string rateLabel = _mode == ParticleMode.Fireworks ? "爆发粒子数" : "发射率";
            emissionRate = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), rateLabel,
                emissionRate, 50f, 1000f, Mathf.RoundToInt(emissionRate) + " /s",
                _accent, "part_rate");
            y += 54f * u;
            lifetime = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "生命周期",
                lifetime, 1f, 6f, lifetime.ToString("F1") + " s", _accent, "part_life");
            y += 54f * u;
            gravity = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "重力",
                gravity, 0f, 20f, gravity.ToString("F1") + " m/s²", _accent, "part_g");
            y += 54f * u;
            wind = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "风力",
                wind, -6f, 6f, wind.ToString("F1"), _accent, "part_wind");
            y += 54f * u;
            turbulence = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "湍流",
                turbulence, 0f, 3f, turbulence.ToString("F2"), _accent, "part_turb");
            y += 54f * u;
            particleSize = DemoUI.SliderRow(new Rect(x, y, cw, 42f * u), "粒子尺寸",
                particleSize, 0.45f, 2.2f, particleSize.ToString("F2") + "×", _accent,
                "part_size");
            y += 62f * u;

            DemoUI.Divider(new Rect(x, y, cw, 1f * u), new Color(1f, 1f, 1f, 0.08f));
            y += 16f * u;

            float buttonW = (cw - 10f * u) * 0.5f;
            if (DemoUI.Button(new Rect(x, y, buttonW, 40f * u), "重置  R", false,
                _accent, 12))
                ResetSystem();
            if (DemoUI.Button(new Rect(x + buttonW + 10f * u, y, buttonW, 40f * u),
                _app.Paused ? "继续  Space" : "暂停  Space", _app.Paused, _accent, 12))
                _app.TogglePause();
            y += 54f * u;

            DemoUI.Label(new Rect(x, y, cw, 18f * u),
                "容量 " + Capacity.ToString("N0") + "    ·    活跃 " + _count +
                "    ·    回收方式 swap-remove", 10, DemoUI.Faint);
            y += 26f * u;
            DemoUI.Wrap(new Rect(x, y, cw, 48f * u),
                "提示：烟花模式每次爆炸的粒子数由发射率控制；漩涡模式中切向力与向心力共同形成螺旋。",
                10, new Color(0.55f, 0.64f, 0.73f));
        }

        static string ModeName(ParticleMode mode)
        {
            switch (mode)
            {
                case ParticleMode.Fountain: return "喷泉";
                case ParticleMode.Fireworks: return "烟花";
                case ParticleMode.Vortex: return "涡旋";
                default: return "—";
            }
        }
    }
}
