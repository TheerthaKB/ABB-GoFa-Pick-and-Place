# PREDICTIVE-SAFE (Unity 6000.4.11f1)
Research/educational simulation. NOT a safety-rated system and no replacement for ABB SafeMove.

## Setup
1. Unzip to a new folder and add it in Unity Hub. The first import takes a while (Library is rebuilt).
2. Open Assets/Scenes/Main.unity and press Play. No manual wiring: the "PredictiveSafe" object is already in the scene.
3. If the Console reports a missing reference, select PredictiveSafe and assign: Robot Controller (ABB_GoFa_CRB15000_10kg),
   Gripper (LINK06), Worker (construction-worker-rigged), Walk Clip and Run Clip (inside the FBX).
Do not use Tools > GoFa Cell > Rebuild Main Scene: it recreates an empty scene and removes the worker and PredictiveSafe.

## Controls
F5 START, F6 STOP, F7 RESET, F8 HOME (unchanged). WASD move worker (camera-relative), Left Shift run,
T paths on/off, V dashboard on/off. Camera controls unchanged.

## Demonstration (camera view 1; S walks towards the cell, D goes right)
1. Press F5. Worker idle at the start point: GREEN, 100 %.
2. Tap S and release: the worker walks and turns, the predicted path extends ahead of them.
3. Walk towards the robot: YELLOW (40 %) first, then RED (0 %) when a conflict is about 1.5 s away, before arrival.
4. Stand beside the conveyor just outside the cage: YELLOW as the arm comes to the pickup point.
5. Walk away (W): after 1 s it steps to YELLOW, after another 1 s to GREEN, and the cycle continues where it paused.
6. While RED, check that F6 / F5 still work: F5 does not override the safety stop.

## How it works
- Human: velocity over the last 0.35 s plus turn rate, extrapolated 3 s.
- Robot: the joint trajectory actually being played, sampled ahead at programmed speed, through the CAD kinematics.
  Only the current motion segment is known; after its end the arm is assumed to hold that pose.
- Clearance: capsule around the worker (r 0.25 m) to capsules along the arm (r 0.10 m).
- TTC: first predicted time clearance falls to 0.35 m.
- Score: 0 at 1.6 m clearance, 100 at 0.2 m, weighted down for later times. 35 = slow, 70 = stop.
- Tuning: constants at the top of Scripts/Core/RiskModel.cs; reducedSpeed / releaseDelay on SafetyResponse.

## Limitations
- The worker has no collision: they can walk through the cage and conveyor. This lets you demonstrate close approach.
- The conveyor belt follows the original pick-and-place logic; only the arm and gripper are slowed or stopped.
- RESET still snaps the arm home instantly, as before.
- No Idle clip exists in the model, so the standing pose is generated from its skeleton.

## Files
New: Assets/Scripts/Core/RiskModel.cs; Assets/Scripts/PredictiveSafe/ (PredictiveSafeSystem, HumanTracker, RobotTracker,
SafetyResponse, RiskVisualizer, SafetyDashboard, WorkerAnimator); their .meta files; this guide.
Modified: Scripts/HumanMovement.cs, Scripts/Robot/RobotJointController.cs, Scripts/Robot/GripperController.cs,
Scripts/UI/HudOverlay.cs (jog locked during slow/stop), Scenes/Main.unity (one object added).

## Verification status
Done outside Unity: risk logic run against planned pick-and-place trajectories; scripts compiled against a stand-in
UnityEngine API. NOT done: opening or playing in the Unity Editor. Check first: the standing pose, walk animation
and dashboard layout. If anything errors, copy the first red Console message.
