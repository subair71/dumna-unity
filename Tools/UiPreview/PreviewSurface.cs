using System.Collections.Generic;
using UnityEngine;
namespace Dumna
{
    // Stand-in for the UI Toolkit surface: writes each op to Record.Calls in screen pixels for render.py.
    sealed class Surface
    {
        readonly Ui ui;
        bool backdrop;
        public Surface(Ui owner) { ui = owner; }
        public void Frame(float alpha, float slide, float size) { }
        public void Backdrop(Texture scene, bool on) { backdrop = on; }
        static float[] C(Color c) => new[] { c.r, c.g, c.b, c.a };
        public void Commit(List<Op> ops)
        {
            float s = ui.Scale, ox = ui.Left, oy = ui.Top + ui.Slide * s;
            if (backdrop) Record.Calls.Add(new Dictionary<string, object> { ["kind"] = "blur", ["x"] = 0f, ["y"] = 0f, ["w"] = 0f, ["h"] = 0f, ["angle"] = 0f, ["px"] = 0f, ["py"] = 0f });
            foreach (var op in ops)
            {
                var d = new Dictionary<string, object> {
                    ["x"] = ox + op.r.x * s, ["y"] = oy + op.r.y * s, ["w"] = op.r.width * s, ["h"] = op.r.height * s,
                    ["angle"] = op.angle, ["px"] = ox + op.pivot.x * s, ["py"] = oy + op.pivot.y * s, ["color"] = C(op.color) };
                switch (op.kind)
                {
                    case OpKind.Box: d["kind"] = "rect"; d["radius"] = op.radius * s; d["border"] = op.border * s; break;
                    case OpKind.Shadow: d["kind"] = "shadow"; d["radius"] = op.border * s; d["blur"] = op.radius * s; break;
                    case OpKind.Image:
                        var t = op.tex as Texture2D;
                        if (t == null) continue;
                        d["kind"] = "tex"; d["tex"] = t.id; if (t.path != null) d["path"] = t.path; d["mirror"] = op.mirror; d["radius"] = op.radius * s; Record.Textures[t.id] = t; break;
                    case OpKind.Text:
                        d["kind"] = "text"; d["text"] = op.text; d["size"] = op.size * s; d["font"] = op.display ? "display" : "body";
                        d["align"] = op.align.ToString(); d["shade"] = C(op.shade); d["lift"] = op.lift * s; d["edge"] = C(op.edge); d["edgeWidth"] = op.edgeWidth * s; break;
                    case OpKind.Field: d["kind"] = "field"; d["text"] = op.password ? new string('*', op.text.Length) : op.text; d["size"] = op.size * s; break;
                }
                Record.Calls.Add(d);
            }
        }
        public void Dispose() { }
    }
}
