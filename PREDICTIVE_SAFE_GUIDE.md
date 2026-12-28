# Predictive Safety – ABB GoFa Pick-and-Place Simulation

**Unity 6 (6000.4.11f1)**

## Overview

This project extends the ABB GoFa conveyor pick-and-place simulation with a predictive human–robot safety monitoring system.

The system tracks human worker movement, predicts potential proximity conflicts between the worker and the robotic arm, and adjusts robot operation based on the calculated risk level.

This is a research and educational simulation. It is not a safety-rated system and does not replace certified industrial safety systems such as ABB SafeMove.

## Setup and Installation

1. Clone or download the project repository.
2. Open Unity Hub.
3. Select **Add → Add project from disk**.
4. Select the project folder and open it using **Unity 6 (6000.4.11f1)**.
5. Open `Assets/Scenes/Main.unity`.
6. Press **Play** to run the simulation.

The workcell and predictive safety system are initialized when the simulation starts.

If Unity reports missing references, select the `PredictiveSafe` object and verify its assigned references:

- Robot Controller: `ABB_GoFa_CRB15000_10kg`
- Gripper: `LINK06`
- Worker: `construction-worker-rigged`
- Walk Clip and Run Clip: animation clips inside the worker FBX.

**Important:** Do not use `Tools > GoFa Cell > Rebuild Main Scene` for this version, as it may recreate the scene and remove the worker and predictive safety setup.

## Controls

### Robot Operation

| Key | Function |
|---|---|
| F5 | START – Starts the conveyor and automated pick-and-place operation. |
| F6 | STOP – Stops the current operation. |
| F7 | RESET – Resets the simulation and clears the parts. |
| F8 | HOME – Returns the robot to its home position. |

### Human Worker Movement

| Key | Function |
|---|---|
| W | Move backward. |
| A | Move left. |
| S | Move forward towards the robot. |
| D | Move right. |
| Left Shift | Run. |

Worker movement is camera-relative.

### Predictive Safety Controls

| Key | Function |
|---|---|
| T | Toggle predicted movement paths. |
| V | Toggle the safety dashboard. |

## Predictive Safety Demonstration

1. Press **F5** to start the conveyor and robot operation.
2. The worker starts at the designated position.
3. Press **S** to move the worker towards the robotic cell.
4. The system tracks the worker's movement and predicts their future path.
5. As the worker approaches the robot, the predicted risk level increases.
6. The dashboard displays the corresponding risk level:
   - **GREEN:** Low risk.
   - **YELLOW:** Elevated risk; robot movement is reduced.
   - **RED:** High risk; robot movement is stopped.
7. Move the worker away using **W** and observe the risk level decrease.
8. When the predicted conflict clears, the robot can resume operation according to the configured release logic.

## How the System Works

### Human Tracking

The system estimates worker movement using recent velocity and turning information.

- Uses approximately 0.35 seconds of movement history.
- Predicts movement over a 3-second horizon.
- Generates a predicted movement path.

### Robot Tracking

The system tracks the robot's currently executing joint trajectory.

- Samples the trajectory ahead at the programmed speed.
- Uses kinematics derived from the supplied ABB CAD geometry.
- Predicts the future positions of robot links.
- Assumes the robot holds its final pose after the current motion segment ends.

### Clearance Calculation

The system estimates the distance between the predicted human and robot positions.

- Worker capsule radius: approximately 0.25 m.
- Robot arm capsule radius: approximately 0.10 m.
- Predicted clearance is used to evaluate potential proximity conflicts.

### Time-to-Collision (TTC)

The system estimates when the predicted clearance may fall below the configured threshold of 0.35 m.

This helps identify potential conflicts before the worker reaches the robot.

### Risk Assessment and Response

The risk model calculates a score using predicted clearance and time-to-collision.

Based on the risk level, the system can:

- Reduce robot speed during elevated-risk conditions.
- Stop robot movement during high-risk conditions.
- Allow operation to resume after the configured release delay.

## Configuration

Important parameters can be adjusted in the following scripts:

| Script | Purpose |
|---|---|
| `Scripts/Core/RiskModel.cs` | Risk calculation and prediction parameters. |
| `SafetyResponse` | Speed reduction, stopping and release delay. |
| `HumanTracker` | Human movement tracking. |
| `RobotTracker` | Robot trajectory prediction. |
| `RiskVisualizer` | Predicted path visualization. |
| `SafetyDashboard` | Risk information display. |

## Limitations

- The worker model does not have collision detection, allowing movement through the cage and conveyor for demonstration purposes.
- The conveyor follows the original pick-and-place logic; predictive safety responses primarily affect the robot arm and gripper.
- RESET returns the robot arm to its home position instantly.
- The worker model does not contain a dedicated idle animation; its standing pose is generated using the existing skeleton.
- Robot prediction uses the currently executing motion segment and assumes the arm holds its final pose after that segment.

## Project Purpose

This project demonstrates how predictive human movement tracking can be integrated into a simulated industrial robotic workcell to identify potential human–robot proximity conflicts and adjust robot operation accordingly.

**Developed by:** Theertha K B  
**Platform:** Unity 6  
**Programming Language:** C#
