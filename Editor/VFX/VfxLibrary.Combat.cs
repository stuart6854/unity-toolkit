using StuMillman.Toolkit.Effects;
using UnityEngine;
using static UnityEngine.ParticleSystem;

namespace StuMillman.Toolkit.Editor.VFX
{
    // Weapons, surface impacts and blood. Impacts and blood point along +Z (the surface normal / spray direction).
    public static partial class VfxLibrary
    {
        public static readonly Color DefaultBlood = new(0.45f, 0.02f, 0.03f);

        const float TwoPi = Mathf.PI * 2f;

        // ---------------- Weapons ----------------

        static GameObject MuzzleFlashLarge(Context c)
        {
            var flash = New("VFX_MuzzleFlashLarge", c.Mats.Glow, out var go);
            var fm = Main(flash, duration: 1.5f, loop: false, life: (0.04f, 0.06f), speed: (0f, 0f), size: (0.5f, 0.75f));
            fm.startColor = c.C(new Color(1f, 0.8f, 0.4f));
            fm.startRotation = new MinMaxCurve(0f, TwoPi);
            Bursts(flash, 1, 1);
            NoShape(flash);
            FadeOut(flash);

            var streaks = Child(go, "Streaks", c.Mats.Spark);
            var sm = Main(streaks, duration: 0.2f, loop: false, life: (0.04f, 0.06f), speed: (6f, 10f), size: (0.08f, 0.12f));
            sm.startColor = c.C(new Color(1f, 0.85f, 0.5f));
            Bursts(streaks, 4, 6);
            Cone(streaks, 25f, 0.01f);
            Stretch(streaks, 0.05f, 2.5f);

            var smoke = Child(go, "Smoke", c.Mats.Smoke);
            var smm = Main(smoke, duration: 0.5f, loop: false, life: (0.5f, 0.9f), speed: (0.5f, 1.5f), size: (0.15f, 0.3f));
            smm.startColor = new Color(0.7f, 0.7f, 0.7f, 0.35f);
            smm.startRotation = new MinMaxCurve(0f, TwoPi);
            smm.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(smoke, 2, 4);
            Cone(smoke, 20f, 0.02f);
            FadeOut(smoke);
            SizeOverLife(smoke, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2f));
            Drag(smoke, 4f);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 5f;
            light.intensity = 3f;
            light.color = c.C(new Color(1f, 0.75f, 0.4f));
            light.shadows = LightShadows.None;
            lightGo.AddComponent<LightFlash>().duration = 0.05f;
            return go;
        }

        static GameObject ShellEject(Context c)
        {
            var ps = New("VFX_ShellEject", c.Mats.Brass, out var go);
            var main = Main(ps, duration: 2f, loop: false, life: (1.5f, 2f), speed: (1.5f, 2.5f), size: (1f, 1f));
            // Unity's cylinder is 1 x 2 x 1, so this makes a 12 mm x 32 mm casing.
            main.startSize3D = true;
            main.startSizeX = 0.012f;
            main.startSizeY = 0.016f;
            main.startSizeZ = 0.012f;
            main.startRotation3D = true;
            main.startRotationX = new MinMaxCurve(0f, TwoPi);
            main.startRotationY = new MinMaxCurve(0f, TwoPi);
            main.startRotationZ = new MinMaxCurve(0f, TwoPi);
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(ps, 1, 1);
            Cone(ps, 15f, 0.001f);
            var shape = ps.shape;
            shape.rotation = new Vector3(-20f, 90f, 0f); // out to the right and slightly up

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new MinMaxCurve(-15f, 15f);
            rot.y = new MinMaxCurve(-15f, 15f);
            rot.z = new MinMaxCurve(-15f, 15f);

            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.bounce = 0.35f;
            col.dampen = 0.4f;
            col.lifetimeLoss = 0f;
            col.quality = ParticleSystemCollisionQuality.Medium;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            r.alignment = ParticleSystemRenderSpace.World;
            return go;
        }

        static GameObject BulletTracer(Context c)
        {
            var ps = New("VFX_BulletTracer", c.Mats.Spark, out var go);
            var main = Main(ps, duration: 0.5f, loop: false, life: (0.1f, 0.1f), speed: (150f, 150f), size: (0.04f, 0.04f));
            main.startColor = c.C(new Color(1f, 0.85f, 0.55f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(ps, 1, 1);
            NoShape(ps);
            Stretch(ps, 0.02f, 1f);
            return go;
        }

        static GameObject BarrelSmoke(Context c)
        {
            var ps = New("VFX_BarrelSmoke", c.Mats.Smoke, out var go);
            var main = Main(ps, duration: 0.6f, loop: false, life: (1f, 1.5f), speed: (0.1f, 0.3f), size: (0.06f, 0.12f));
            main.startColor = new Color(0.8f, 0.8f, 0.8f, 0.25f);
            main.startRotation = new MinMaxCurve(0f, TwoPi);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Rate(ps, 15f);
            Cone(ps, 5f, 0.01f);
            Velocity(ps, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.4f, 0f));
            ColorOverLife(ps, Grad(new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (1f, 0.15f), (0f, 1f) }));
            SizeOverLife(ps, AnimationCurve.Linear(0f, 1f, 1f, 3f));
            Noise(ps, 0.15f, 1f);
            return go;
        }

