# Behavior Trees for Game AI – Unity 2D Guard Demo

**Author:** Yuheng Li  
**Course:** INFO Game AI – Take-Home Final  
**Engine:** Unity (2D)

This repository contains a teaching-oriented implementation of a Behavior Tree (BT)
for a 2D guard agent in Unity. The project is designed to support both live demos
and hands-on student exercises on modern game AI decision-making.

---

## 1. Overview

The main scenario features:

- A **Guard** agent patrolling a corridor
- A controllable **Player** (top-down WASD movement)
- Behavior Tree–driven decision-making:
  - Patrol waypoints
  - Line-of-sight detection via raycasts
  - Chase / Move-and-Shoot / Stand-and-Shoot behaviors
  - Search at last known position
  - Return to patrol path

The Behavior Tree structure is implemented fully in C# (no visual editor),
and is intentionally kept compact and readable for teaching.

---

## 2. Behavior Tree Design

The Guard uses the following BT:

```text
[Selector]
 |
 ├── [Sequence] Engage Player
 │     ├── Condition: CanSeePlayer
 │     └── [Selector]
 │           ├── StandShoot      (close range)
 │           ├── MoveShoot       (mid range)
 │           └── Chase           (long range)
 │
 ├── [Sequence] Search Last Seen
 │     ├── Condition: hasLastSeen
 │     └── MoveTo(lastSeenPosition)
 │
 ├── ReturnToPatrol
 └── Patrol
````

Priority: **Engage > Search > ReturnToPatrol > Patrol**

---

## 3. Project Structure

```text
Assets/
  Scenes/
    BT_Demo_Complete.unity      # Full demo used in teaching/video
    BT_Student_Starter.unity    # Simplified version for exercises

  Scripts/
    AI/
      BT.cs                     # Behavior Tree framework (nodes)
      GuardBT2D.cs              # Guard AI implementation
    Player/
      TopDownPlayerController2D.cs

  Prefabs/
    Player.prefab
    Guard.prefab

docs/
  BehaviorTree_Tutorial_YuhengLi.md
  images/
    patrol_01.png
    chase_detect.png
    stand_shoot.png
    move_shoot.png
    lost_sight.png
    return_to_path.png
```

---

## 4. How to Run

1. Open the project in a compatible Unity version.
2. Open the scene:

   * `Assets/Scenes/BT_Demo_Complete.unity`
3. Press **Play**.
4. Controls:

   * `WASD` or Arrow keys: move the player
5. Observe the Guard:

   * Patrol route when player is not in sight
   * Chase / MoveShoot / StandShoot when visible
   * Search at last seen position and return to patrol

To use the **student starter**, open:

* `Assets/Scenes/BT_Student_Starter.unity`

This version contains TODOs in the Guard behavior for exercise purposes.

---

## 5. Main Scripts

### `BT.cs`

Implements the Behavior Tree framework:

* Base class `BTNode`
* Composite nodes:

  * `SelectorNode`
  * `SequenceNode`
* Utility nodes:

  * `ConditionNode`
  * `ActionNode`

### `GuardBT2D.cs`

Implements the Guard agent:

* Line-of-sight via `Physics2D.RaycastAll`
* Distance thresholds:

  * `standShootDistance`
  * `moveShootDistance`
  * `lockOnDistance`
* Behaviors:

  * Patrol
  * Chase
  * Move-and-Shoot
  * Stand-and-Shoot
  * Search last known position
  * Return-to-patrol
* Visual debugging:

  * Raycast lines
  * State label using TextMeshPro

### `TopDownPlayerController2D.cs`

Simple WASD Rigidbody2D movement for the player.

---

## 6. Teaching Materials

The `docs/` folder contains:

* `BehaviorTree_Tutorial_YuhengLi.md` – full written tutorial
* BT diagrams and in-game screenshots under `docs/images/`

These are intended for:

* Lecture slides
* Student handouts
* Online course notes

---

## 7. Demo Video

A short video demonstrating the final behavior is available at:

> **Video link:** `https://www.youtube.com/watch?v=gNbmyyafrI0`  

The video follows the **Explain → Show → Try** structure:

1. Explain the Behavior Tree and design
2. Show the Guard in action in various states
3. Suggest modifications for students to implement

---

## 8. Documentation & Teaching Materials
Deliverable	Format	Location
Tutorial Docs	PDF	docs/BehaviorTree_Tutorial_YuhengLi.pdf
Slides	PDF	docs/BehaviorTree_Tutorial_Slide_Yuheng.pdf
Exercises	PDF	docs/BehaviorTree_Tutorial_Assessment_YuhengLi.pdf
Solutions	PDF	docs/BehaviorTree_Tutorial_Assessment_Key_YuhengLi.pdf
Debugging Guide	PDF	docs/BehaviorTree_Tutorial_Debugging_Guide_YuhengLi.pdf
Pedagogical Report	PDF	docs/Pedagogical_Report.pdf
Starter Template Scene	Unity Scene	Assets/Scenes/BT_Student_Starter.unity

Everything required for student learning and teaching adoption is included.


## 9. How to Run the Project

1. Open in Unity (LTS recommended)
2. Load scene: Assets/Scenes/BT_Demo_Complete.unity
3. Press ▶ Play
4. Player controls: W A S D

Watch how Guard behavior dynamically switches:

Condition	Behavior	BT Leaf
Player unseen	Patrol	PatrolAction
Player seen (far)	Chase	ChaseAction
Player mid range	Move & Shoot	MoveShootAction
Player close	Stand & Shoot	StandShootAction
Player hidden behind cover	Search Last Seen	SearchLastSeenAction

## 10. Suggested Extensions for Students

Add Low HP Escape logic (Condition + FleeAction)

Add Hearing perception using trigger colliders

Add Idle Wait + Look Around at patrol points

Record success path of BT in UI for debugging

Starter TODOs already included in student scene.


## 11. License

This project is released under the MIT License.
See [`LICENSE`](./LICENSE) for details.

You are free to reuse and adapt this project for teaching,
research, or personal learning, with appropriate attribution.
