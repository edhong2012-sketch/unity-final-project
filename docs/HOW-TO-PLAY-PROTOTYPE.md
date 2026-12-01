# Play LOW SIGNAL in Unity

## Operations

Open `My project` in Unity, then open `Assets/_Project/Scenes/MainMenu.unity` and press **Play**. Select **Operations**, choose **Mission** or **Survival**, select **St. Aldric Regional Hospital**, and press **Confirm**. Pack or remove items on **Game Start** and click **Begin**. Storage sells spares and Gear Shop buys gear with credits. Customization and Online are placeholders. To rebuild the title scene, use **Tools > Operations > Build Title**.

- **Tab** or **Esc > Inventory** opens your carried kit. The encounter keeps running while it is open.
- Hold **F** while looking at a downed guard or supply container, then click an item to transfer it. Spare magazines are consumed when reloading in the hospital.
- Select a medical item in Inventory and then select a region, or press **H** for the first available treatment. Bandages stop bleeding, medkits heal, and surgical kits repair fractures.
- Press **3** to ready a blast grenade, then click **LMB** to throw it. Its shockwave can affect you.
- The two bottom-left bars show leg stamina and arm endurance. The body diagram and active debuffs appear at the upper right.
- **Survival** uses waves of hospital security and the loading dock opens after five minutes.

## Clean Room

Choose **Mission** from the title, or open `Assets/_Project/Scenes/Hospital.unity` directly, press **Play** and click **Deploy** for a practice run. Use **Esc** to pause and release the mouse.

1. Cross the parking lot to the reception entrance, the emergency entrance, or the service entrance.
2. Follow the signs to **Administration**. Press **F** next to the keycard in the director's office.
3. Go to **Restricted Access** and press **F** at the shutter. Take the maintenance stairs to the lab.
4. Press **F** by the sample case in **Cold Storage**, then follow the corridor through the specimen lab to the loading dock.
5. Hold **F** for five seconds at the dock. Releasing **F**, leaving the dock, or taking damage resets the hold. Return to **Operations** from the result screen to select a new deployment. In a direct hospital practice run, **Redeploy** restarts the scene.

Guards investigate nearby footsteps and gunfire. A lit flashlight helps you see around corners and makes you easier to spot. Guards visibly raise their weapons before firing. The mission uses the same reload and magazine-check controls as the firing range.

For the optional Level 2 patient wing, enter through Emergency and take the stairs at the back of the department. The stairs return to Emergency.

To regenerate the hospital, save current scene edits and use **Tools > Level > Build Hospital**, then **Validate Hospital**. The builder uses the three ASCII plans in `Assets/_Project/Data/Levels/`.

## Firing range

Open `My project` in Unity and open `Assets/_Project/Scenes/Sandbox_Combat.unity`. Press Play, focus the Game view and click **Enter Sandbox**. Esc pauses and releases the mouse. Click **Enter Sandbox** again to resume.

- WASD: move; Shift + W: sprint forward.
- C: toggle crouch; Z: toggle prone; Shift + W + Z: dive.
- Q/E: lean. RMB: aim using physical iron sights.
- LMB: fire. X: switch automatic/semi.
- Tap R: reload; hold R: vague magazine check.
- T: flashlight.

Shoot the silhouettes; they react and reset after four seconds. Test low cover, the crouch passage on the left, the prone passage on the right, and the stairs farther down on the left. For the sprint test, head out the open entrance behind the spawn and around the outside wall to the marked lane. Start on the 0 m line with full stamina and hold Shift + W toward the 100 m line. Allow about 32 seconds at rest to refill an empty bar. All reloads draw from unlimited training supplies. The firing range uses training targets. Use **Head Bob** on the pause screen to toggle it for the current run. GameBalance sets the default.

Rebuild with Tools > Prototype > Build FPS Sandbox, then Validate FPS Sandbox.
