using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// Frosted backdrop for menu screens. While on, the chase camera renders at quarter resolution into
// a texture instead of the screen; that frame is downsampled to 1/32 and back with bilinear blits,
// which gives a soft blur for a few cheap copies. Menus then draw it full screen behind glass panels.
sealed class Frost
{
    RenderTexture scene, result;
    Camera eye;
    int frames;
    public bool On { get; private set; }
    // The camera needs one rendered frame before there is anything to blur.
    public bool Ready => On && frames > 1;
    public Texture Texture => result;

    public void Set(Camera camera, bool want)
    {
        if (want == On || camera == null) return;
        On = want;
        eye = camera;
        if (want)
        {
            int w = Max(64, Screen.width / 4), h = Max(64, Screen.height / 4);
            scene = new RenderTexture(w, h, 24) { name = "Frost scene", filterMode = FilterMode.Bilinear };
            result = new RenderTexture(Max(16, w / 2), Max(16, h / 2), 0) { name = "Frost", filterMode = FilterMode.Bilinear };
            eye.targetTexture = scene;
            frames = 0;
        }
        else
        {
            eye.targetTexture = null;
            Release();
        }
    }
    // Call once per frame, before drawing; blurs what the camera rendered last frame.
    public void Blur()
    {
        if (!On || ++frames < 2) return;
        int w = scene.width, h = scene.height;
        var a = RenderTexture.GetTemporary(w / 2, h / 2, 0);
        var b = RenderTexture.GetTemporary(Max(8, w / 4), Max(8, h / 4), 0);
        var c = RenderTexture.GetTemporary(Max(4, w / 8), Max(4, h / 8), 0);
        a.filterMode = b.filterMode = c.filterMode = FilterMode.Bilinear;
        Graphics.Blit(scene, a);
        Graphics.Blit(a, b);
        Graphics.Blit(b, c);
        Graphics.Blit(c, b);
        Graphics.Blit(b, result);
        RenderTexture.ReleaseTemporary(a);
        RenderTexture.ReleaseTemporary(b);
        RenderTexture.ReleaseTemporary(c);
    }
    void Release()
    {
        if (scene) { scene.Release(); Object.Destroy(scene); }
        if (result) { result.Release(); Object.Destroy(result); }
        scene = result = null;
    }
    public void Dispose()
    {
        if (On && eye) eye.targetTexture = null;
        On = false;
        Release();
    }
}
}
