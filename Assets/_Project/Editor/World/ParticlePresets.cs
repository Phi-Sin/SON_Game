using SON.World;
using UnityEngine;

namespace SON.EditorTools.World
{
    /// <summary>
    /// Dựng ParticleSystem theo <c>emitters[].kind</c>, đổi từ hạt vẽ tay của bản web (1 px, cập nhật 30 lần/giây):
    /// vận tốc px/khung × 30 → px/s, nhân <c>px</c> (kích thước 1 pixel tranh ở tầng đó) → u/s.
    /// </summary>
    static class ParticlePresets
    {
        const float WebFps = 30f;

        static Color Hex(string h) => WorldManifest.ParseColor(h);

        public static void Build(GameObject go, WorldManifest.Emitter e, float px, Material mat)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = Mathf.Max(1, e.count);
            main.startSpeed = 0f;
            main.startSize = px;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(px, e.w * px), Mathf.Max(px, e.h * px), 0f);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.Local;
            r.sortMode = ParticleSystemSortMode.None;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            float life;
            switch (e.kind)
            {
                case "embers":
                    life = Lifetime(main, 140, 300);
                    Velocity(ps, px, -0.33f, -0.08f, 0.3f, 0.75f);
                    Noise(ps, px * 6f, 0.4f);
                    ColorOverLife(ps, "#fff6c4", "#ffe070", "#ff9a2e", "#e44a12", "#8a1a10");
                    break;
                case "sparkle":
                    life = Lifetime(main, 50, 120);
                    main.startColor = Hex("#fff1c4");
                    main.startSize = new ParticleSystem.MinMaxCurve(px, px * 3f);
                    var size = ps.sizeOverLifetime;
                    size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                        new Keyframe(0f, 0f), new Keyframe(0.3f, 0.35f), new Keyframe(0.5f, 1f), new Keyframe(0.7f, 0.35f), new Keyframe(1f, 0f)));
                    break;
                case "spray":
                    life = Lifetime(main, 26, 52);
                    Velocity(ps, px, -0.3f, 0.3f, 0.3f, 0.75f);
                    main.gravityModifier = 0.03f * px * WebFps * WebFps / Mathf.Abs(Physics.gravity.y);
                    ColorOverLife(ps, "#f4fffb", "#c4f6ef", "#86e4e0");
                    break;
                case "birds":
                    // bay ngang hết khung rồi sinh lại bên trái
                    life = Lifetime(main, (e.w + 120f) / 0.36f, (e.w + 120f) / 0.22f);
                    Velocity(ps, px, 0.22f, 0.36f, 0f, 0f);
                    Noise(ps, px * 3f, 0.05f);
                    main.startSize3D = true;
                    main.startSizeX = px * 16f;
                    main.startSizeY = px * 8f;
                    main.startSizeZ = px;
                    var sheet = ps.textureSheetAnimation;
                    sheet.enabled = true;
                    sheet.mode = ParticleSystemAnimationMode.Grid;
                    sheet.numTilesX = 2;
                    sheet.numTilesY = 1;
                    sheet.cycleCount = Mathf.RoundToInt(life * 2.5f);
                    break;
                case "motes":
                    life = Lifetime(main, 260, 560);
                    Velocity(ps, px, 0.04f, 0.14f, 0.03f, 0.09f);
                    Noise(ps, px * 1.5f, 0.08f);
                    RandomColors(main, "#fff0b8", "#ffd36a", "#e8a050");
                    FadeInOut(ps, 0.85f);
                    break;
                case "petals":
                    life = Lifetime(main, 500, 900);
                    Velocity(ps, px, 0.3f, 0.75f, -0.48f, -0.18f);
                    Noise(ps, px * 8f, 0.25f);
                    RandomColors(main, "#fff3fa", "#ffb6d8", "#f48cbf", "#de62a0");
                    main.startSize = new ParticleSystem.MinMaxCurve(px, px * 2f);
                    break;
                case "rain":
                    // vệt mưa xiên rơi nhanh: billboard kéo dài theo vận tốc, 1 px ngang
                    life = Lifetime(main, 40, 62);
                    Velocity(ps, px, -1.6f, -1.1f, -11f, -8.5f);
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.018f;
                    r.lengthScale = 1f;
                    RandomColors(main, "#a8c8d0", "#c8e4ea", "#86a8b4");
                    break;
                case "ash":
                    life = Lifetime(main, 300, 620);
                    Velocity(ps, px, -0.25f, 0.1f, -0.55f, -0.25f);
                    Noise(ps, px * 5f, 0.3f);
                    RandomColors(main, "#6e5650", "#947466", "#4e3c3c", "#b89a88");
                    main.startSize = new ParticleSystem.MinMaxCurve(px, px * 2f);
                    break;
                case "bubbles":
                    life = Lifetime(main, 160, 360);
                    Velocity(ps, px, -0.05f, 0.05f, 0.35f, 0.8f);
                    Noise(ps, px * 3f, 0.6f);
                    RandomColors(main, "#c4f6ef", "#86e4e0", "#e8fffb");
                    main.startSize = new ParticleSystem.MinMaxCurve(px, px * 3f);
                    FadeInOut(ps, 0.9f);
                    break;
                case "sand":
                    // bão cát: hạt bay ngang rất nhanh, hơi chúi xuống
                    life = Lifetime(main, 30, 60);
                    Velocity(ps, px, 14f, 24f, -1.2f, 0.4f);
                    Noise(ps, px * 4f, 0.5f);
                    RandomColors(main, "#d8b070", "#e8c88a", "#b88c50", "#f0dca8");
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.01f;
                    r.lengthScale = 1f;
                    break;
                case "fireflies":
                    life = Lifetime(main, 180, 420);
                    Velocity(ps, px, -0.12f, 0.12f, -0.06f, 0.1f);
                    Noise(ps, px * 6f, 0.25f);
                    RandomColors(main, "#d8ff70", "#f4ffb0", "#b8f050");
                    main.startSize = new ParticleSystem.MinMaxCurve(px, px * 2f);
                    Blink(ps);
                    break;
                case "leaves":
                    life = Lifetime(main, 400, 800);
                    Velocity(ps, px, 0.1f, 0.5f, -0.6f, -0.3f);
                    Noise(ps, px * 10f, 0.2f);
                    RandomColors(main, "#4a8434", "#76a840", "#a8c858", "#8a6a30");
                    main.startSize = new ParticleSystem.MinMaxCurve(px * 2f, px * 3f);
                    break;
                case "sparks":
                    life = Lifetime(main, 20, 46);
                    Velocity(ps, px, -1.4f, 1.4f, 0.6f, 2.4f);
                    main.gravityModifier = 0.08f * px * WebFps * WebFps / Mathf.Abs(Physics.gravity.y);
                    ColorOverLife(ps, "#fffbe0", "#ffd070", "#ff8a2a", "#a83a14");
                    break;
                case "dust":
                    life = Lifetime(main, 300, 700);
                    Velocity(ps, px, -0.06f, 0.06f, -0.04f, 0.04f);
                    Noise(ps, px * 2f, 0.1f);
                    RandomColors(main, "#c8b090", "#a89070", "#e0cca8");
                    FadeInOut(ps, 0.6f);
                    break;
                default:
                    Debug.LogWarning($"[SON] emitter '{e.kind}' chưa có mẫu, dùng hạt sáng mặc định.");
                    life = Lifetime(main, 60, 120);
                    break;
            }

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = Mathf.Max(1, e.count) / Mathf.Max(0.1f, life);
        }

        /// <summary>Đặt tuổi thọ theo số khung của web, trả về tuổi thọ trung bình (s).</summary>
        static float Lifetime(ParticleSystem.MainModule main, float minFrames, float maxFrames)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(minFrames / WebFps, maxFrames / WebFps);
            main.duration = Mathf.Max(1f, maxFrames / WebFps);
            return (minFrames + maxFrames) * 0.5f / WebFps;
        }

        /// <summary>Vận tốc px/khung kiểu web; y web hướng xuống nên đảo dấu (dương = đi lên ở đây).</summary>
        static void Velocity(ParticleSystem ps, float px, float minX, float maxX, float minUp, float maxUp)
        {
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            float s = px * WebFps;
            v.x = new ParticleSystem.MinMaxCurve(minX * s, maxX * s);
            v.y = new ParticleSystem.MinMaxCurve(minUp * s, maxUp * s);
            v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        static void Noise(ParticleSystem ps, float strength, float frequency)
        {
            var n = ps.noise;
            n.enabled = true;
            n.strength = strength;
            n.frequency = frequency;
            n.scrollSpeed = 0.2f;
            n.quality = ParticleSystemNoiseQuality.Low;
        }

        static void ColorOverLife(ParticleSystem ps, params string[] hex)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var keys = new GradientColorKey[Mathf.Min(8, hex.Length)];
            for (int i = 0; i < keys.Length; i++) keys[i] = new GradientColorKey(Hex(hex[i]), keys.Length == 1 ? 0f : i / (keys.Length - 1f));
            var g = new Gradient { mode = GradientMode.Fixed };
            g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            col.color = g;
        }

        static void RandomColors(ParticleSystem.MainModule main, params string[] hex)
        {
            var keys = new GradientColorKey[hex.Length];
            for (int i = 0; i < hex.Length; i++) keys[i] = new GradientColorKey(Hex(hex[i]), hex.Length == 1 ? 0f : i / (hex.Length - 1f));
            var g = new Gradient { mode = GradientMode.Fixed };
            g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        }

        /// <summary>Đom đóm: sáng – tắt vài lần trong đời hạt.</summary>
        static void Blink(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.1f, 0.35f),
                    new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0.05f, 0.75f), new GradientAlphaKey(0.9f, 0.88f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        static void FadeInOut(ParticleSystem ps, float peak)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }
    }
}
