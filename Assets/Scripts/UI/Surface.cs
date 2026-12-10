using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UiLabel = UnityEngine.UIElements.Label;
namespace Dumna
{
// UI Toolkit renderer for the ops Ui records. Each op index keeps one pooled element of its kind,
// so a screen that draws the same layout every frame only changes the styles whose values moved.
// The panel scale equals the canvas scale, so one panel unit is one canvas unit.
sealed class Surface
{
    sealed class Node
    {
        public VisualElement el;
        public OpKind kind;
        public Op last;
        public bool shown = true, fresh = true;
    }
    readonly Ui ui;
    readonly GameObject host;
    readonly UIDocument doc;
    readonly PanelSettings settings;
    readonly VisualElement canvas = new VisualElement { name = "Canvas", pickingMode = PickingMode.Ignore };
    // Full-screen blurred scene behind menus; outside the canvas so screen transitions don't fade it.
    readonly VisualElement backdrop = new VisualElement { name = "Backdrop", pickingMode = PickingMode.Ignore };
    readonly VisualElement tint = new VisualElement { name = "Tint", pickingMode = PickingMode.Ignore };
    Texture backdropTexture;
    bool backdropOn = true;
    readonly List<Node> nodes = new List<Node>(256);
    readonly FontDefinition display, body;
    Texture2D shadow;
    const int ShadowSize = 64, ShadowEdge = 32;
    float scale = -1, left = float.NaN, top = float.NaN, height = -1, opacity = -1, offset = float.NaN, grow = -1;

