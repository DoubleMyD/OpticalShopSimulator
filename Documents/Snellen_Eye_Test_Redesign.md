# 👁️ Snellen Eye Test Minigame — Comprehensive Redesign Specification

**Status:** Approved from Brainstorming  
**Target Station:** Exam Chair & Phoropter (`Assets/Scripts/Runtime/Stations/ExamChair`)  
**Design Reference:** [GDD_2_OpticalShopSimulator.md](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Documents/GDD_2_OpticalShopSimulator.md)  

---

## 1. Executive Summary

The Snellen Eye Test is transformed from an automated, passive interaction into a tactile, high-stakes clinical simulation. Players look directly through the phoropter binocular eyepieces to examine customers across sequential steps:
1. **Right Eye (OD)**: Sphere (`SPH`), unlocking Cylinder (`CYL`) and Axis (`AXIS`) at Reputation Level 3+.
2. **Left Eye (OS)**: Sphere (`SPH`), unlocking Cylinder (`CYL`) and Axis (`AXIS`) at Reputation Level 3+.

Input is driven by mouse-wheel detents with audible mechanical ticks. Customer attention is a live resource: patience drains in real-time and loses an additional penalty on every scroll click. Skill leaves a permanent trace: measured values are printed onto the physical `PrescriptionTicketItem`, directly shaping customer satisfaction and bonus tips at checkout.

---

## 2. Core Pillars & Design Decisions

### 2.1 The Tactile Wheel & Audio-Visual Feedback
* **Discrete Detents:** Continuous drag is replaced by mouse-wheel notches (0.25 D / 0.50 D steps). Every click produces an immediate mechanical click sound.
* **Neutral Start:** Every exam begins unfocused at $0.00\text{ D}$ (nothing is pre-aligned).
* **Two-Channel Feedback:**
  * **Visual:** The wall chart shader computes isotropic defocus blur for Sphere distance, directional smear intensity for Cylinder power, and directional smear rotation for Axis alignment.
  * **Audio/Subtitles:** Debounced customer dialogue (~0.25s pause after scrolling) provides intuitive directional guidance (*"Too weak, push it"*, *"Too strong, pull it back"*, *"The letters are slanting left"*).

### 2.2 Live Attentional Stakes
* **No Pausing:** Customer patience continues to decay at $2.0\text{ units/sec}$ during the minigame.
* **Per-Click Price:** Each wheel detent consumes a chunk of customer patience (e.g., $1.0\text{ unit}$), strongly discouraging frantic or careless scrolling.
* **Immediate Walkout:** If patience hits 0%, the customer abruptly storms out ($-15\text{ XP}$, 0 payment, station released).
* **Controlled Cancellation:** Pressing `[RMB]` cancels the test, costing $10\%$ remaining patience while leaving the customer seated for an immediate re-test.

### 2.3 Sequential Phased Workflow
Each eye is tested through locked sequential phases confirmed via `[E]`:
$$\text{OD SPH} \longrightarrow [\text{OD CYL} \longrightarrow \text{OD AXIS}] \longrightarrow \text{OS SPH} \longrightarrow [\text{OS CYL} \longrightarrow \text{OS AXIS}] \longrightarrow \text{Ticket Generation}$$

---

## 3. Architecture & Technical Specification

```mermaid
flowchart TD
    A[ExamChairStation] -->|Initialize Session| B[EyeTestSession]
    B -->|Builds Step Queue| C[ExamStepRunner]
    C -->|Active Step Config| D[WheelDetentInput]
    D -->|Wheel Ticks + Clicks| C
    D -->|Deduct Click Cost| E[CustomerPatience]
    C -->|Update Proximity| F[SnellenChartBlur Material]
    C -->|Debounced Cues| G[CustomerFeedbackDirector]
    C -->|Press E to Lock| C
    C -->|All Steps Complete| H[Spawn PrescriptionTicketItem]
    H -->|Deliver to Desk| I[Front Desk Checkout & Tips]
```

### 3.1 Data Structures
```csharp
[System.Serializable]
public struct EyeMeasurement
{
    public float Sphere;   // -12.00 to +8.00 D
    public float Cylinder; // -4.00 to 0.00 D
    public float Axis;     // 0 to 180 degrees
}

public class CustomerPrescription
{
    public EyeMeasurement TargetOD;
    public EyeMeasurement TargetOS;
    public bool RequiresAstigmatism;
}

public struct PrescriptionTicket
{
    public EyeMeasurement MeasuredOD;
    public EyeMeasurement MeasuredOS;
    public bool PerfectFit;
    public bool Success;
}
```

