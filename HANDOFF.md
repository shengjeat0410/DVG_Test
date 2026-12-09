# HANDOFF — ShadowSystem Tutorial Integration

**Date**: 2026-12-09  
**Project**: DVG_Test (Unity URP)  
**Scene**: `Assets/Scenes/CompleteLevel.unity`

---

## Summary
Replicated the torchlight animation and tutorial UI system from `ShadowSystem_Test` scene into `CompleteLevel` scene. Built a 5-step tutorial with cat-shadow mechanics, internal monologue subtitles, and proper cleanup.

---

## What Was Done

### 1. Scene Hierarchy Added (CompleteLevel.unity)
| Object | Purpose |
|--------|---------|
| `Flashlight/SwayHolder` (Animator) | Torch sway animation when walking |
| `Flashlight/FeetAnchor` | Torch equip point |
| `Canvas` (UI) | Tutorial UI container |
| `Canvas/Tutorial 1` (TMP) | Prompt text (fileID: 2200000009) |
| `Canvas/Tick` | Checkmark icon (fileID: 2200000010) |
| `Canvas/Subtitle` (TMP) | Boy's internal monologue (fileID: 2200000014, text: 2200000015) |
| `TutorialManager` | Tutorial logic controller (fileID: 2300000001) |

### 2. Scripts Modified

**TutorialManager.cs** — Complete 5-step system:
- Step 0: Move (WASD) — 1s movement → complete
- Step 1: Pick up torch (E) — HasFlashlight → complete
- Step 2: Light torch, aim at cat (L) — Light on + cat moving → complete
- Step 3: Connect shadows — Cat jumps then moves → complete
- Step 4: Call cat (Space) — Only at third window, completes after meow response
- Subtitle system: "I should grab that torch...", "I can light the way...", "Maybe I can bridge...", "I should call it back."
- UI hides entirely on completion (`tutorialCanvas.SetActive(false)`)

**FlashlightToggle.cs** — Torch sway fix:
- `playerMovement` reference used for velocity-based sway (was raw input)
- `swayAnimator.enabled = true` on equip

**ObjectPickup.cs** — Drop physics fix:
- Restores `useGravity` and `isKinematic` on drop

**PlayerMovement.cs** — Crouch stand-up fix:
- `CanStandUp()` uses `controller.height` (current) not `standingHeight`

**CatShadowAnimation.cs** — Tutorial integration:
- Added `IsWaitingForMeow`, `IsCallingCat`, `IsCatInLight()` publics
- `Update()` calls cat when not in light (even if visible)

### 3. Cross-References Wired (TutorialManager)
| Field | Target |
|-------|--------|
| `promptText` | Canvas/Tutorial 1 (2200000009) |
| `subtitleText` | Canvas/Subtitle (2200000015) |
| `tickIcon` | Canvas/Tick (2200000010) |
| `tutorialCanvas` | Canvas (2200000001) |
| `flashlight` | FlashlightToggle (84349294) |
| `objectPickup` | ObjectPickup (336882) |
| `catShadow` | CatWide/CatShadowMovement (2119540573) |
| `catAnimation` | CatWide/CatShadowAnimation (2119540571) |
| `thirdWindowShadow` | ShadowBox (2)/ShadowProjection (1937232946) |

### 4. FlashlightToggle Wired
| Field | Target |
|-------|--------|
| `swayAnimator` | SwayHolder/Animator (1100000003) |
| `playerMovement` | PlayerMovement on player (1665895747) |
| `torchEquipPoint` | FeetAnchor (1100000005) |
| `torchModel` | Torch model (1030243535) |
| `playerCamera` | Main Camera (336881) |
| `spillLight` | Spill Light (495246408) |

---

## How to Test

1. Open `Assets/Scenes/CompleteLevel.unity` in Unity
2. Enter Play Mode
3. Verify tutorial flow:
   - Move with WASD → Step 0 completes (tick shows)
   - Walk to torch, press **E** → Step 1 completes
   - Press **L** to light, aim at cat → Step 2 completes
   - Move light to connect shadow bridges → Step 3 completes
   - Cat reaches third window → Step 4 appears
   - Press **Space** to call → Wait for boy whisper + cat meow → Step 4 completes
   - **All tutorial UI hides** (Canvas + TutorialManager disabled)
4. Verify torch sway animation plays when walking with flashlight equipped

---

## Known Risks / Unverified

- **Cat AI timing**: Step 4 requires cat to reach `thirdWindowShadow` (`SupportingShadow == thirdWindowShadow`). If cat pathing differs, step may not appear.
- **Meow detection**: Relies on `CatShadowAnimation.waitingForMeow` transitioning true→false. If audio system not playing, may hang.
- **Torch sway**: Requires Animator controller with "walking" bool parameter on SwayHolder. Not verified in this scene.
- **ShadowSystem_Test scene**: Original reference scene — not modified.

---

## Files Touched
```
Assets/Scenes/CompleteLevel.unity
Assets/Scripts/TutorialManager.cs
Assets/Scripts/FlashlightToggle.cs
Assets/Scripts/ObjectPickup.cs
Assets/Scripts/PlayerMovement.cs
Assets/Scripts/YYTestScript/CatShadowAnimation.cs
```

---

## Next Steps (if issues)
1. If Step 4 never appears: Check `CatShadowMovement.SupportingShadow` assignment at runtime
2. If Step 4 never completes: Check `CatMeowAudio` and `BoyWhisperAudio` are assigned on CatWide
3. If torch doesn't sway: Verify SwayHolder Animator has "walking" bool parameter and transition
4. If pickup fails: Ensure torch model has "Pickupable" tag