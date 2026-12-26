using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class SourceHologram : MonoBehaviour
    {
        public SourceHologram(System.IntPtr pointer)
            : base(pointer) { }

        Weapon weapon;
        bool upperScreen;
        int? kills;
        float nextCountRead;
        GameObject overlay;
        MeshRenderer[] displays;
        Texture digitAtlas;
        bool hasCounter;
        bool recordPanel;
        readonly List<KeyValuePair<MeshRenderer, int>> glassSlots =
            new List<KeyValuePair<MeshRenderer, int>>();
        readonly MaterialPropertyBlock glassValues = new MaterialPropertyBlock();

        void WritePanel(int value)
        {
            foreach (var slot in glassSlots)
            {
                if (!slot.Key)
                    continue;
                slot.Key.GetPropertyBlock(glassValues, slot.Value);
                glassValues.SetFloat("_KillRecord", value);
                if (digitAtlas)
                    glassValues.SetTexture("_KillDigits", digitAtlas);
                slot.Key.SetPropertyBlock(glassValues, slot.Value);
            }
        }

        void OnDisable()
        {
            WritePanel(-1);
        }

        MaterialPropertyBlock values;
        float started,
            inspectStart;
        bool wasInspecting;
        float receiverTextAlpha = 1f;
        static readonly int Tint = Shader.PropertyToID("_Color");
        static readonly Dictionary<string, float[][]> Tracks = LoadTracks();

        static Dictionary<string, float[][]> LoadTracks()
        {
            using (
                var stream = typeof(SourceHologram).Assembly.GetManifestResourceStream(
                    "Prism.inspect-fade"
                )
            )
            using (var reader = new StreamReader(stream))
                return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, float[][]>>(
                    reader.ReadToEnd()
                );
        }

        float[][] track;

        static float Sample(float[][] keys, float time)
        {
            for (int i = 1; i < keys.Length; i++)
            {
                if (time <= keys[i][0])
                    return Mathf.Lerp(
                        keys[i - 1][1],
                        keys[i][1],
                        Mathf.InverseLerp(keys[i - 1][0], keys[i][0], time)
                    );
            }
            return keys[keys.Length - 1][1];
        }

        int lastState = -1;

        internal void Bind(string kind, Weapon receiver, TemplateCatalog row, bool spearXL = false)
        {
            weapon = receiver;
            upperScreen = kind == "upper";
            nextCountRead = 0;
            hasCounter = row.HasKillCounter;
            recordPanel = kind == "lower";
            if (recordPanel)
            {
                WritePanel(-1);
                glassSlots.Clear();
                foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (renderer.GetComponent<MeshFilter>()?.sharedMesh?.name != "lower")
                        continue;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        if (
                            materials[i]
                            && materials[i].name.StartsWith("Rec_AR_MCX_044_TranAttack_ni_Glass")
                            && materials[i].HasProperty("_KillRecord")
                        )
                            glassSlots.Add(new KeyValuePair<MeshRenderer, int>(renderer, i));
                }
            }
            if (recordPanel)
            {
                var upperUi = Effects
                    .Art()
                    ?.LoadAsset(
                        "Assets/Generated/PrismUI_upper.prefab",
                        Il2CppInterop.Runtime.Il2CppType.Of<GameObject>()
                    )
                    ?.TryCast<GameObject>();
                if (upperUi)
                    digitAtlas = upperUi
                        .transform.Find("Number")
                        .GetComponent<MeshRenderer>()
                        .sharedMaterial.mainTexture;
                weapon = receiver;
                return;
            }
            bool enabled =
                receiver != null
                && receiver.StringTemplateId == Finish.Weapon
                && row.Group != 11358;
            if (enabled && !overlay)
            {
                var frame = GetComponentsInChildren<MeshFilter>(true)
                    .FirstOrDefault(m => m.sharedMesh?.name == kind);
                var prefab = Effects
                    .Art()
                    ?.LoadAsset(
                        "Assets/Generated/PrismUI_" + kind + ".prefab",
                        Il2CppInterop.Runtime.Il2CppType.Of<GameObject>()
                    )
                    ?.TryCast<GameObject>();
                if (!frame || !prefab)
                    return;
                overlay = Instantiate(prefab, frame.transform, false);
                if (spearXL)
                {
                    // Keep the HUD clear of the broader shoulders and above the XL floorplate.
                    overlay.transform.localScale = new Vector3(1.49f, 1f, .90f);
                }
                foreach (var t in overlay.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = frame.gameObject.layer;
                displays = overlay.GetComponentsInChildren<MeshRenderer>(true);
                if (kind == "guard")
                    foreach (var display in displays)
                        if (display.name == "Han")
                            display.gameObject.SetActive(false);

                values = new MaterialPropertyBlock();
            }
            if (enabled && overlay && kind == "guard")
                foreach (var display in displays)
                    if (display.name == "Number")
                        InspectExtras.SetRing(display, row.Id == TemplateCatalog.Unit01);
            if (overlay)
                overlay.SetActive(enabled);
            lastState = -1;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (weapon == null)
                return;
            var current = PrismCartridges.HeldWeapon(transform) ?? weapon;
            if (recordPanel)
            {
                if (hasCounter && digitAtlas && Time.unscaledTime >= nextCountRead)
                {
                    nextCountRead = Time.unscaledTime + 5f;
                    var source = Plugin.Receiver(current);
                    var world = Singleton<GameWorld>.Instance;
                    kills =
                        source == null
                            ? null
                            : PrismDisplay.Count(
                                source.Id.ToString(),
                                world
                                    && world.MainPlayer
                                    && !(
                                        world.MainPlayer?.TryCast<HideoutPlayer>() is HideoutPlayer
                                    )
                            );
                    WritePanel(kills ?? -1);
                }

                return;
            }
            if (!overlay || !overlay.activeSelf)
                return;
            var mag = current.GetCurrentMagazine();
            int count = mag?.Count ?? 0;
            var controller =
                Singleton<GameWorld>.Instance?.MainPlayer?.HandsController?.TryCast<Player.FirearmController>();
            int state =
                controller != null
                && controller.Item?.Pointer == current.Pointer
                && controller.IsInReloadOperation()
                    ? 1
                : count == 0 ? 2
                : 0;
            if (state != lastState)
            {
                started = Time.time;
                lastState = state;
            }
            values.SetFloat("_Elapsed", Time.time - started);
            values.SetFloat("_State", state);
            values.SetFloat("_Count", count);
            values.SetFloat("_RPM", current.FireRate);
            values.SetFloat("_Auto", current.SelectedFireMode == Weapon.EFireMode.fullauto ? 1 : 0);
            bool inspecting =
                controller != null
                && controller.Item?.Pointer == current.Pointer
                && controller.CurrentHandsOperation?.TryCast<Player.FirearmController.UtilityOperation>()
                    is Player.FirearmController.UtilityOperation op
                && op._utilityOperationType
                    == Player.FirearmController.UtilityOperation.EUtilityType.ExamineWeapon;
            if (inspecting && !wasInspecting)
            {
                inspectStart = Time.time;
                track = Tracks[count == 0 ? "Empty" : "Inspect"];
            }
            if (inspecting)
                receiverTextAlpha = Sample(track, Time.time - inspectStart);
            else if (track != null)
            {
                // EFT can finish the inspect before the original clip. Continue
                // from the current opacity along the source's final linear ramp.
                float duration = track[track.Length - 1][0] - track[track.Length - 2][0];
                receiverTextAlpha = Mathf.MoveTowards(
                    receiverTextAlpha,
                    1f,
                    Time.deltaTime / duration
                );
            }
            wasInspecting = inspecting;
            float fade = inspecting ? receiverTextAlpha : 1f;
            foreach (var r in displays)
            {
                var color = r.sharedMaterial.GetVector(Tint);
                color.w *= r.name == "Rec" ? receiverTextAlpha : fade;
                values.SetFloat("_ScreenNumber", upperScreen && r.name == "Number" ? count : -1);
                values.SetVector(Tint, color);
                r.SetPropertyBlock(values);
            }
        }
    }
}