        // ---------------- Impacts ----------------

        static GameObject ImpactConcrete(Context c)
        {
            var go = DustRoot("VFX_Impact_Concrete", c, c.C(new Color(0.62f, 0.6f, 0.56f, 0.6f)), 4, 6);
            Debris(go, c, "Chips", c.C(new Color(0.55f, 0.53f, 0.5f)), 6, 10, (2f, 5f), (0.015f, 0.04f), stretch: false);
            SparkBits(go, c, 2, 4);
            return go;
        }

        static GameObject ImpactMetal(Context c)
        {
            var sparks = New("VFX_Impact_Metal", c.Mats.Spark, out var go);
            var sm = Main(sparks, duration: 1f, loop: false, life: (0.15f, 0.4f), speed: (3f, 8f), size: (0.015f, 0.035f));
            sm.startColor = new MinMaxGradient(c.C(new Color(1f, 0.95f, 0.7f)), c.C(new Color(1f, 0.6f, 0.2f)));
            sm.gravityModifier = 1f;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(sparks, 15, 25);
            Cone(sparks, 45f, 0.01f);
            FadeOut(sparks);
            Stretch(sparks, 0.03f, 1.2f);
            Drag(sparks, 1f);

            var flash = Child(go, "Flash", c.Mats.Glow);
            var fm = Main(flash, duration: 0.2f, loop: false, life: (0.04f, 0.06f), speed: (0f, 0f), size: (0.25f, 0.35f));
            fm.startColor = c.C(new Color(1f, 0.85f, 0.6f));
            Bursts(flash, 1, 1);
            NoShape(flash);
            FadeOut(flash);

            var smoke = Child(go, "Smoke", c.Mats.Smoke);
            var smm = Main(smoke, duration: 1f, loop: false, life: (0.5f, 0.8f), speed: (0.3f, 0.8f), size: (0.1f, 0.2f));
            smm.startColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            smm.startRotation = new MinMaxCurve(0f, TwoPi);
            Bursts(smoke, 2, 3);
            Cone(smoke, 20f, 0.01f);
            FadeOut(smoke);
            SizeOverLife(smoke, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.8f));
            Drag(smoke, 3f);
            return go;
        }

        static GameObject ImpactWood(Context c)
        {
            var go = DustRoot("VFX_Impact_Wood", c, c.C(new Color(0.6f, 0.48f, 0.33f, 0.45f)), 3, 4);
            Debris(go, c, "Splinters", c.C(new Color(0.55f, 0.38f, 0.2f)), 6, 10, (2f, 4f), (0.02f, 0.035f), stretch: true);
            return go;
        }

        static GameObject ImpactDirt(Context c)
        {
            var go = DustRoot("VFX_Impact_Dirt", c, c.C(new Color(0.45f, 0.36f, 0.26f, 0.6f)), 5, 8, speed: (1f, 3f), size: (0.25f, 0.5f));
            Debris(go, c, "Clods", c.C(new Color(0.3f, 0.22f, 0.15f)), 12, 18, (2f, 5f), (0.025f, 0.06f), stretch: false);
            return go;
        }

        static GameObject ImpactWater(Context c)
        {
            var drops = New("VFX_Impact_Water", c.Mats.SoftAlpha, out var go);
            var dm = Main(drops, duration: 1f, loop: false, life: (0.4f, 0.8f), speed: (2f, 5f), size: (0.03f, 0.06f));
            dm.startColor = c.C(new Color(0.85f, 0.92f, 1f, 0.7f));
            dm.gravityModifier = 1f;
            dm.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(drops, 20, 30);
            Cone(drops, 20f, 0.03f);
            FadeOut(drops);
            Stretch(drops, 0.03f, 1f);

            var ring = Child(go, "Ripple", c.Mats.Ring);
            var rm = Main(ring, duration: 1f, loop: false, life: (0.5f, 0.6f), speed: (0f, 0f), size: (0.5f, 0.6f));
            rm.startColor = c.C(new Color(0.9f, 0.95f, 1f, 0.6f));
            Bursts(ring, 1, 1);
            NoShape(ring);
            FadeOut(ring);
            SizeOverLife(ring, AnimationCurve.EaseInOut(0f, 0.2f, 1f, 1.5f));
            FaceForward(ring);

            var mist = Child(go, "Mist", c.Mats.Smoke);
            var mm = Main(mist, duration: 1f, loop: false, life: (0.4f, 0.7f), speed: (0.5f, 1.5f), size: (0.2f, 0.4f));
            mm.startColor = new Color(1f, 1f, 1f, 0.25f);
            mm.startRotation = new MinMaxCurve(0f, TwoPi);
            Bursts(mist, 3, 4);
            Cone(mist, 15f, 0.02f);
            FadeOut(mist);
            Drag(mist, 3f);
            return go;
        }

        static GameObject ImpactGlass(Context c)
        {
            var shards = New("VFX_Impact_Glass", c.Mats.Chunk, out var go);
            var sm = Main(shards, duration: 1f, loop: false, life: (0.5f, 0.9f), speed: (1f, 4f), size: (0.015f, 0.04f));
            sm.startColor = c.C(new Color(0.8f, 0.92f, 1f, 0.8f));
            sm.startRotation = new MinMaxCurve(0f, TwoPi);
            sm.gravityModifier = 1f;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(shards, 10, 15);
            Cone(shards, 35f, 0.02f);
            FadeOut(shards);
            Spin(shards, 8f);

            var glint = Child(go, "Glint", c.Mats.Glow);
            var gm = Main(glint, duration: 0.3f, loop: false, life: (0.05f, 0.1f), speed: (0.5f, 1.5f), size: (0.05f, 0.12f));
            gm.startColor = c.C(new Color(0.9f, 0.95f, 1f));
            Bursts(glint, 2, 4);
            Cone(glint, 40f, 0.03f);
            FadeOut(glint);
            return go;
        }

        // ---------------- Blood ----------------

        static GameObject BloodHit(Context c) => Blood(c, "VFX_BloodHit", drops: (12, 20), speed: (1.5f, 4f), dropSize: (0.02f, 0.05f), mist: (3, 5), mistSize: (0.15f, 0.3f));

        static GameObject BloodSpray(Context c) => Blood(c, "VFX_BloodSpray", drops: (30, 45), speed: (2f, 6f), dropSize: (0.03f, 0.08f), mist: (6, 8), mistSize: (0.3f, 0.6f));

        static GameObject Blood(Context c, string name, (int, int) drops, (float, float) speed, (float, float) dropSize, (int, int) mist, (float, float) mistSize)
        {
            var dark = c.Blood * 0.8f;
            dark.a = 1f;

            var ps = New(name, c.Mats.SoftAlpha, out var go);
            var main = Main(ps, duration: 1.5f, loop: false, life: (0.5f, 1f), speed: speed, size: dropSize);
            main.startColor = new MinMaxGradient(c.Blood, dark);
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(ps, drops.Item1, drops.Item2);
            Cone(ps, 30f, 0.03f);
            FadeOut(ps);
            Stretch(ps, 0.02f, 1f);

            var m = Child(go, "Mist", c.Mats.Smoke);
            var mm = Main(m, duration: 1f, loop: false, life: (0.3f, 0.6f), speed: (0.3f, 1f), size: mistSize);
            var mistColor = c.Blood;
            mistColor.a = 0.5f;
            mm.startColor = mistColor;
            mm.startRotation = new MinMaxCurve(0f, TwoPi);
            mm.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(m, mist.Item1, mist.Item2);
            Cone(m, 25f, 0.03f);
            FadeOut(m);
            SizeOverLife(m, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f));
            Drag(m, 4f);
            return go;
        }

        // ---------------- Shared pieces ----------------

        static GameObject DustRoot(string name, Context c, Color color, int min, int max,
            (float, float)? speed = null, (float, float)? size = null)
        {
            var dust = New(name, c.Mats.Smoke, out var go);
            var main = Main(dust, duration: 1.5f, loop: false, life: (0.6f, 1.1f), speed: speed ?? (0.5f, 2f), size: size ?? (0.15f, 0.35f));
            main.startColor = color;
            main.startRotation = new MinMaxCurve(0f, TwoPi);
            Bursts(dust, min, max);
            Cone(dust, 30f, 0.02f);
            FadeOut(dust);
            SizeOverLife(dust, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f));
            Spin(dust, 0.5f);
            Drag(dust, 4f);
            return go;
        }

        static void Debris(GameObject parent, Context c, string name, Color color, int min, int max,
            (float, float) speed, (float, float) size, bool stretch)
        {
            var ps = Child(parent, name, c.Mats.Chunk);
            var main = Main(ps, duration: 1f, loop: false, life: (0.4f, 0.8f), speed: speed, size: size);
            main.startColor = color;
            main.startRotation = new MinMaxCurve(0f, TwoPi);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Bursts(ps, min, max);
            Cone(ps, 40f, 0.02f);
            FadeOut(ps);
            if (stretch) Stretch(ps, 0.02f, 2f);
            else Spin(ps, 6f);
        }

        static void SparkBits(GameObject parent, Context c, int min, int max)
        {
            var ps = Child(parent, "Sparks", c.Mats.Spark);
            var main = Main(ps, duration: 0.3f, loop: false, life: (0.05f, 0.15f), speed: (3f, 6f), size: (0.015f, 0.03f));
            main.startColor = c.C(new Color(1f, 0.85f, 0.5f));
            Bursts(ps, min, max);
            Cone(ps, 30f, 0.01f);
            Stretch(ps, 0.03f, 1f);
        }

        /// <summary>Particles face along the effect's +Z (e.g. a ripple lying on the surface it hit).</summary>
        static void FaceForward(ParticleSystem ps)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.alignment = ParticleSystemRenderSpace.Local;
        }
    }
}
