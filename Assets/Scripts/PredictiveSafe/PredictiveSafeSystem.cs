using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell.Safety
{
    /// <summary>
    /// Entry point (one scene object). Attaches the worker components to the EXISTING worker and runs
    /// track -> predict -> assess -> respond -> draw in a fixed order each frame.
    /// </summary>
    public class PredictiveSafeSystem : MonoBehaviour
    {
        [Header("Existing scene objects")]
        public RobotJointController robotController;
        public GripperController gripper;
        public Animator worker;
        public AnimationClip walkClip, runClip;

        [Header("Prediction")]
        public float horizon = 3f;
        public float step = 0.1f;

        public bool Ready { get; private set; }
        public HumanTracker Human { get; private set; }
        public RobotTracker Robot { get; private set; }
        public SafetyResponse Response { get; private set; }
        public RiskVisualizer Visuals { get; private set; }
        public RobotJointController RobotController { get { return robotController; } }
        public RiskResult Result { get; private set; }

        void Start()
        {
            if (robotController == null) robotController = FindAnyObjectByType<RobotJointController>();
            if (worker == null)
            {
                GameObject w = GameObject.Find("construction-worker-rigged");
                if (w != null) worker = w.GetComponent<Animator>();
            }
            if (robotController == null || worker == null)
            {
                Debug.LogError("[PredictiveSafe] Assign Robot Controller and Worker on the PredictiveSafe object. System disabled.");
                enabled = false; return;
            }
            if (gripper == null) gripper = robotController.GetComponentInChildren<GripperController>();

            GameObject go = worker.gameObject;
            var wa = Ensure<WorkerAnimator>(go);
            if (walkClip != null) wa.walkClip = walkClip;
            if (runClip != null) wa.runClip = runClip;
            Ensure<HumanMovement>(go);
            Human = Ensure<HumanTracker>(go);

            Robot = Ensure<RobotTracker>(gameObject); Robot.robot = robotController;
            Response = Ensure<SafetyResponse>(gameObject); Response.robot = robotController; Response.gripper = gripper;
            Visuals = Ensure<RiskVisualizer>(gameObject);
            Ensure<SafetyDashboard>(gameObject).system = this;
            Ready = true;
        }

        static T Ensure<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        void Update()
        {
            if (!Ready) return;
            float dt = Time.deltaTime;
            float stepSize = Mathf.Max(0.05f, step);
            int steps = Mathf.Max(1, Mathf.RoundToInt(horizon / stepSize));

            Human.Tick(dt);
            Robot.Tick(dt);
            Vector3 p = Human.Position, v = Human.Velocity;
            Vec3[] humanPath = RiskModel.PredictHuman(new Vec3(p.x, p.y, p.z), new Vec3(v.x, 0, v.z), Human.TurnRate, steps, stepSize);
            Vec3[][] robotPath = Robot.Predict(steps, stepSize);
            Result = RiskModel.Evaluate(humanPath, robotPath, p.y, stepSize);
            Response.Apply(RiskModel.Classify(Result.Score), dt);
            Visuals.Draw(Human, humanPath, robotPath, Result, Response.Level, stepSize, robotController.transform.position);
        }
    }
}
