using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.Prism.Client
{
    internal sealed class LongMagazineFeed : MonoBehaviour
    {
        public LongMagazineFeed(System.IntPtr pointer)
            : base(pointer) { }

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
        static readonly float[] SpearLift =
        {
            0.175724502f,
            0.164912502f,
            0.159518002f,
            0.153907001f,
            0.148512002f,
            0.142901501f,
            0.137506502f,
            0.131896503f,
            0.126501501f,
            0.120890502f,
            0.115496002f,
            0.109885503f,
            0.104490504f,
            0.098879501f,
            0.093484998f,
            0.087874003f,
            0.082479499f,
            0.077034503f,
            0.076868996f,
            0.071474001f,
            0.071317002f,
            0.066028997f,
            0.065862998f,
            0.060468502f,
            0.060311005f,
            0.055023506f,
            0.054857999f,
            0.049463004f,
            0.049305499f,
            0.044018000f,
            0.043853000f,
            0.038457498f,
            0.038300008f,
            0.033012494f,
            0.032847509f,
            0.027452007f,
            0.027295008f,
            0.022007003f,
            0.021842003f,
            0.016446993f,
            0.016289487f,
            0.011002004f,
            0.010836497f,
            0.005534008f,
            0.005283996f,
            0.000000000f,
        };
        internal const string SpearId = "3ca52286cfec79306b530e30";
        static readonly float[] SpearScale =
        {
            15.288778402f,
            14.409616557f,
            13.970970756f,
            13.514720529f,
            13.076034157f,
            12.619824520f,
            12.181138148f,
            11.724969405f,
            11.286282730f,
            10.830032654f,
            10.391386873f,
            9.935177388f,
            9.496491015f,
            9.040240637f,
            8.601594552f,
            8.145344780f,
            7.706698695f,
            7.263946881f,
            7.250488907f,
            6.811802838f,
            6.799036726f,
            6.369050417f,
            6.355552459f,
            5.916906980f,
            5.904100277f,
            5.474155166f,
            5.460697193f,
            5.022011123f,
            5.009203814f,
            4.579258703f,
            4.565841926f,
            4.127114660f,
            4.114308563f,
            3.684362240f,
            3.670946675f,
            3.232219408f,
            3.219453296f,
            2.789466988f,
            2.776050211f,
            2.337362930f,
            2.324555622f,
            1.894611722f,
            1.881153748f,
            1.449989701f,
            1.429660370f,
            1.000000000f,
        };
        SpringTravel travel;

        private void OnDestroy() => travel?.Release();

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
            if (mag == null || !spring || !follower)
                return;
            int current = PrismCartridges.RoundCount(transform, mag);
            if (last == current)
                return;
            last = current;
            int count = Mathf.Clamp(last, 0, Lift.Length - 1);
            float lift = Lift[count];
            float scale = Scale[count];
            if (mag.StringTemplateId == SpearId)
            {
                int row = Mathf.Clamp(last, 0, 45);
                lift = SpearLift[row];
                scale = SpearScale[row];
            }
            follower.localPosition = Vector3.forward * lift;
            (travel ??= new SpringTravel(spring)).Apply(scale);
        }
    }
}
