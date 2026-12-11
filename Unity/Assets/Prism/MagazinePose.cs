using UnityEngine;

namespace Hawks.Prism.Client
{
    public struct MagazinePose
    {
        private readonly Transform spring,
            follower,
            guide;

        public MagazinePose(Transform spring, Transform follower, Transform guide)
        {
            this.spring = spring;
            this.follower = follower;
            this.guide = guide;
        }

        public void Apply(int count)
        {
            Vector3 pose = FeedGeometry.Poses[Mathf.Clamp(count, 0, FeedGeometry.Poses.Length - 1)];
            follower.localPosition = Vector3.forward * pose.x;
            spring.localScale = new Vector3(1f, 1f, pose.y);
            guide.localPosition = Vector3.forward * (FeedGeometry.GuideTop + pose.x);
            guide.localScale = new Vector3(1f, 1f, pose.z);
        }
    }
}