    public Surface(Ui owner)
    {
        ui = owner;
        settings = ScriptableObject.CreateInstance<PanelSettings>();
        settings.name = "Dumna panel";
        var theme = Resources.Load<ThemeStyleSheet>("UI/DumnaTheme");
        if (theme) settings.themeStyleSheet = theme;
        settings.scaleMode = PanelScaleMode.ConstantPixelSize;
        settings.scale = 1;
        settings.sortingOrder = 100;
        settings.clearColor = false;
        host = new GameObject("Dumna UI");
        Object.DontDestroyOnLoad(host);
        doc = host.AddComponent<UIDocument>();
        doc.panelSettings = settings;
        var displayFont = Resources.Load<Font>("UI/LilitaOne");
        var bodyFont = Resources.Load<Font>("UI/Nunito");
        display = displayFont ? FontDefinition.FromFont(displayFont) : default;
        body = bodyFont ? FontDefinition.FromFont(bodyFont) : display;
        canvas.style.position = Position.Absolute;
        canvas.style.width = 390;
        foreach (var e in new[] { backdrop, tint })
        {
            e.style.position = Position.Absolute;
            e.style.left = e.style.top = e.style.right = e.style.bottom = 0;
        }
        backdrop.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
        backdrop.Add(tint);
        Backdrop(null, false);
        canvas.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50), 0);
    }

    // Places the canvas inside the safe area and applies the screen transition: fade, slide and a small grow.
    public void Frame(float alpha, float slide, float size)
    {
        var root = doc.rootVisualElement;
        if (root == null) return;
        if (canvas.parent != root)
        {
            root.pickingMode = PickingMode.Ignore;
            root.Add(backdrop);
            root.Add(canvas);
        }
        if (ui.Scale != scale) { scale = ui.Scale; settings.scale = scale; }
        if (ui.Left / scale != left) { left = ui.Left / scale; canvas.style.left = left; }
        if (ui.Top / scale != top) { top = ui.Top / scale; canvas.style.top = top; }
        if (ui.Height != height) { height = ui.Height; canvas.style.height = height; }
        if (alpha != opacity) { opacity = alpha; canvas.style.opacity = alpha; }
        if (slide != offset) { offset = slide; canvas.style.translate = new Translate(0, slide); }
        if (size != grow) { grow = size; canvas.style.scale = new Scale(new Vector3(size, size, 1)); }
    }

    // Shows the blurred scene, or a dark fill until the first blurred frame exists, with a slight darkening.
    public void Backdrop(Texture scene, bool on)
    {
        if (on != backdropOn)
        {
            backdropOn = on;
            backdrop.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            tint.style.backgroundColor = new Color(0, .03f, .02f, .28f);
        }
        if (!on || scene == backdropTexture) return;
        backdropTexture = scene;
        backdrop.style.backgroundColor = Ui.Dark;
        backdrop.style.backgroundImage = scene is RenderTexture rt ? Background.FromRenderTexture(rt) : new StyleBackground(StyleKeyword.None);
    }

    public void Commit(List<Op> ops)
    {
        if (canvas.parent == null) return;
        for (int i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
            Node node = i < nodes.Count ? nodes[i] : null;
            if (node == null || node.kind != op.kind)
            {
                var made = new Node { kind = op.kind, el = Create(op.kind) };
                if (node == null) { nodes.Add(made); canvas.Add(made.el); }
                else { canvas.RemoveAt(i); canvas.Insert(i, made.el); nodes[i] = made; }
                node = made;
            }
            if (!node.shown) { node.el.style.display = DisplayStyle.Flex; node.shown = true; }
            Apply(node, op);
        }
        for (int i = ops.Count; i < nodes.Count; i++)
            if (nodes[i].shown) { nodes[i].el.style.display = DisplayStyle.None; nodes[i].shown = false; }
    }

    VisualElement Create(OpKind kind)
    {
        VisualElement e;
        if (kind == OpKind.Text)
        {
            var label = new UiLabel { pickingMode = PickingMode.Ignore };
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.overflow = Overflow.Visible;
            e = label;
        }
        else if (kind == OpKind.Field)
        {
            var field = new TextField { maskChar = '*' };
            field.style.unityFontDefinition = body;
            field.RegisterValueChangedCallback(change =>
            {
                int at = canvas.IndexOf(field);
                if (at >= 0 && at < nodes.Count) ui.edits[nodes[at].last.key] = change.newValue;
            });
            var input = field.Q(className: TextField.inputUssClassName);
            if (input != null)
            {
                input.style.backgroundColor = Color.clear;
                input.style.borderTopWidth = input.style.borderBottomWidth = input.style.borderLeftWidth = input.style.borderRightWidth = 0;
                input.style.color = Color.white;
                input.style.unityFontDefinition = body;
                input.style.fontSize = 15;
            }
            e = field;
        }
        else e = new VisualElement { pickingMode = PickingMode.Ignore };
        e.style.position = Position.Absolute;
        e.style.marginLeft = e.style.marginRight = e.style.marginTop = e.style.marginBottom = 0;
        e.style.paddingLeft = e.style.paddingRight = e.style.paddingTop = e.style.paddingBottom = 0;
        if (kind == OpKind.Image || kind == OpKind.Shadow)
            e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
        if (kind == OpKind.Shadow) e.style.backgroundImage = Background.FromTexture2D(Shadow());
        return e;
    }

    void Apply(Node node, Op op)
    {
        var e = node.el;
        var s = e.style;
        var was = node.last;
        bool all = node.fresh;
        node.fresh = false;
        node.last = op;
        var r = op.r;
        if (op.kind == OpKind.Shadow)
        {
            float blur = op.radius;
            r = new Rect(r.x - blur, r.y - blur, r.width + 2 * blur, r.height + 2 * blur);
            if (all || was.radius != op.radius || was.border != op.border)
            {
                // The texture's edge is half blur and half corner; scale it to this shadow's blur plus radius.
                float edge = Mathf.Min(blur * 2 + op.border * .6f, Mathf.Min(r.width, r.height) / 2);
                s.unitySliceLeft = s.unitySliceRight = s.unitySliceTop = s.unitySliceBottom = ShadowEdge;
                s.unitySliceScale = edge / ShadowEdge;
            }
        }
        var wr = was.kind == OpKind.Shadow ? new Rect(was.r.x - was.radius, was.r.y - was.radius, was.r.width + 2 * was.radius, was.r.height + 2 * was.radius) : was.r;
        if (all || wr.x != r.x) s.left = r.x;
        if (all || wr.y != r.y) s.top = r.y;
        if (all || wr.width != r.width) s.width = r.width;
        if (all || wr.height != r.height) s.height = r.height;
        if (all || was.angle != op.angle || was.pivot != op.pivot || was.mirror != op.mirror || (op.angle != 0 && wr.position != r.position))
        {
            s.rotate = new Rotate(new Angle(op.angle, AngleUnit.Degree));
            s.scale = new Scale(new Vector3(op.mirror ? -1 : 1, 1, 1));
            s.transformOrigin = op.angle != 0
                ? new TransformOrigin(op.pivot.x - r.x, op.pivot.y - r.y, 0)
                : new TransformOrigin(Length.Percent(50), Length.Percent(50), 0);
        }
        switch (op.kind)
        {
            case OpKind.Box:
                if (all || was.color != op.color || was.border != op.border)
                {
                    s.backgroundColor = op.border > 0 ? Color.clear : op.color;
                    var line = op.border > 0 ? op.color : Color.clear;
                    s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = line;
                    s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = op.border;
                }
                Radius(s, all || was.radius != op.radius, op.radius);
                break;
            case OpKind.Image:
                if (all || was.tex != op.tex)
                    s.backgroundImage = op.tex is RenderTexture rt ? Background.FromRenderTexture(rt) : Background.FromTexture2D(op.tex as Texture2D);
                if (all || was.color != op.color) s.unityBackgroundImageTintColor = op.color;
                Radius(s, all || was.radius != op.radius, op.radius);
                break;
            case OpKind.Shadow:
                if (all || was.color != op.color) s.unityBackgroundImageTintColor = op.color;
                break;
            case OpKind.Text:
                var label = (UiLabel)e;
                if (all || was.text != op.text) label.text = op.text;
                if (all || was.size != op.size) s.fontSize = op.size;
                if (all || was.color != op.color) s.color = op.color;
                if (all || was.align != op.align) s.unityTextAlign = op.align;
                if (all || was.display != op.display) s.unityFontDefinition = op.display ? display : body;
                if (all || was.shade != op.shade || was.lift != op.lift)
                    s.textShadow = new TextShadow { color = op.shade, offset = new Vector2(op.lift * .4f, op.lift), blurRadius = op.lift * 1.6f };
                if (all || was.edge != op.edge || was.edgeWidth != op.edgeWidth)
                {
                    s.unityTextOutlineColor = op.edge;
                    s.unityTextOutlineWidth = op.edgeWidth;
                }
                break;
            case OpKind.Field:
                var field = (TextField)e;
                if (all || was.password != op.password) field.isPasswordField = op.password;
                if (all || was.max != op.max) field.maxLength = op.max;
                if (all || was.size != op.size) s.fontSize = op.size;
                bool focused = field.focusController != null && field.focusController.focusedElement == field;
                if (!focused && field.value != op.text) field.SetValueWithoutNotify(op.text);
                break;
        }
    }
    static void Radius(IStyle s, bool changed, float radius)
    {
        if (changed) s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = radius;
    }
    // A soft rounded square: an opaque centre that fades out over the outer half of each edge.
    Texture2D Shadow()
    {
        if (shadow) return shadow;
        shadow = new Texture2D(ShadowSize, ShadowSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[ShadowSize * ShadowSize];
        const float half = ShadowSize / 2f;
        for (int j = 0; j < ShadowSize; j++)
            for (int i = 0; i < ShadowSize; i++)
            {
                // The slice lines meet at the centre, so each quadrant is one rounded corner and the
                // stretched centre row and column carry the straight-edge falloff.
                float x = i + .5f - half, y = j + .5f - half, d = Mathf.Sqrt(x * x + y * y);
                float a = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - 6) / (half - 6)));
                px[j * ShadowSize + i] = new Color32(255, 255, 255, (byte)(255 * a * a));
            }
        shadow.SetPixels32(px);
        shadow.Apply();
        return shadow;
    }
    public void Dispose()
    {
        if (host) Object.Destroy(host);
        if (settings) Object.Destroy(settings);
        if (shadow) Object.Destroy(shadow);
    }
}
}
