# UI preview

Renders the UI screens to PNG without Unity, for quick design review.
`UnityStubs.cs` stands in for the Unity APIs the scripts use; `PreviewSurface.cs` replaces the UI Toolkit surface and records every draw op;
`Preview.cs` sets up sample game states; `render.py` draws the recorded calls over a forest backdrop.

```
cd Tools/UiPreview
dotnet run            # writes out/*.json and texture dumps (offline: dotnet restore -s <empty folder> first)
python3 render.py     # writes png/*.png (needs Pillow and numpy)
```

The 3D scene, Unity's text layout and touch input are not simulated, so check the result on a phone too.
Update the stubs when the scripts start using a Unity API they don't cover yet.
