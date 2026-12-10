# Filmed animals

The player tiger and the animals that cross the forest are flipbooks cut from AI-generated
green-screen video. The chase camera sits behind the tiger and a little above, the same viewpoint
the rear-view clips were filmed from, so a camera-facing card reads as a real animal.

| Clip | Source | Used for |
| --- | --- | --- |
| TigerRun | a, frames 96-118 | seamless rear-view run cycle, one stride per `Trail.cycles` |
| TigerLeap | b, 333-370 | jump, mapped to `JumpProgress` |
| TigerDuck | b, 403-442 | slide under arches, mapped to the crouch timer |
| TigerFall | b, 545-600 | crash, played on real time behind the rescue screen |
| TigerIdle | a, 256-300 | home screen, front view, ping-pong |
| WildTiger | a, 4-27 | a rare second tiger bounding through the trees |

Swimming and the zip line switch back to the skinned Bengal model. Settings > "Real tiger / 3D tiger" toggles it.

## Rebuilding

```
python SourceArt/Photo/photoclips.py
```

Needs ffmpeg, numpy and opencv-python. It reads `clips.json`, keys the green, crops each clip to one
box, packs 2048 px pages into `Assets/Resources/Photo/` and writes `Clips.txt`.

## Adding a forest animal

`Herds.cs` already knows Sambar, Chital, Elephant, Gaur, Boar, Peacock and Langur. A species shows
up as soon as its clip exists. Generate a 10 s, 1080x1920 video with this prompt (swap the animal):

```
10s vertical video of one photorealistic adult sambar deer walking at a calm steady pace, perfect side view, facing right. The deer walks in place as if on an invisible treadmill and stays centered; it never moves across the screen. Static locked-off camera at shoulder height, no camera movement, no zoom. Wide framing: full body, legs, head, ears and tail always inside the frame with empty space around. Solid flat pure chroma-key green background (#00FF00), no floor, no shadow, no props. Soft even studio light, sharp focus, no motion blur. Smooth, identical walk cycle for the whole video.
```

Save it here, add a video entry (no "ref" needed) and a clip (use `"loop": 1`, `"cell": 256`, `"ground": "union"`, a walk
cycle's frame range) to `clips.json`, using the species name from `Herds.cs` as the clip name, then rerun
the script. Size comes from the body length in `Herds.cs`, not the video.
