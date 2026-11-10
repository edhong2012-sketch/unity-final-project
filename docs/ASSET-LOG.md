# Asset & Licence Log

Every third-party asset (model, texture, HDRI, sound, font, base mesh, animation) gets one row **in the same commit that adds it**. Assets we make ourselves with bpy don't need a row unless they're built from a third-party source.

| Path in project | What | Source URL | Author | Licence | Credit required? | Added (date / task) |
|---|---|---|---|---|---|---|
| `My project/Assets/ThirdParty/TextMesh Pro/` | TMP essentials, shaders, Liberation Sans font and licence | Installed `com.unity.ugui` TMP Essential Resources | Unity Technologies; Liberation font authors | Bundled TMP licence / Liberation Sans SIL OFL (included) | See included font licence | 2026-11-09 / P01 |
| `My project/Assets/_Project/Art/Fonts/Prototype.asset` | Generated SDF atlas from installed Roboto Mono | `Packages/com.unity.dt.app-ui/PackageResources/Fonts/RobotoMono-Regular.ttf` | Google / Roboto Mono authors | Apache 2.0, bundled with installed package | Preserve bundled licence | 2026-11-09 / P01 |
| `My project/Assets/{Settings,Scenes,TutorialInfo,Readme.asset,InputSystem_Actions.inputactions}` (and metas) | Existing Universal 3D template assets, sample scene, readme scripts/style/icon and default input actions | Installed Unity Universal 3D project template | Unity Technologies | Unity template/package terms; bundled resources | Preserve supplied notices | 2026-11-09 / P01 integration + T01 |