### 3.2 Component Roles
1. **`EyeTestSession`:** Central coordinator. Handles setup, input map transitions, camera aperture overlay, and session cleanup.
2. **`ExamStepRunner`:** Manages the sequential state queue (`OD_SPH` through `OS_AXIS`), evaluates tolerances on step locks, and finalizes results.
3. **`WheelDetentInput`:** Captures mouse scroll ticks, triggers mechanical sound effects, and charges click penalties against customer patience.
4. **`SnellenChartBlur`:** Updates shader properties (`_DefocusBlur`, `_AstigmatismPower`, `_AstigmatismAngle`) on the Snellen chart material.
5. **`CustomerFeedbackDirector`:** Debounces voice lines and subtitle text on scroll pauses.

---

## 4. Economic Progression & Balancing

| Reputation Level | Complexity | Tolerances (Sphere / Cyl / Axis) | Perfect Fit Window | Base Pass Payout | Perfect Fit Payout |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Rep 1–2** | OD/OS Sphere only | $\pm 1.50\text{ D}$ | $\pm 0.25\text{ D}$ | $\$100 + 8\text{ XP}$ | $\$250 + 15\text{ XP}$ |
| **Rep 3–4** | SPH + Astigmatism (CYL + AXIS) | $\pm 0.75\text{ D} / \pm 0.50\text{ D} / \pm 15^\circ$ | $\pm 0.25\text{ D} / \pm 0.25\text{ D} / \pm 5^\circ$ | $\$120 + 10\text{ XP}$ | $\$300 + 20\text{ XP}$ |
| **Rep 5–6** | Full Precision Clinical Suite | $\pm 0.50\text{ D} / \pm 0.25\text{ D} / \pm 10^\circ$ | Exact Match Detents | $\$150 + 12\text{ XP}$ | $\$400 + 30\text{ XP}$ |

### Downstream Consequences
* **Lens Cutting:** The lens cutter processes the measured ticket values.
* **Customer Desk Checkout:**
  * **Perfect Exam:** +20% bonus customer tip and glowing dialogue.
  * **Standard Pass:** Standard retail payment and normal satisfaction.
  * **Failed/Sloppy Prescriptions:** Customer dissatisfaction, lower reputation, and zero tip.

---

## 5. Decision Log

| ID | Item | Selected Option | Rejected Alternatives | Design Rationale |
| :--- | :--- | :--- | :--- | :--- |
| **D16** | Exam Architecture | State-Driven Modular Step Pipeline | Multi-Dial 3D Mesh Rig / Coroutine Runner | Avoids heavy 3D rigging overhead; provides robust lifecycle and input recovery. |
| **D17** | Prescription Scope | Full Clinical SPH + CYL + AXIS Model | Single Float Myopia | Enables multi-axis progression and authenticity. |
| **D18** | Input Model | Mouse-Wheel Detents with Click Sound | Smooth Horizontal Drag | Provides tactile physical feedback and discrete, landable tolerances. |
| **D19** | Step Confirmation | Explicit `[E]` Lock per Parameter | Auto-Advance on Threshold | Each lock is a committed clinical decision under time pressure. |
| **D20** | Shader Feedback | Unified Defocus Blur + Directional Astigmatic Smear | Static Texture Swaps | Real-time, continuous visual feedback reflecting all optical parameters. |
| **D21** | Dialogue Delivery | Debounced Speech (~0.25s inactivity) | Sound per Click / Continuous Loop | Prevents audio spam while scrolling; keeps cues clear and helpful. |
| **D22** | Attention Stakes | Real-time Patience Drain + Per-Click Cost | Paused Minigame Patience | Fumbling and guessing have real, tangible stakes. |
| **D23** | Session Teardown | Unified Fail-Safe Teardown Pipeline | Ad-hoc Destroy calls | Prevents camera/input map locks on cancellation or walkout. |
| **D24** | Downstream Integration | Measured Values Printed on Ticket | Silent Target Auto-Fill | Player skill leaves a permanent trace on the physical craft. |
| **D25** | Configuration Tuning | Tunable `EyeTestConfig` ScriptableObject | Hardcoded Constants | Allows painless tuning of detents, costs, and tolerances. |
