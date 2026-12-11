# Dumna · Rise of the Wild
### Shola Forest  ·  Unity Android prototype  ·  0.1.0

This is a standalone Unity 6 C# project for the first forest course. It targets portrait Android ARM64 with IL2CPP and URP. The package ID is `com.bilvok.dumna.shola` so the prototype can coexist with the Flutter version. The two apps have separate saves. The other four environments, ads and purchases are outside this forest prototype.

## Open and play

1. Extract the folder. In Unity Hub, use an activated Unity 6000.0.38f1 installation with Android Build Support, Android SDK & NDK Tools and OpenJDK.
2. Add the directory containing Assets, Packages and ProjectSettings. Allow the first package restore and asset import to finish. The editor builds the URP pipeline, foliage masks and materials on first import. If preparation was interrupted, choose **Dumna → Prepare forest**.
3. Open **Assets/Scenes/Shola.unity** and press Play in a portrait Game view. The scene contains a bootstrap object. The forest, camera and skinned tiger are constructed in Play mode.
4. Tap RUN. Swipe left or right to steer, up to leap over a fallen trunk and down to duck through an arch. Avoid stones by changing lane. In the editor use arrows or A, D, Space and S. Escape pauses. The shield absorbs one hit within 8 seconds. Purple tokens double paw rewards for 10 seconds. Settings controls the fur layer, sun shadows and monsoon weather.

## Build the test APK

Switch the active platform to Android in Build Profiles, then choose **Dumna → Build Android APK**. Alternatively close the editor and run one command from the extracted folder with the editor activated on the same machine.

| Platform | Command |
| --- | --- |
| Windows PowerShell | `./Build-Android.ps1` |
| macOS or Linux | `bash Build-Android.sh` |

Set UNITY_EDITOR to the full path of the editor executable if your install is elsewhere. Output goes to **Builds/Dumna-Shola.apk**. The command-line log goes to **Builds/android.log**. The scripts require a local Unity installation. They do not download it or sign in. Use the default development signing identity for local testing. No distribution credentials are included.

## How the project works

- **Trail.cs** owns steering, speed, timing, obstacles and power-ups. Tests run directly against this file.
  - A wildfire chases the tiger. Logs, branches and missed bends make it stumble and the fire closes in; a second stumble before the fire falls back, or a boulder, ends the run.
  - The path turns right at 40 m and left at 310 m of every 400 m. A sideways swipe inside the turn window takes the bend for 2 coins, otherwise it changes lane. Bends in the first 60 m are automatic. Phone tilt nudges the tiger toward coins.
  - Obstacles come from a hand-designed chunk library in four difficulty tiers. No row puts boulders in all lanes, and chunks keep at least a second between hazards. `Checks` runs a bot through 36 runs of 2400 m at every pace and fails on any stumble.
