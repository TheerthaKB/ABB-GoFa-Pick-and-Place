# ABB GoFa CRB 15000-10/1.52 - Conveyor Pick & Place Cell (Unity 6000.4.11f1)

## Open and run
1. Unity Hub -> Add -> select this folder -> open with **6000.4.11f1** (first import takes a while: ~35 MB of robot meshes; the Input System package is fetched).
2. The project opens `Assets/Scenes/Main.unity` automatically (otherwise open it manually). If the scene ever looks empty/broken: menu **Tools > GoFa Cell > Rebuild Main Scene**.
3. Press **Play**. The whole workcell is built at start-up by `WorkcellBootstrap` (the scene contains that single object by design).
4. Press **START** (physical console button, HUD button, or F5).

## Controls
| Action | Console button / HUD | Key |
|---|---|---|
| START (run cycle, or resume after STOP) | START | F5 |
| STOP (decelerate + hold, belt stops, red light) | STOP | F6 |
| RESET (clear parts/counter, robot to home, standby) | RESET | F7 |
| HOME (abort cycle, robot returns home, standby) | HOME | F8 |
Console buttons are clicked with the mouse. Camera: right-drag orbit, wheel zoom, keys **1-4** preset views (4 = console close-up). **J** = joint jog panel (drive each of the 6 axes independently while idle), **H** = hide HUD.

Tower light: GREEN running, YELLOW standby/homing, RED stopped, flashing RED fault.

## What is in it
- `Assets/Resources/GoFaMeshes/LINK00-06.bytes`: the supplied ABB geometry (all 7 links, 100 % of triangles), converted mm->m and CAD Z-up -> Unity Y-up, pre-positioned relative to each joint pivot. Original files: `Assets/Models/ABB_GoFa_Source~`.
- Kinematics (`Scripts/Core`, pure C#): joint axes/pivots measured from the supplied CAD, ABB datasheet limits, damped-least-squares IK, quintic joint trajectories with ABB axis-speed limits.
- Pick & place, conveyor, sensor, gripper, pallet, cage with gate and conveyor opening, tower light, console, HUD, orbit camera: `Scripts/Workcell`, `Scripts/Robot`, `Scripts/UI`.

## Kinematic data derived from the CAD (zero pose, Unity metres, y up)
| Joint | Pivot | Axis | Limits (ABB GoFa 10 kg) |
|---|---|---|---|
| J1 | (0, 0, 0) | Y (vertical) | +-270 deg |
| J2 | (0.150, 0.400, 0) | Z | +-180 deg |
| J3 | (0.150, 1.107, 0) | Z | -225 / +85 deg |
| J4 | axis y=1.217 | X | +-180 deg |
| J5 | (0.787, 1.217, 0) | Z | +-180 deg |
| J6 | axis y=1.297 (flange face x=0.888) | X | +-270 deg |
Method: J1/J4/J6 from STEP cylinder axes; J2/J3/J5 from circle fits to the bearing rims in the OBJ meshes (within ~1 mm). Note the CAD wrist is offset: the J6 axis is 80 mm above the J4/J5 axes. Home pose = (0,0,0,0,90,0) deg (arm upright, gripper pointing down).

## Honest verification status
Verified here (outside Unity, with a C# compiler and Python):
- FK at zero pose reproduces the CAD flange centre (0.888, 1.297, 0) exactly.
- IK converges (< 0.1 mm) for the pickup point and all 9 pallet cells + approach points; the whole cycle (home -> pick -> place -> home) was planned for all 9 cells with no joint-speed or limit violations.
- Swept-volume check using the real ABB meshes + gripper: minimum clearance 10 mm to belt, 12 mm to pallet table, >0.5 m to the cage (`Tools/Validation`).
- All Unity scripts compile against an API stub; default camera framing checked by projection.

**NOT verified: I had no Unity Editor.** The project has never been opened or run in Unity 6000.4.11f1. Not tested: script compilation against the real UnityEngine API, scene loading, physics behaviour of parts on the belt and in the gripper, TextMesh sizing on the console screen (the HUD shows the same status), material appearance, button/hotkey behaviour, STOP/RESET/HOME runtime behaviour. Expect that a few small fixes may be needed on first run; check the Console window.

Known simplifications: the robot links have no colliders (only the gripper fingers do); cube grasp is a rigid attach when the jaws reach the part width, not a friction grasp; the pallet clears itself after 9 parts; the scene is generated at Play time, so objects are not visible in the Scene view in Edit mode. If Unity opens the project in a non-Built-in pipeline, materials fall back to the URP Lit shader only if the Standard shader is unavailable.
