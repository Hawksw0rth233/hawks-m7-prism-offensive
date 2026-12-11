using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class LongMagazineFeed : MonoBehaviour
    {
        static readonly float[] Lift =
        {
            0.153254494f,
            0.151634494f,
            0.140589726f,
            0.139555676f,
            0.128515840f,
            0.127481789f,
            0.116441953f,
            0.115407902f,
            0.104368067f,
            0.103334016f,
            0.092294180f,
            0.091260129f,
            0.080220293f,
            0.079186243f,
            0.068146407f,
            0.067112356f,
            0.056072520f,
            0.055038548f,
            0.043998633f,
            0.042964741f,
            0.031924747f,
            0.030890854f,
            0.019850860f,
            0.018816968f,
            0.007776974f,
            0.006743081f,
            -0.004296913f,
            -0.005330805f,
            -0.016370800f,
            -0.017404692f,
            -0.028444528f,
        };
        static readonly float[] Scale =
        {
            3.948445309f,
            3.916942004f,
            3.702160113f,
            3.682051460f,
            3.467365468f,
            3.447256815f,
            3.232570823f,
            3.212462170f,
            2.997776178f,
            2.977667525f,
            2.762981533f,
            2.742872881f,
            2.528186888f,
            2.508078236f,
            2.293392243f,
            2.273283591f,
            2.058597599f,
            2.038490485f,
            1.823802954f,
            1.803697381f,
            1.589008309f,
            1.568902736f,
            1.354213664f,
            1.334108091f,
            1.119419019f,
            1.099313446f,
            0.884624374f,
            0.864518801f,
            0.649829729f,
            0.629724157f,
            0.415038164f,
        };
        Transform spring,
            follower;
        Magazine mag;
        int last = -1;

        internal static void Bind(GameObject model, Magazine item)
        {
            foreach (var m in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (m.sharedMesh?.name != "longMag")
                    continue;
                string lod = m.name.Substring(
                    m.name.LastIndexOf("_LOD", System.StringComparison.Ordinal)
                );
                var feed = m.GetComponent<LongMagazineFeed>()
                    ?? m.gameObject.AddComponent<LongMagazineFeed>();
                feed.spring = m.transform.Find("prism_longSpring" + lod);
                feed.follower = m.transform.Find("prism_longFollower" + lod);
                feed.mag = item;
                feed.last = -1;
                feed.LateUpdate();
            }
        }

        void LateUpdate()
        {
            if (mag == null || !spring || !follower || last == mag.Count)
                return;
            last = mag.Count;
            float lift = Lift[Mathf.Clamp(last, 0, Lift.Length - 1)];
            follower.localPosition = Vector3.forward * lift;
            spring.localScale = new Vector3(1, 1, Scale[Mathf.Clamp(last, 0, Scale.Length - 1)]);
        }
    }
}
