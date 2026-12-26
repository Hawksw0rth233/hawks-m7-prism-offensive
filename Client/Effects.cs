using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Hawks.Prism.Client
{
    internal static class Effects
    {
        static GameWorld active;

        private sealed class Collision : ModulePatch
        {
            protected override System.Reflection.MethodBase GetTargetMethod() =>
                AccessTools.Method(typeof(Shot), "HandleCollision");

            [PatchPrefix]
            static void Prefix(Shot __instance) => Impact(__instance);
        }

        static Collision collisionPatch;
        static bool enabled;
        static int generation;

        static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Plugin.Instance.StartCoroutine(WaitForWorld());
        }

        static readonly Dictionary<Player, Binding> Players = new Dictionary<Player, Binding>();
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static AssetBundle art;
        static readonly Dictionary<string, GameObject> Prefabs =
            new Dictionary<string, GameObject>();
        const string Tag = "_M7_TranAttack_ni_";

        static IEnumerator WaitForWorld()
        {
            int run = generation;
            for (int i = 0; enabled && run == generation && i < 18; i++)
            {
                ObserveWorld();
                if (active)
                    yield break;
                yield return new WaitForSecondsRealtime(.5f);
            }
        }

        internal static void Install()
        {
            collisionPatch = new Collision();
            var disable = Plugin.Instance.Config.Bind(
                "Effects",
                "Disable projectile effects",
                false,
                "Disable Prism projectile trails and impacts, including their collision and shot detection."
            );
            disable.SettingChanged += (s, e) => SetEnabled(!disable.Value);
            SetEnabled(!disable.Value);
        }

        static void SetEnabled(bool value)
        {
            if (enabled == value)
                return;
            enabled = value;
            generation++;
            if (value)
            {
                collisionPatch.Enable();
                SceneManager.sceneLoaded += SceneLoaded;
                Plugin.Instance.StartCoroutine(WaitForWorld());
            }
            else
            {
                SceneManager.sceneLoaded -= SceneLoaded;
                collisionPatch.Disable();
                Cleanup();
            }
        }

        internal static void ObserveWorld()
        {
            if (!enabled)
                return;
            var world = Singleton<GameWorld>.Instance;
            if (!world || active == world)
                return;
            Cleanup();
            active = world;
            active.OnPersonAdd += Person;
            GameWorld.OnDispose += Cleanup;
            if (active.RegisteredPlayers != null)
                foreach (var p in active.RegisteredPlayers)
                    Person(p);
        }

        static void Person(IPlayer who)
        {
            var player = who?.TryCast<Player>();
            if (!player || Players.ContainsKey(player))
                return;
            Players[player] = new Binding(player);
        }

        static void Cleanup()
        {
            if (active)
            {
                active.OnPersonAdd -= Person;
                GameWorld.OnDispose -= Cleanup;
            }
            foreach (var bind in Players.Values)
                bind.Dispose();
            Players.Clear();
            active = null;
        }

        sealed class Binding
        {
            readonly Player player;
            Player.FirearmController gun;

            public Binding(Player p)
            {
                player = p;
                p.OnHandsControllerChanged += Changed;
                Changed(null, p.HandsController);
            }

            void Changed(Player.AbstractHandsController old, Player.AbstractHandsController current)
            {
                if (gun != null)
                    gun.OnShot -= ShotFired;
                gun = current?.TryCast<Player.FirearmController>();
                if (gun?.Item?.StringTemplateId == Finish.Weapon)
                    gun.OnShot += ShotFired;
                else
                    gun = null;
            }

            public void Dispose()
            {
                if (player)
                    player.OnHandsControllerChanged -= Changed;
                if (gun != null)
                    gun.OnShot -= ShotFired;
            }

            void ShotFired()
            {
                if (gun == null)
                    return;
                Vector3 pos = gun.FireportPosition;
                Plugin.Instance.StartCoroutine(
                    Follow(gun.Item, active?.ClientBallisticCalculator, pos)
                );
            }
        }

        static IEnumerator Follow(
            EFT.InventoryLogic.Item item,
            IBallisticsCalculator calc,
            Vector3 origin
        )
        {
            int run = generation;
            if (calc == null)
                yield break;
            // OnShot can precede registration with the calculator within the same frame.
            Shot shot = null;
            for (int pass = 0; pass < 2 && shot == null; pass++)
            {
                if (run != generation)
                    yield break;
                float best = .025f;
                for (int i = calc.ActiveShotsCount - 1; i >= 0; i--)
                {
                    var s = calc.GetActiveShot(i);
                    if (s?.Weapon != item || s.FragmentIndex > 0)
                        continue;
                    float d = (s.StartPosition - origin).sqrMagnitude;
                    if (d < best && s.TimeSinceShot < .08f)
                    {
                        shot = s;
                        best = d;
                        break;
                    }
                }
                if (shot == null)
                    yield return null;
            }
            if (run != generation || shot == null)
                yield break;
            var material = EffectMaterial("Glow_01");
            if (!material)
                yield break;
            var pointFx = Spawn(
                "Bullet" + Tag + "Point_1P_Epic_HD",
                origin,
                shot.CurrentPosition - origin
            );
            var trailFx = Spawn(
                "Bullet" + Tag + "Trail_1P_Epic_HD",
                origin,
                shot.CurrentPosition - origin
            );
            int seed = shot.RandomSeed;
            var obj = new GameObject("Prism in-flight trail");
            var line = obj.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.startWidth = .008f;
            line.endWidth = .002f;
            line.startColor = new Color(.42f, .85f, 1, .72f);
            line.endColor = new Color(.85f, .38f, 1, .1f);
            line.positionCount = 2;
            line.SetPosition(0, origin);
            line.SetPosition(1, origin);
            float until = Time.time + 3;
            try
            {
                while (
                    run == generation
                    && active
                    && shot.Weapon == item
                    && shot.RandomSeed == seed
                    && !shot.IsShotFinished
                    && Time.time < until
                )
                {
                    var point = shot.CurrentPosition;
                    if (pointFx)
                        pointFx.transform.position = point;
                    if (trailFx)
                        trailFx.transform.position = point;
                    line.SetPosition(0, point);
                    line.SetPosition(1, Vector3.MoveTowards(point, origin, 1.5f));
                    yield return null;
                }
            }
            finally
            {
                Object.Destroy(obj);
                if (pointFx)
                    Object.Destroy(pointFx);
                if (trailFx)
                    Object.Destroy(trailFx);
            }
        }

        static void Impact(Shot __instance)
        {
            if (__instance.Weapon?.StringTemplateId != Finish.Weapon || !__instance.HitCollider)
                return;
            var pos = __instance.HitPoint;
            var normal = __instance.HitNormal;
            bool body = __instance.HitCollider.GetComponentInParent<Player>() != null;
            Spawn("Impact" + Tag + (body ? "Body" : "Generic") + "_Epic_HD", pos, normal);
            Spawn("Impact" + Tag + "Flash_Epic_HD", pos, normal);
        }

        internal static AssetBundle Art()
        {
            if (!art)
                art = AssetBundle
                    .GetAllLoadedAssetBundles()
                    .FirstOrDefault(b =>
                        b
                        && String.Equals(
                            b.name,
                            "hawks_prism_art.bundle",
                            StringComparison.OrdinalIgnoreCase
                        )
                    );
            return art;
        }

        static GameObject Spawn(string key, Vector3 at, Vector3 direction)
        {
            if (!Prefabs.TryGetValue(key, out var prefab) || !prefab)
            {
                var bundle = Art();
                if (!bundle)
                    return null;
                prefab = bundle
                    .LoadAsset(
                        "Assets/Generated/FX/P_" + key + ".prefab",
                        Il2CppInterop.Runtime.Il2CppType.Of<GameObject>()
                    )
                    ?.TryCast<GameObject>();
                if (!prefab)
                    return null;
                Prefabs[key] = prefab;
            }
            var q =
                direction.sqrMagnitude > .000001f
                    ? Quaternion.FromToRotation(Vector3.forward, direction)
                    : Quaternion.identity;
            var obj = Object.Instantiate(prefab, at, q);
            float tail = 0;
            foreach (var ps in obj.GetComponentsInChildren<ParticleSystem>())
            {
                var m = ps.main;
                tail = Mathf.Max(
                    tail,
                    m.startDelay.constantMax + m.duration + m.startLifetime.constantMax
                );
                if (!ps.isPlaying)
                    ps.Play(false);
            }
            Object.Destroy(obj, tail + .1f);
            return obj;
        }

        static Material EffectMaterial(string suffix)
        {
            if (Materials.TryGetValue(suffix, out var cached) && cached)
                return cached;
            if (!art)
                art = AssetBundle
                    .GetAllLoadedAssetBundles()
                    .FirstOrDefault(b =>
                        b
                        && b.name.Equals(
                            "hawks_prism_art.bundle",
                            StringComparison.OrdinalIgnoreCase
                        )
                    );
            if (!art)
                return null;
            var shader = art.LoadAsset(
                    "Assets/Prism/Pulse.shader",
                    Il2CppInterop.Runtime.Il2CppType.Of<Shader>()
                )
                ?.TryCast<Shader>();
            var tex = art.LoadAsset(
                    "Assets/Prism/FX/T_M7_TranAttack_ni_" + suffix + ".png",
                    Il2CppInterop.Runtime.Il2CppType.Of<Texture2D>()
                )
                ?.TryCast<Texture2D>();
            if (!shader || !tex)
                return null;
            var mat = new Material(shader) { mainTexture = tex };
            mat.SetFloat(
                "_MaskMode",
                suffix.StartsWith("Fire") || suffix.StartsWith("Mask") ? 1 : 0
            );
            Materials[suffix] = mat;
            return mat;
        }
    }
}
