using System.Collections;
using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell
{
    /// <summary>
    /// Orchestrates the whole automatic cycle and implements START / STOP / RESET / HOME.
    ///
    /// Cycle: wait for part at pickup sensor -> belt pauses -> MoveJ above part -> MoveL down -> close gripper ->
    /// attach part -> MoveL up -> MoveJ above pallet cell -> MoveL down -> release + open gripper -> MoveL up ->
    /// MoveJ home -> belt resumes -> repeat. All arm motion is joint-space playback of IK-planned trajectories.
    /// </summary>
    public class PickPlaceController : MonoBehaviour
    {
        public RobotJointController robot;
        public RobotInverseKinematics ik;
        public GripperController gripper;
        public ConveyorController conveyor;
        public ObjectSpawner spawner;
        public PickupSensor sensor;
        public PlacementStation station;
        public WorkcellStatus status;

        [Range(0.2f, 1f)] public float speedScale = 0.55f;
        public float approachHeight = (float)CellLayout.ApproachHeight;
        public Vector3 jawDirection = Vector3.right;   // jaws close along world X (across the belt)

        Coroutine cycle, homing;
        bool halted;
        bool beltHold;            // belt paused because the robot is working on a part
        bool failed;
        PartCube held;

        void Start()
        {
            robot.SetHome();
            gripper.SetOpenImmediate();
            Idle("Standby - press START");
        }

        /// <summary>True while an automatic cycle or a homing move owns the robot.</summary>
        public bool IsBusy { get { return cycle != null || homing != null; } }

        // ------------------------------------------------------------------------------ operator commands
        public void PressStart()
        {
            if (status.System == SystemState.Error) { status.LastMessage = "Fault active - press RESET first"; return; }
            if (homing != null) { StopCoroutine(homing); homing = null; robot.CancelMotion(); }
            SetHalted(false);
            status.System = SystemState.Running;
            status.LastMessage = "";
            if (cycle == null) cycle = StartCoroutine(CycleLoop());
        }

        public void PressStop()
        {
            SetHalted(true);
            status.System = SystemState.Stopped;
            status.Operation = "STOPPED - press START to resume";
        }

        public void PressHome()
        {
            if (cycle != null) { StopCoroutine(cycle); cycle = null; }
            if (homing != null) { StopCoroutine(homing); homing = null; }
            robot.CancelMotion(); gripper.CancelMotion();
            SetHalted(false);
            beltHold = false;
            status.System = SystemState.Standby;
            status.LastMessage = "";
            homing = StartCoroutine(HomeRoutine());
        }

        public void PressReset()
        {
            StopAllCoroutines();
            cycle = null; homing = null;
            robot.CancelMotion(); gripper.CancelMotion();
            SetHalted(false);
            beltHold = false; failed = false; held = null;
            conveyor.ClearRiders(); conveyor.SetRunning(false);
            sensor.Clear();
            PartCube.DestroyAll();
            station.ClearPallet();
            spawner.ResetSpawner(); spawner.Active = false;
            gripper.SetOpenImmediate();
            robot.SetHome();
            status.PlacedCount = 0;
            status.System = SystemState.Standby;
            Idle("Standby - press START");
        }

        // ------------------------------------------------------------------------------ helpers
        void SetHalted(bool h) { halted = h; robot.Halted = h; gripper.Halted = h; }

        void Idle(string op) { status.Operation = op; status.LastMessage = ""; }

        void Fail(string message)
        {
            failed = true;
            status.System = SystemState.Error;
            status.Operation = "FAULT";
            status.LastMessage = message;
            Debug.LogError("[GoFa] " + message);
        }

        bool AtHome()
        {
            return GoFaModel.JointDistance(robot.Angles, robot.HomeAngles()) < 0.01;
        }

        IEnumerator HomeRoutine()
        {
            status.Operation = "Returning to home position";
            JointTrajectory t = ik.PlanJoints(robot.Angles, robot.HomeAngles(), speedScale);
            yield return robot.Play(t);
            homing = null;
            status.Operation = "Standby - robot at home";
        }

        IEnumerator MoveToolDown(Vector3 world, string op)
        {
            status.Operation = op;
            JointTrajectory t; double[] qe; string err;
            if (!ik.PlanToolDown(robot.Angles, world, jawDirection, speedScale, out t, out qe, out err)) { Fail(err); yield break; }
            yield return robot.Play(t);
        }

        IEnumerator MoveLine(Vector3 world, string op)
        {
            status.Operation = op;
            JointTrajectory t; double[] qe; string err;
            if (!ik.PlanLinear(robot.Angles, world, speedScale * 0.8f, out t, out qe, out err)) { Fail(err); yield break; }
            yield return robot.Play(t);
        }

        IEnumerator MoveHome(string op)
        {
            status.Operation = op;
            JointTrajectory t = ik.PlanJoints(robot.Angles, robot.HomeAngles(), speedScale);
            yield return robot.Play(t);
        }

        // ------------------------------------------------------------------------------ main cycle
        IEnumerator CycleLoop()
        {
            Vector3 up = Vector3.up * approachHeight;
            while (true)
            {
                if (held == null)
                {
                    // ---------------- PICK ----------------
                    if (!gripper.IsOpen) yield return gripper.Open();
                    status.Operation = "Conveyor running - waiting for part";
                    while (sensor.Detected == null) yield return null;
                    PartCube part = sensor.Detected;
                    beltHold = true;                                    // conveyor pauses for the pick
                    Vector3 pick = sensor.pickPoint;

                    yield return MoveToolDown(pick + up, "Moving to pickup position");
                    if (failed) { cycle = null; yield break; }
                    yield return MoveLine(pick, "Lowering gripper onto part");
                    if (failed) { cycle = null; yield break; }

                    status.Operation = "Closing gripper";
                    yield return gripper.Close(part.Size * 0.5f);
                    conveyor.Unregister(part.Body);
                    part.AttachTo(gripper.tcp);
                    held = part;
                    sensor.Clear();

                    yield return MoveLine(pick + up, "Lifting part");
                    if (failed) { cycle = null; yield break; }
                }

                // ---------------- PLACE ----------------
                if (station.IsFull) { station.ClearPallet(); status.LastMessage = "Pallet full - swapped"; }
                Vector3 place = station.NextPlaceWorld();
                yield return MoveToolDown(place + up, "Transporting part to placement station");
                if (failed) { cycle = null; yield break; }
                yield return MoveLine(place, "Placing part");
                if (failed) { cycle = null; yield break; }

                status.Operation = "Releasing part";
                held.Release();
                station.Register(held);
                held = null;
                status.PlacedCount++;
                yield return gripper.Open();

                yield return MoveLine(place + up, "Retracting");
                if (failed) { cycle = null; yield break; }
                yield return MoveHome("Returning to home position");

                beltHold = false;                                       // conveyor resumes
                status.Operation = "Conveyor running - waiting for part";
            }
        }

        // ------------------------------------------------------------------------------ status / belt logic
        void Update()
        {
            bool run = status.System == SystemState.Running && !halted && !beltHold && cycle != null;
            conveyor.SetRunning(run);
            spawner.Active = run;

            if (status.System == SystemState.Running && !halted && beltHold) status.Conveyor = "PAUSED (robot working)";
            else if (run) status.Conveyor = "RUNNING";
            else status.Conveyor = halted ? "STOPPED" : "READY";

            if (status.System == SystemState.Error) status.Robot = "FAULT";
            else if (halted) status.Robot = held != null ? "STOPPED (holding part)" : "STOPPED";
            else if (robot.IsMoving) status.Robot = held != null ? "MOVING (carrying part)" : "MOVING";
            else if (held != null) status.Robot = "HOLDING PART";
            else status.Robot = AtHome() ? "HOME" : "IDLE";
        }
    }
}
