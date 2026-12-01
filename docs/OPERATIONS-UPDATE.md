# Operations, inventory and injury update

Requested by Edwin on 2026-11-30. Work paused at Edwin's request during Editor verification. Checked items passed the stated Editor checks. In-progress items have implementation and remaining verification or corrections.

| Status | Request | Evidence or remaining work |
| --- | --- | --- |
| In progress | Title with grey navigation, left-side Storage, Gear Shop and Customization, and bottom-right Operations | Layout and button navigation worked. The latest title capture showed the LOW SIGNAL logotype missing because the TMP bounds clip both lines. Increase the title bounds or use explicit overflow and recapture. The current TMP font lacks the ellipsis glyph and emitted truncation warnings. |
| Verified in Editor | Operations opens two large local-mode choices and a disabled Online button | The mode cards and Online label rendered correctly after shortening copy. Mission was exercised through its buttons. Survival still needs its deployment smoke test. |
| Verified in Editor | Map selection, Confirm, adjustable loadout and Begin | St. Aldric is the available map. Confirm stays disabled until selection. An extra bought medkit was packed and present in the live Hospital deployment. |
| In progress | Storage and Gear Shop, carried inventory and loot | New-profile purchase appeared in Storage. Six room-based loot sources spawned in Hospital. Check Tab and the pause Inventory button, F hold, transfer in both directions and a downed guard's loot. Verify extraction or KIA settles the profile correctly. |
| In progress | Arm and leg stamina bars | Both bars were visible in the gameplay capture. Scripted depletion reached zero leg stamina and full arm sway. Rerun using held movement and ADS input to verify the walk-only and actual aim behavior end to end. |
| In progress | Independent limb damage and upper-right icons | Fifteen regions initialize, and a test forearm hit showed a damaged forearm with active pain and bleeding. The rendered Bleed and Shock labels were clipped. Tighten spacing or widen their column and recapture. |
| Verified in Core tests | Pain blocks running, desaturates and expires after 20 s unless a fracture remains | Fracture kept pain active through the timeout and surgery cleared it; also verify sprint lockout and saturation in ordinary Play Mode. |
| Verified in Core tests | Bleeding drains local HP, and gas drains 1 torso HP/s down to 5 and lingers for 10 seconds | Bleeding was isolated to the affected limb after the direct hit and stopped after bandaging. Gas timing and floor passed. Check the Cold Storage gas zone and Lungs indicator on the live map. |
| In progress | Grenade shock desaturates and blurs for 30 seconds | Shock timer passed Core tests and direct shock injection lit the HUD in Play Mode. Run a real grenade throw and confirm both URP effects and expiration visually. |
| In progress | Medkits heal, surgical kits repair, and bandages stop bleeding | Core treatments passed. Complete the timed Inventory and quick-heal application checks. |
| In progress | Build and regression verification | 61 EditMode tests passed, compilation succeeded with zero errors or warnings, and Hospital and Foundation validators passed. Play Mode frames advanced. Mac build and startup smoke test remain pending. Web Build Support is missing for 6000.6.7f1. |

## Start here in the next session

1. Pull using the bundled Git LFS path. Open `My project/Assets/_Project/Scenes/MainMenu.unity`, then Play.
2. Fix the logotype in `Scripts/Runtime/OperationsMenu.cs` and the clipped debuff labels in `Scripts/Runtime/RaidHud.cs`. The title and Ops captures are in `My project/Builds/Verification/` on this machine.
3. Update `OperationsMenuBuilder.RegisterScenes` to write the **global** scene list in Unity 6000.6.7f1. The active build profile included MainMenu during play, but the tracked `ProjectSettings/EditorBuildSettings.asset` still lists Hospital first. The installed Editor exposes public writable `EditorBuildSettings.globalScenes`; rebuild the title and verify both the tracked list and a fresh Mac build.
4. Finish the interaction checks above, including Survival and timed treatment. Use a fresh profile or back up and restore the `low-signal-operations-v1` PlayerPrefs key around a test. Web verification remains blocked until the active Editor has Web Build Support.
5. Keep P03 in progress until its remaining checks pass. P03 uses one operation map, one equippable firearm, and human security waves. Customization and Online are intentionally disabled.

## Implementation map

- **Title and build:** `OperationsMenu.cs`, `DeskUi.cs`, `OperationsMenuBuilder.cs`, `MainMenu.unity` and the corridor image captured from the hospital.
- **Inventory and loot:** `RaidInventory.cs`, `RaidHud.cs`, `RaidSupplies.cs` and the hospital interaction loop. Loot sources are attached at runtime to named room anchors; the generated Hospital scene remained untouched.
- **Injuries and combat:** `BodyCondition.cs`, `FpsPrototype.cs`, `HospitalGuard.cs`, `RaidGrenade.cs`, `RaidVision.cs`, and the serialized `GameBalance.asset`. New EditMode coverage is in `BodyConditionTests.cs`.
