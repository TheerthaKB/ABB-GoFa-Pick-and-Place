# ABB GoFa Pick-and-Place Simulation

A 3D industrial automation simulation developed using **Unity 6 and C#**, featuring an ABB GoFa robotic arm performing automated pick-and-place operations using a conveyor belt and robotic gripper.

The project simulates an industrial workstation where objects move along a conveyor, are picked up by the robot, and placed at designated positions.

## Project Features

- ABB GoFa 6-axis robotic arm.
- Automated conveyor belt system.
- Robotic gripper for object handling.
- Automated pick-and-place operation.
- Pallet-based object placement.
- Human worker model with keyboard-based movement.
- Interactive simulation controls.

## Getting Started

### Requirements

- Unity 6 (6000.4.11f1)
- Unity Hub
- Windows PC

### Opening the Project

1. Clone or download this repository.
2. Open Unity Hub.
3. Select **Add → Add project from disk**.
4. Browse to the downloaded project folder and select it.
5. Open the project using **Unity 6 (6000.4.11f1)**.
6. Open `Assets/Scenes/Main.unity` if it is not already open.
7. Press the **Play** button in the Unity Editor.

The workcell is initialized automatically when the simulation starts.

## Robot Operation Controls

The following keyboard shortcuts control the automated pick-and-place system:

| Key | Function |
|---|---|
| F5 | START – Starts the conveyor belt and automated pick-and-place operation. |
| F6 | STOP – Stops the current operation. |
| F7 | RESET – Resets the simulation and clears the parts. |
| F8 | HOME – Aborts the current cycle and returns the robot to its home position. |

### Pick-and-Place Workflow

1. Press **F5** to start the operation.
2. The conveyor belt begins moving objects towards the pickup area.
3. The robot moves towards the object.
4. The gripper picks up the object.
5. The robot transfers the object to the pallet.
6. The process continues for the remaining placement positions.

## Human Worker Controls

The simulation includes a human worker model that can be moved using the keyboard.

| Key | Function |
|---|---|
| W | Move backward. |
| S | Move forward towards the robot. |
| A | Move left. |
| D | Move right. |

These controls allow the user to move the worker around the simulated workstation.

## Technical Implementation

### Robot Model

The ABB GoFa robot geometry was imported from CAD model files and converted into Unity-compatible mesh data.

The robot is assembled from individual link meshes to form the complete six-axis robotic arm.

### Robot Motion and Kinematics

The project includes:

- Six-axis robot joint control.
- Forward kinematics.
- Inverse kinematics.
- Joint movement limits.
- Trajectory planning for robot movement.
- Automated pick-and-place positioning.

### Workcell Simulation

The workcell combines the robotic arm, conveyor belt, gripper, pallet and human worker into a single interactive simulation.

The scene is initialized automatically when the simulation enters Play mode.

## Project Structure

```text
Assets/
├── Models/
│   └── ABB_GoFa_Source~/
├── Resources/
│   ├── GoFaMeshes/
│   └── Textures/
├── Scenes/
│   └── Main.unity
├── Scripts/
│   ├── Core/
│   ├── Robot/
│   ├── Workcell/
│   └── UI/
Packages/
ProjectSettings/
Tools/
README.md
```

## Testing

The project has been opened, executed and tested in **Unity 6 (6000.4.11f1)**.

The main simulation features and keyboard controls have been tested.

## Developed By

**Theertha K B**

A student-developed industrial automation and robotic simulation project using Unity 6 and C#.
