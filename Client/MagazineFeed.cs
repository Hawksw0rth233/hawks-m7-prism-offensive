using System;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    // Only the two visible LOD renderers of a Prism magazine receive this component.
    internal sealed class MagazineFeed : MonoBehaviour
    {
        public MagazineFeed(System.IntPtr pointer)
            : base(pointer) { }

        private Magazine magazine;
        private MagazinePose pose;
        private int lastCount;

        internal static void Bind(GameObject model, Magazine magazine)
        {
            foreach (var mesh in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mesh.sharedMesh || mesh.sharedMesh.name != "mag")
                    continue;
                var body = mesh.transform;
                string lod = body.name.Substring(
                    body.name.LastIndexOf("_LOD", StringComparison.Ordinal)
                );
                var follower = body.Find("prism_follower" + lod);
                var spring = body.Find("prism_spring" + lod);
                var guide = body.Find("prism_guide" + lod);
                if (!follower || !spring || !guide)
                    continue;
                var feed = body.GetComponent<MagazineFeed>()
                    ?? body.gameObject.AddComponent<MagazineFeed>();
                // The pose belongs to this LOD, independently of the item renting it.
                feed.pose ??= new MagazinePose(spring, follower, guide);
                feed.magazine = magazine;
                feed.lastCount = -1;
                feed.RefreshPose();
            }
        }

        private void OnDestroy() => pose?.Release();

        private void OnWillRenderObject() => RefreshPose();

        private void RefreshPose()
        {
            if (magazine == null || magazine.Count == lastCount)
                return;
            int count = magazine.Count;
            pose.Apply(count);
            lastCount = count;
        }
    }
}