- **LEVELS mode** (Trail.cs rules, Levels.cs progress): Level 1 is 600 m and each level adds 200 m up to 2400 m; every third level raises the lowest obstacle tier. Finishing pays 40 + 20 per level (capped at level 10) and opens the next of 30 levels. Stars: finish, collect the coin target (about half the coins placed), no stumbles. Home has a level picker; RUN AGAIN after a win plays the next level. Players who finished the old 800 m adventure start with levels 1–2 cleared.
- **Temple Run 2 style power** (Trail.cs): coins fill a power meter (60 coin value). A double tap (B in the editor) spends it on a 5 s Boost: 1.55x speed, no hits, coin pull, and an autopilot that picks lanes, jumps, ducks and takes bends; 1.2 s of grace follows. Head Starts (50 coins each in Den > Skills, up to 9) give a 9 s boost with a double tap in a run's first 40 m. Red coins (worth 2) appear from tier 1 and blue coins (worth 3) from tier 2.
- **Temple Run set pieces**: **Route.cs** holds the centreline as plain math. Every 400 m the 310 m turn is a fork; turning the other way reflects the rest of the course about the incoming heading, so geometry, bends and hazards follow the chosen branch (**SetPieces.cs** draws the other branch, the T wall, and rebuilds sections past a choice). Cliff gaps at 240 m and 650 m of each 800 m circuit must be jumped (a shield springs you over; a continue lands past the gap). Moss Caverns has a mine cart on rails from 488 to 592 m and Firefly Grove ends with a 63 m zip line (centre lane, coins, no hazards). **Rides.cs** moves the cart and zip strap.
- **Missions.cs** holds mission sets: finishing all three raises the score multiplier (up to x30). Tiger coats are characters with a perk each.
- **Wildfire.cs** adds the fire's light and crackle; **Views/RunView.cs** draws the flames, embers, bend cue and score.
- **Forest.cs** builds seven reusable 20-metre sections with separate meshes for the soil, banks, wood, canopy, ferns and boulders. Track positions and the chase camera use the same centreline.
- **Bengal.cs** secondary motion: the head holds level through the stride and turns into lane changes, the spine bends into turns, the tail is a damped spring chain that swings out on turns, whips on landings and lifts through leaps, and effort builds on fast stretches (panting, ears pinned, head low). Standing, the tiger shifts its weight and looks around.
- **Views/MapView.cs** is the level map: 100 levels (each marked LEVEL n) on a winding trail in four chapters, each over its own painted top-down forest (Resources/MapArt, made by SourceArt/MapArt/paint_maps.py), drag to scroll, tap a level for its three star goals and PLAY. Every tenth level is a boss run (the wildfire holds close, stumbles stay dangerous 2 s longer, double reward). Each chapter ends in a chest (150 coins and a Camp chest). The first three runs show a how-to-play card and obstacle hints even with hints off. The Den sells a fourth tiger, the Black panther (magnet lasts 3 s longer).
- **Foley.cs** synthesises the natural sounds at start-up: padded paw falls on leaf litter, stone, mud and water (several takes each, never the same twice in a row), seamless stereo rain loops for a light shower and a downpour built from hiss, rumble and single drops, and distant thunder. LEVELS is the default mode.
- **Herds.cs** sends filmed animals across the forest well off the trail (scenery only, no collisions) once their clips are added; see SourceArt/Photo/README.md. **PhotoClip.cs** reads those flipbook atlases. **Sunbeams.cs** draws slanting sun shafts through the canopy that follow the sun and fade with rain, dusk and fog.
- **Bengal.cs** loads seven skinned surfaces, a 24-joint hierarchy and three sampled actions from Resources/Wild/Bengal.bytes. The tail spans two strides. A separate groom layer carries 20,500 tufts.
- **Monsoon.cs** varies the sunlight, fog, rain and trail smoothness with distance. **Pickups.cs** reuses collectibles and obstacles. **DumnaGame.cs** runs the frame loop, chase camera and screen transitions. Each screen (home, run HUD, pause/result, settings, Den, Camp, ranks, spin, rescue, guide, replay, demo ad) is a `View` in **Views/** that draws itself and handles Back. **UI/Ui.cs** holds the shared palette and drawing kit: views call it once per frame from `LateUpdate` and it records draw ops. **UI/Surface.cs** renders those ops with UI Toolkit, keeping one pooled element per op and only touching styles that changed. Display text uses Lilita One and body text Nunito ExtraBold. **Settings.cs** holds the player options and frame-rate budget.
- **Assets/Editor/DumnaBuild.cs** prepares the shaders and materials, then calls the Android build pipeline.

## Checks and limitations

From this directory run `dotnet run --project Checks` with .NET 8. The standalone tests cover game rules and rig integrity. They do not launch Unity. Runtime C# was also compiled outside Unity against UnityEngine 2021.3.33 reference assemblies as a compatibility check. Editor compilation, URP import, the look and alignment of the scene, APK generation and performance on a phone remain unverified. No Unity Editor or activated Unity installation was available on the build host. This is a source prototype.

For device QA, check first launch, touch controls near the safe area, collisions, resuming after a call, section transitions, fur on and off, rain around 100–250 metres, and score persistence on relaunch. Profile frame time and memory before distribution.

## Optional source art

All baked data is included. To edit the rig or motion, change SourceArt/bakecat.mjs or SourceArt/groom.mjs. From the project root run `npm install --prefix SourceArt` followed by `node SourceArt/bake.mjs` using Node 22. This authoring utility regenerates the Unity binary and skin textures. Unity gameplay has no JavaScript dependency. Asset credits are in NOTICE.txt.

## Unity Build Automation

Select the main branch and the repository root. Use Android ARM64, APK output, and an auto-generated development keystore. Use the Editor version specified in ProjectSettings/ProjectVersion.txt or a compatible supported patch. Under the target's advanced settings, set **Pre-export method** to **DumnaCloud.PreExport**. This creates the URP pipeline, builds and validates the forest materials and sets the Shola scene before Unity exports. Do not use DumnaBuild.Android as a cloud hook because it starts a separate build. Keep automatic builds off for manual testing.
