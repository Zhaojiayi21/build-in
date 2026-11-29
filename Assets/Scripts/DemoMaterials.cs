using UnityEngine;

namespace RopeParticleDemo
{
    /// <summary>Runtime material and texture factory for the procedural demos.</summary>
    public static class DemoMaterials
    {
        static Shader _standard;
        static Shader _line;
        static Shader _particle;
        static Shader _backdrop;

        public static Shader StandardShader
        {
            get
            {
                if (_standard == null) _standard = Shader.Find("Standard");
                if (_standard == null) _standard = Shader.Find("Diffuse");
                return _standard;
            }
        }

        public static Shader LineShader
        {
            get
            {
                if (_line == null) _line = Shader.Find("Sprites/Default");
                return _line;
            }
        }

        public static Shader ParticleShader
        {
            get
            {
                if (_particle == null)
                    _particle = Resources.Load<Shader>("Shaders/ParticleSprite");
                if (_particle == null) _particle = Shader.Find("Sprites/Default");
                return _particle;
            }
        }

        public static Shader BackdropShader
        {
            get
            {
                if (_backdrop == null)
                    _backdrop = Resources.Load<Shader>("Shaders/Backdrop");
                return _backdrop;
            }
        }

        public static Material Lit(string name, Color color, float metallic = 0f,
            float smoothness = 0.4f)
        {
            var mat = new Material(StandardShader) { name = name, color = color };
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            return mat;
        }

        public static Material Textured(string name, Color color, Texture texture,
            float metallic = 0f, float smoothness = 0.4f)
        {
            var mat = Lit(name, color, metallic, smoothness);
            mat.mainTexture = texture;
            return mat;
        }

        public static Material Emissive(string name, Color color, float intensity = 2f)
        {
            var mat = Lit(name, color, 0.15f, 0.7f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * intensity);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return mat;
        }

        public static Material Line(string name, Color color)
        {
            var mat = new Material(LineShader) { name = name, color = color };
            mat.mainTexture = Texture2D.whiteTexture;
            return mat;
        }

        public static Material Particle(string name, Color tint)
        {
            var mat = new Material(ParticleShader) { name = name };
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            mat.renderQueue = 3000;
            return mat;
        }

        public static Material Backdrop(string name)
        {
            Shader shader = BackdropShader;
            if (shader == null) return Lit(name, new Color(0.03f, 0.045f, 0.07f));
            return new Material(shader) { name = name };
        }

        public static Texture2D BraidedRopeTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "BraidedRope",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            var pixels = new Color32[size * size];
            Color dark = new Color(0.34f, 0.19f, 0.075f);
            Color light = new Color(0.93f, 0.63f, 0.31f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float t = Mathf.Repeat(u * 4f + v * 3f, 1f);
                    float edge = Mathf.SmoothStep(0.02f, 0.20f, t) *
                                 (1f - Mathf.SmoothStep(0.80f, 0.98f, t));
                    float groove = 1f - Mathf.Pow(1f - edge, 0.55f);
                    float shade = Mathf.Lerp(0.42f, 1.06f, groove);
                    shade *= 0.92f + 0.08f * Mathf.Sin(v * Mathf.PI * 2f * 12f);
                    Color c = Color.Lerp(dark, light, Mathf.Clamp01(shade));
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true);
            return tex;
        }

        public static Texture2D GridTexture()
        {
            const int size = 512;
            const int cell = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "StageGrid",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            var pixels = new Color32[size * size];
            Color baseA = new Color(0.060f, 0.080f, 0.102f);
            Color baseB = new Color(0.076f, 0.100f, 0.124f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.018f, y * 0.018f);
                    Color c = Color.Lerp(baseA, baseB, n);
                    bool minor = x % cell < 2 || y % cell < 2;
                    bool major = x % (cell * 4) < 3 || y % (cell * 4) < 3;
                    if (minor) c += new Color(0.030f, 0.047f, 0.060f);
                    if (major) c += new Color(0.050f, 0.078f, 0.095f);
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true);
            return tex;
        }

        public static void SetShadowCasting(Renderer renderer, bool cast, bool receive)
        {
            if (renderer == null) return;
            renderer.shadowCastingMode = cast
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = receive;
        }
    }
}
