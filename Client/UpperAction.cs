using System.Linq;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class UpperAction : MonoBehaviour
    {
        public UpperAction(System.IntPtr pointer)
            : base(pointer) { }

        private Transform[] parts;
        private Vector3[] positions;
        private Quaternion[] rotations;
        private Transform mount,
            bolt,
            carrier;
        private Transform chargeDriver,
            handleSeat;
        private Vector3 handleRest;
        private bool movedHandle;

        // One axial displacement per native clip frame, in micrometres from rest.
        private static readonly System.Collections.Generic.Dictionary<int, float[]> TravelCurves =
            LoadTravel();

        private static System.Collections.Generic.Dictionary<int, float[]> LoadTravel()
        {
            using (
                var reader = new System.IO.StreamReader(
                    typeof(UpperAction).Assembly.GetManifestResourceStream("Prism.charge-travel")
                )
            )
                return reader
                    .ReadToEnd()
                    .Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.TrimEnd().Split('\t'))
                    .ToDictionary(
                        row => Animator.StringToHash(row[0]),
                        row => row[1].Split(' ').Select(x => int.Parse(x) * .000001f).ToArray()
                    );
        }

        private static float SampleTravel(int state, float time)
        {
            if (!TravelCurves.TryGetValue(state, out var curve))
                return 0;
            float frame = Mathf.Clamp01(time) * (curve.Length - 1);
            int start = (int)frame;
            return Mathf.Lerp(
                curve[start],
                curve[Mathf.Min(start + 1, curve.Length - 1)],
                frame - start
            );
        }

        private static float ChamberMotion(
            EFT.Player.FirearmController controller,
            out float travel,
            out float mountWeight
        )
        {
            travel = 0;
            mountWeight = 0;
            var animator = controller.FirearmsAnimator?.Animator;
            if (animator == null)
                return 0;
            int layer = animator.GetLayerIndex("Hands");
            if (layer < 0)
                return 0;
            bool Matches(int state) =>
                TravelCurves.ContainsKey(state)
                && (
                    controller.Weapon.MalfState.State
                        != EFT.InventoryLogic.Weapon.EMalfunctionState.None
                    || (state != OrdinaryCheck && state != CaughtCheck)
                );
            var current = animator.GetCurrentAnimatorStateInfo(layer);
            travel = SampleTravel(current.shortNameHash, current.normalizedTime);
            mountWeight = TravelCurves.ContainsKey(current.shortNameHash) ? 1f : 0f;
            float grip = Matches(current.shortNameHash) ? 1f : 0f;
            if (!animator.IsInTransition(layer))
                return grip;
            var next = animator.GetNextAnimatorStateInfo(layer);
            // The EFT Unity wrapper throws for transition progress; query its backing Animator.
            float blend = animator?.TryCast<AnimationSystem.UnityAnimatorWrapper>()
                is AnimationSystem.UnityAnimatorWrapper unity
                ? unity.Animator.GetAnimatorTransitionInfo(layer).normalizedTime
                : animator.GetTransitionNormalizedTime(layer);
            mountWeight = Mathf.Lerp(
                mountWeight,
                TravelCurves.ContainsKey(next.shortNameHash) ? 1f : 0f,
                blend
            );
            travel = Mathf.Lerp(
                travel,
                SampleTravel(next.shortNameHash, next.normalizedTime),
                blend
            );
            return Mathf.Lerp(grip, Matches(next.shortNameHash) ? 1f : 0f, blend);
        }

        private static readonly int OrdinaryCheck = Animator.StringToHash("CHECK CHAMBER"),
            CaughtCheck = Animator.StringToHash("CHECK CHAMBER CATCHED");
        private Transform arm,
            elbow,
            palm,
            index,
            middle;
        private Quaternion armRest,
            elbowRest,
            palmRest;
        private bool adjustedArm;

        // SPEAR idle minus M4 check-clip attachment positions, in parent space.
        private static readonly Vector3 ReceiverCorrection = new Vector3(
            -.0000342f,
            -.0122053f,
            -.0002264f
        );
        private static readonly Vector3 MagazineCorrection = new Vector3(
            -.0001321f,
            .0466053f,
            -.0246826f
        );
        private Transform magazineMount,
            gripMount;
        private static readonly Vector3 GripSeat = new Vector3(.0000131f, -.2796634f, -.0523338f);
        private Vector3 gripBefore;
        private Vector3 receiverBefore,
            magazineBefore;
        private bool adjustedMounts;

        private void Update() => RestorePose();

        private void OnDisable() => RestorePose();

        private void RestorePose()
        {
            ResetHandle();
            RestoreArm();
            if (!adjustedMounts)
                return;
            if (mount)
                mount.localPosition = receiverBefore;
            if (magazineMount)
                magazineMount.localPosition = magazineBefore;
            if (gripMount)
                gripMount.localPosition = gripBefore;
            adjustedMounts = false;
        }

        private void CorrectMounts(float weight)
        {
            if (weight <= 0 || !mount)
                return;
            receiverBefore = mount.localPosition;
            mount.localPosition = receiverBefore + ReceiverCorrection * weight;
            if (magazineMount)
            {
                magazineBefore = magazineMount.localPosition;
                magazineMount.localPosition = magazineBefore + MagazineCorrection * weight;
            }
            if (gripMount)
            {
                gripBefore = gripMount.localPosition;
                gripMount.localPosition = Vector3.Lerp(gripBefore, GripSeat, weight);
            }
            adjustedMounts = true;
        }

        private void RestoreArm()
        {
            if (!adjustedArm)
                return;
            if (arm && elbow && palm)
            {
                arm.localRotation = armRest;
                elbow.localRotation = elbowRest;
                palm.localRotation = palmRest;
            }
            adjustedArm = false;
        }

        private void AlignGrip(float weight)
        {
            if (!arm || !elbow || !palm || !index || !middle || weight <= 0)
                return;
            var root = chargeDriver.parent;
            var fingers = root.InverseTransformPoint((index.position + middle.position) * .5f);
            // Centre of the Colt left gripping wing, measured in the animation driver frame.
            var wing = new Vector3(-.024f, chargeDriver.localPosition.y - .00995f, .02099f);
            float contact =
                1f
                - Mathf.SmoothStep(
                    0,
                    1,
                    Mathf.InverseLerp(.025f, .075f, Vector3.Distance(fingers, wing))
                );
            if (contact <= 0)
                return;
            var target =
                palm.position + root.TransformVector(Vector3.up * (.047845f * contact * weight));
            var shoulder = arm.position;
            var span = target - shoulder;
            float a = Vector3.Distance(shoulder, elbow.position),
                b = Vector3.Distance(elbow.position, palm.position);
            float d = Mathf.Clamp(span.magnitude, Mathf.Abs(a - b) + .00001f, a + b - .00001f);
            var axis = span.normalized;
            var bend = Vector3.ProjectOnPlane(elbow.position - shoulder, axis);
            if (d < .0001f || bend.sqrMagnitude < 1e-10f)
                return;
            float along = (a * a - b * b + d * d) / (2 * d);
            var joint =
                shoulder
                + axis * along
                + bend.normalized * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            armRest = arm.localRotation;
            elbowRest = elbow.localRotation;
            palmRest = palm.localRotation;
            var orientation = palm.rotation;
            arm.rotation =
                Quaternion.FromToRotation(elbow.position - shoulder, joint - shoulder)
                * arm.rotation;
            elbow.rotation =
                Quaternion.FromToRotation(
                    palm.position - elbow.position,
                    shoulder + axis * d - elbow.position
                ) * elbow.rotation;
            palm.rotation = orientation;
            adjustedArm = true;
        }

        private EFT.Player.FirearmController firearm;

        private void ResetHandle()
        {
            if (movedHandle && handleSeat)
                handleSeat.localPosition = handleRest;
            movedHandle = false;
        }

        private void Awake()
        {
            // Only the direct receiver socket is the Prism rail. Legacy SPEAR
            // side-handle bones can be posed independently by the weapon animator.
            handleSeat = GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t =>
                    t.name == "mod_charge"
                    && t.parent
                    && t.parent.Find("reciever_mcx_sig_spear_upper_LOD0")
                );
            if (handleSeat)
                handleRest = handleSeat.localPosition;
            parts = GetComponentsInChildren<Transform>(true)
                .Where(t =>
                    t.name.StartsWith("prism_bolt_LOD") || t.name.StartsWith("prism_carrier_LOD")
                )
                .ToArray();
            positions = parts.Select(t => t.localPosition).ToArray();
            rotations = parts.Select(t => t.localRotation).ToArray();
        }

        private void LateUpdate()
        {
            var parent = transform.parent;
            while (parent && parent.name != "mod_reciever" && parent.name != "weapon")
                parent = parent.parent;
            if (parent && parent.name != "mod_reciever")
                parent = null;
            if (parent != mount)
            {
                mount = parent;
                bolt = carrier = chargeDriver = null;
                firearm = null;
                var root = mount;
                while (root && root.name != "weapon")
                    root = root.parent;

                if (root)
                {
                    magazineMount = root.Find("mod_magazine");
                    gripMount = root.Find("mod_pistol_grip");
                    chargeDriver = root.Find("mod_charge");
                    var skeleton = root.GetComponentInParent<Animator>();
                    var bones = skeleton
                        ? skeleton.GetComponentsInChildren<Transform>(true)
                        : new Transform[0];
                    Transform Bone(string name) => System.Array.Find(bones, t => t.name == name);
                    arm = Bone("Base HumanLUpperarm");
                    elbow = Bone("Base HumanLForearm1");
                    palm = Bone("Base HumanLPalm");
                    index = Bone("Base HumanLDigit22");
                    middle = Bone("Base HumanLDigit32");

                    var nodes = root.GetComponentsInChildren<Transform>(true);
                    bolt = nodes.FirstOrDefault(t => t.name == "spear_bolt_LOD0");
                    carrier = nodes.FirstOrDefault(t => t.name == "spear_bolt_carrier_LOD0");
                }
            }
            var holder = Comfort.Common.Singleton<EFT.GameWorld>.Instance?.MainPlayer;
            firearm = holder?.HandsController?.TryCast<EFT.Player.FirearmController>();
            float distance = 0,
                mountWeight = 0;
            float grip =
                chargeDriver
                && firearm != null
                && transform.IsChildOf(firearm.ControllerGameObject.transform)
                    ? ChamberMotion(firearm, out distance, out mountWeight)
                    : 0f;
            CorrectMounts(mountWeight);
            Vector3 boltTravel =
                distance > 0
                    ? chargeDriver.parent.TransformVector(Vector3.up * distance)
                    : Vector3.zero;
            if (handleSeat && distance > 0)
            {
                handleSeat.localPosition =
                    handleRest + handleSeat.parent.InverseTransformVector(boltTravel);
                movedHandle = true;
            }
            if (grip > 0)
                AlignGrip(grip);
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                var driver = part.name.StartsWith("prism_bolt_") ? bolt : carrier;
                if (driver)
                    part.SetPositionAndRotation(driver.position + boltTravel, driver.rotation);
                else
                    part.SetLocalPositionAndRotation(positions[i], rotations[i]);
            }
        }
    }
}
