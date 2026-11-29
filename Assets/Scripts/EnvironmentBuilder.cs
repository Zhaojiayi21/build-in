using UnityEngine;
using UnityEngine.Rendering;

namespace RopeParticleDemo
{
    /// <summary>
    /// Builds the shared "stage": reflective-looking floor, gradient backdrop,
    /// atmospheric rings and three-point lighting. Everything is procedural so the
    /// project has no external art dependencies.
    /// </summary>
    public static class EnvironmentBuilder
    {
        public static GameObject Build(Transform parent)
        {
            var root = new GameObject("Environment");
            root.transform.SetParent(parent, false);

            ConfigureRendering();
            BuildBackdrop(root.transform);
            BuildFloor(root.transform);
            BuildRings(root.transform);
            BuildColumns(root.transform);
            BuildLights(root.transform);
            return root;
        }

        static void ConfigureRendering()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.27f, 0.35f);
            RenderSettings.ambientEquatorColor = new Color(0.105f, 0.135f, 0.175f);
            RenderSettings.ambientGroundColor = new Color(0.028f, 0.039f, 0.052f);
            RenderSettings.ambientIntensity = 1.2f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.022f, 0.034f, 0.048f);
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 64f;
            RenderSettings.reflectionIntensity = 0.6f;

            QualitySettings.shadowDistance = 42f;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.antiAliasing = 4;
        }

        static void BuildBackdrop(Transform parent)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Gradient Backdrop";
            Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.position = new Vector3(0f, 14f, 26f);
            quad.transform.localScale = new Vector3(90f, 34f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = DemoMaterials.Backdrop("BackdropMaterial");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // Soft luminous disc behind the stage.
            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "Back Glow";
            Object.Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(parent, false);
            glow.transform.position = new Vector3(0.8f, 7.2f, 18f);
            glow.transform.localScale = new Vector3(15f, 15f, 1f);
            var glowRenderer = glow.GetComponent<MeshRenderer>();
            glowRenderer.sharedMaterial = DemoMaterials.Particle("BackGlowMaterial",
                new Color(0.23f, 0.64f, 0.78f, 0.26f));
            glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
            glowRenderer.receiveShadows = false;
        }

        static void BuildFloor(Transform parent)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Grid Floor";
            floor.transform.SetParent(parent, false);
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(9f, 1f, 9f);

            Texture2D grid = DemoMaterials.GridTexture();
            Material mat = DemoMaterials.Textured("FloorMaterial",
                Color.white, grid, 0.18f, 0.40f);
            mat.mainTextureScale = new Vector2(9f, 9f);
            var mr = floor.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            var under = GameObject.CreatePrimitive(PrimitiveType.Plane);
            under.name = "Floor Base";
            under.transform.SetParent(parent, false);
            under.transform.position = new Vector3(0f, -0.025f, 0f);
            under.transform.localScale = new Vector3(11f, 1f, 11f);
            Object.Destroy(under.GetComponent<Collider>());
            var underRenderer = under.GetComponent<MeshRenderer>();
            underRenderer.sharedMaterial = DemoMaterials.Lit("FloorBase",
                new Color(0.012f, 0.018f, 0.026f), 0.1f, 0.25f);
            underRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void BuildRings(Transform parent)
        {
            CreateRing(parent, "Floor Ring", new Vector3(0f, 0.015f, 0f), 6.2f,
                new Color(0.30f, 0.72f, 0.88f, 0.20f), 0.022f, true, true);
            CreateRing(parent, "Back Ring Outer", new Vector3(0.5f, 5.4f, 16f), 7.1f,
                new Color(0.28f, 0.67f, 0.82f, 0.10f), 0.026f, false, false);
            CreateRing(parent, "Back Ring Inner", new Vector3(0.5f, 5.4f, 16f), 4.7f,
                new Color(1f, 0.66f, 0.33f, 0.09f), 0.020f, false, false);
        }

        static void CreateRing(Transform parent, string name, Vector3 center, float radius,
            Color color, float width, bool horizontal, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            if (horizontal) go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var line = go.AddComponent<LineRenderer>();
            line.loop = loop;
            line.useWorldSpace = false;
            line.positionCount = 96;
            line.startWidth = width;
            line.endWidth = width;
            line.startColor = color;
            line.endColor = color;
            line.numCapVertices = 2;
            line.alignment = horizontal ? LineAlignment.TransformZ : LineAlignment.View;
            line.material = DemoMaterials.Line(name + "Mat", color);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;

            for (int i = 0; i < line.positionCount; i++)
            {
                float a = i / (float)line.positionCount * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
            }
        }

        static void BuildColumns(Transform parent)
        {
            Material body = DemoMaterials.Lit("ColumnBody",
                new Color(0.075f, 0.095f, 0.12f), 0.72f, 0.52f);
            Material strip = DemoMaterials.Emissive("ColumnStrip",
                new Color(0.13f, 0.55f, 0.70f), 2.2f);

            for (int s = -1; s <= 1; s += 2)
            {
                var column = GameObject.CreatePrimitive(PrimitiveType.Cube);
                column.name = "Back Column";
                Object.Destroy(column.GetComponent<Collider>());
                column.transform.SetParent(parent, false);
                column.transform.position = new Vector3(s * 8.6f, 3.4f, 7.6f);
                column.transform.localScale = new Vector3(0.5f, 6.8f, 0.5f);
                column.GetComponent<MeshRenderer>().sharedMaterial = body;

                var lightStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lightStrip.name = "Column Light";
                Object.Destroy(lightStrip.GetComponent<Collider>());
                lightStrip.transform.SetParent(parent, false);
                lightStrip.transform.position = new Vector3(s * 8.6f, 3.5f, 7.33f);
                lightStrip.transform.localScale = new Vector3(0.055f, 5.4f, 0.025f);
                var smr = lightStrip.GetComponent<MeshRenderer>();
                smr.sharedMaterial = strip;
                smr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void BuildLights(Transform parent)
        {
            var keyGo = new GameObject("Key Light");
            keyGo.transform.SetParent(parent, false);
            keyGo.transform.rotation = Quaternion.Euler(42f, -34f, 0f);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.88f, 0.74f);
            key.intensity = 1.45f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.58f;
            key.shadowBias = 0.04f;
            key.shadowNormalBias = 0.25f;
            RenderSettings.sun = key;

            var fillGo = new GameObject("Fill Light");
            fillGo.transform.SetParent(parent, false);
            fillGo.transform.rotation = Quaternion.Euler(20f, 146f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.46f, 0.70f, 1f);
            fill.intensity = 0.72f;
            fill.shadows = LightShadows.None;

            var rimGo = new GameObject("Rim Light");
            rimGo.transform.SetParent(parent, false);
            rimGo.transform.rotation = Quaternion.Euler(12f, -152f, 18f);
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(1f, 0.55f, 0.34f);
            rim.intensity = 0.46f;
            rim.shadows = LightShadows.None;

            var stageGo = new GameObject("Stage Fill");
            stageGo.transform.SetParent(parent, false);
            stageGo.transform.position = new Vector3(0f, 4.8f, 2.2f);
            var stage = stageGo.AddComponent<Light>();
            stage.type = LightType.Point;
            stage.color = new Color(0.48f, 0.70f, 0.92f);
            stage.range = 18f;
            stage.intensity = 2.0f;
            stage.shadows = LightShadows.None;
        }
    }
}
