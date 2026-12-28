using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell.Safety
{
    /// <summary>Turns the risk level into a speed override on the existing robot and gripper.</summary>
    public class SafetyResponse : MonoBehaviour
    {
        public RobotJointController robot;
        public GripperController gripper;
        [Range(0.1f, 0.9f)] public float reducedSpeed = 0.4f;
        public float releaseDelay = 1f;

        readonly SafetyLatch latch = new SafetyLatch();
        public RiskLevel Level { get { return latch.Level; } }

        public void Apply(RiskLevel measured, float dt)
        {
            latch.ReleaseDelay = releaseDelay;
            RiskLevel level = latch.Update(measured, dt);
            robot.SafetyFactor = level == RiskLevel.High ? 0f : level == RiskLevel.Medium ? reducedSpeed : 1f;
            if (gripper != null) gripper.SafetyHalted = level == RiskLevel.High;
        }

        void OnDisable()
        {
            if (robot != null) robot.SafetyFactor = 1f;
            if (gripper != null) gripper.SafetyHalted = false;
        }
    }
}
