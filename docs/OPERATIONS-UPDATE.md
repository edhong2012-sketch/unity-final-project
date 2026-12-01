# Operations, inventory and injury update

Requested by Edwin on 2026-11-30. Editor verification resumed and finished on 2026-12-01. Checked items passed the stated Editor checks. In-progress items have implementation and remaining verification or corrections.

| Status | Request | Evidence or remaining work |
| --- | --- | --- |
| Verified in Editor | Title with grey navigation, left-side Storage, Gear Shop and Customization, and bottom-right Operations | 2026-12-01: the LOW SIGNAL logotype renders in full after widening its bounds and letting it overflow. Text truncates without an ellipsis because the prototype font has no ellipsis glyph, so the TMP warnings are gone. Rebuilt buttons no longer flash white on each screen change. |
| Verified in Editor | Operations opens two large local-mode choices and a disabled Online button | Mission and Survival both deployed from their cards. |
| Verified in Editor | Map selection, Confirm, adjustable loadout and Begin | St. Aldric is the available map. Confirm stays disabled until selection. Begin stays disabled without a Halden K7 in the loadout. |
| Verified in Editor | Storage and Gear Shop, carried inventory and loot | 2026-12-01: the inventory opened through the same method Tab and the pause button call. Took a medkit from the Emergency medical case and left a grenade in it. Took a magazine from a downed guard. Extraction with the sample returned all carried gear and paid 10,000 cr on the first clear. Leaving without the sample returned gear and paid nothing. KIA lost the deployed gear and kept credits. Survival paid 1,000 cr for one cleared wave. Real Tab and F key presses still need a human check. |
| In progress | Arm and leg stamina bars | Both bars render. The scripted depletion from 2026-11-30 still stands. A human needs to hold movement and ADS to confirm the walk-only and aim behavior end to end. |
| Verified in Editor | Independent limb damage and upper-right icons | 2026-12-01: widened the badge column. Pain, Bleed, Lungs and Shock render in full beside the body figure, and destroyed ears turn grey after a blast. |
| Verified in Editor | Pain blocks running, desaturates and expires after 20 s unless a fracture remains | Desaturation shows in Play Mode after enabling URP post-processing on all three renderers. A fractured forearm kept pain active until surgery cleared the fracture. The sprint lockout is a code check (`Condition.Pain` blocks sprint) and still needs a human run. |
| Verified in Editor | Bleeding drains local HP, and gas drains 1 torso HP/s down to 5 and lingers for 10 seconds | 2026-12-01: in the Cold Storage gas zone the torso lost 5 HP in 5 s, and the Lungs badge and "Contaminated air" text appeared. After leaving, the drain continued for 10 s and then stopped. |
| Verified in Editor | Grenade shock desaturates and blurs for 30 seconds | 2026-12-01: a live grenade detonated 1.5 m away caused pain, shock, about 10 HP to every region, desaturation and blur. Shock cleared after 30 s and the picture returned to normal. The effects were invisible before this session because the renderers had no post-process data. |
| Verified in Editor | Medkits heal, surgical kits repair, and bandages stop bleeding | 2026-12-01: the bandage (3 s) stopped forearm bleeding, the medkit (2 s) restored 20 HP, and the surgical kit (8 s) cleared the fracture. Each used up one item. Quick heal picked a bandage for a bleeding thigh. |
| Verified | Build and regression verification | 2026-12-01: 61/61 EditMode tests, zero compile errors or warnings, clean Play Mode console, and Validate Foundation, Validate Hospital and Validate FPS Sandbox all passed. The global scene list starts with MainMenu. A 100 MB Mac build ran a 10 s headless startup with no exceptions. No Web build yet: that is T02. |

## Start here in the next session

1. Human playtest from `MainMenu.unity` with real input: Tab and the pause Inventory button, holding F on loot, the H quick heal, the 3 key then LMB grenade throw, sprinting while in pain, and the stamina bars under held movement and ADS.
2. T02 can start on the current editor because Web Build Support is installed for 6000.6.7f1. The URP post-processing now enabled on the Web renderers needs its cost measured in the browser.
3. Close P03 once the human checks pass. P03 uses one operation map, one equippable firearm, and human security waves. Customization and Online are intentionally disabled.

## Implementation map

- **Title and build:** `OperationsMenu.cs`, `DeskUi.cs`, `OperationsMenuBuilder.cs`, `MainMenu.unity` and the corridor image captured from the hospital.
- **Inventory and loot:** `RaidInventory.cs`, `RaidHud.cs`, `RaidSupplies.cs` and the hospital interaction loop. Loot sources are attached at runtime to named room anchors; the generated Hospital scene remained untouched.
- **Injuries and combat:** `BodyCondition.cs`, `FpsPrototype.cs`, `HospitalGuard.cs`, `RaidGrenade.cs`, `RaidVision.cs`, and the serialized `GameBalance.asset`. New EditMode coverage is in `BodyConditionTests.cs`.
