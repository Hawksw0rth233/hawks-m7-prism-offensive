using UnityEngine;

namespace Hawks.Prism.Client
{
    public sealed class MagazinePose
    {
        private readonly SpringTravel travel;
        private readonly Transform follower,
            guide;

        public MagazinePose(Transform spring, Transform follower, Transform guide)
        {
            travel = new SpringTravel(spring);
            this.follower = follower;
            this.guide = guide;
        }

        internal void Release() => travel?.Release();

        public void Apply(int count)
        {
            Vector3 pose = FeedGeometry.Poses[Mathf.Clamp(count, 0, FeedGeometry.Poses.Length - 1)];
            follower.localPosition = Vector3.forward * pose.x;
            travel.Apply(pose.y);
            guide.localPosition = Vector3.forward * (FeedGeometry.GuideTop + pose.x);
            guide.localScale = new Vector3(1f, 1f, pose.z);
        }
    }
}
