using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// Wild animals filmed side-on that cross the forest well off the trail as the tiger runs past.
// Scenery only: they never enter the lanes and have no collisions. A species appears once its clip
// (Resources/Photo/<clip>0.png, made by SourceArt/Photo/photoclips.py) is in the project.
public sealed class Herds
{
    sealed class Species
    {
        public string clip; public float length, speed, rarity; public int group;
        public PhotoClip frames;
    }
    // Clip name, body length in metres, walking speed in m/s, largest group size.
    static readonly Species[] catalogue =
    {
        new Species { clip = "Sambar",   length = 2.1f, speed = 1.3f, group = 3 },
        new Species { clip = "Chital",   length = 1.5f, speed = 1.6f, group = 5 },
        new Species { clip = "Elephant", length = 5.6f, speed = 1.2f, group = 3 },
        new Species { clip = "Gaur",     length = 3.0f, speed = 1.1f, group = 3 },
        new Species { clip = "Boar",     length = 1.4f, speed = 1.5f, group = 4 },
        new Species { clip = "Peacock",  length = 1.9f, speed = .8f,  group = 2 },
        new Species { clip = "Langur",   length = 1.3f, speed = 1.4f, group = 3 },
        // Another tiger bounding through the trees: rare, so it stays a surprise.
        new Species { clip = "WildTiger",length = 2.7f, speed = 6.5f, group = 1, rarity = .75f },
    };
    const float Block = 70, Ahead = 62;
    readonly Species[] present;
    readonly PhotoCard[] cards = new PhotoCard[12];
    // One crossing per block of trail, keyed by block so it is the same every run.
    struct Crossing { public int block; public float seen; }
    readonly Crossing[] crossings = new Crossing[3];
    public Herds()
    {
        var template = PhotoCard.Template;
        var list = new System.Collections.Generic.List<Species>();
        foreach (var s in catalogue)
        {
            s.frames = PhotoClip.Get(s.clip);
            if (s.frames != null && s.frames.Ready) list.Add(s);
        }
        present = list.ToArray();
        if (template == null || present.Length == 0) return;
        for (int i = 0; i < cards.Length; i++) { cards[i] = new PhotoCard("Wild animal " + i, template); cards[i].Visible = false; }
        for (int i = 0; i < crossings.Length; i++) crossings[i].block = int.MinValue;
    }
    static float Hash(int a, int b) { uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffffff) / 16777216f; }
    public void Reset() { for (int i = 0; i < crossings.Length; i++) crossings[i].block = int.MinValue; }
    public void Draw(Trail run, Camera eye, float time, bool active, int quality)
    {
        if (cards[0] == null) return;
        int used = 0;
        if (active && quality >= 1)
        {
            float d = run.distance;
            int first = FloorToInt((d - 6) / Block), last = FloorToInt((d + Ahead) / Block);
            for (int b = first; b <= last; b++)
            {
                // Roughly two blocks in three hold a crossing; fewer on lower graphics settings.
                if (b < 1 || Hash(b, 1) > (quality >= 2 ? .68f : .4f)) continue;
                float z = b * Block + 10 + 45 * Hash(b, 2);
                if (z < d - 6 || z > d + Ahead || Trail.Ford(z) || ((int)z / 200) % 4 == 2) continue;
                var s = present[FloorToInt(Hash(b, 3) * present.Length) % present.Length];
                if (Hash(b, 8) < s.rarity) continue;
                // The clock for a crossing starts the first frame it comes within sight.
                int slot = -1;
                for (int i = 0; i < crossings.Length; i++) if (crossings[i].block == b) slot = i;
                if (slot < 0)
                {
                    slot = 0;
                    for (int i = 1; i < crossings.Length; i++) if (crossings[i].block < crossings[slot].block) slot = i;
                    crossings[slot] = new Crossing { block = b, seen = time };
                }
                float walked = (time - crossings[slot].seen) * s.speed;
                int side = Hash(b, 4) < .5f ? -1 : 1;
                // Most walk away from the trail into the trees; some come down from the slope.
                bool outward = Hash(b, 5) < .65f;
                float start = outward ? 6.2f + 2 * Hash(b, 6) : 15 + 3 * Hash(b, 6);
                int count = 1 + FloorToInt(Hash(b, 7) * s.group);
                float scale = s.length / Max(.1f, s.frames.width);
                for (int k = 0; k < count && used < cards.Length; k++)
                {
                    // Followers trail the leader by about a body length, a little up or down the slope.
                    float along = z + (k == 0 ? 0 : (Hash(b, 10 + k) - .5f) * 3);
                    float lateral = start + (outward ? 1 : -1) * (walked - k * s.length * (1.1f + .4f * Hash(b, 20 + k)));
                    if (lateral < 5.6f || lateral > 19) continue;
                    var ground = Forest.ForestFloor(along, side * lateral);
                    // Facing right in the clip: moving toward the camera's right needs no mirror.
                    bool right = (side > 0) == outward;
                    var card = cards[used++];
                    var clip = s.frames;
                    card.Visible = true;
                    card.Show(clip, clip.At(time * (.94f + .12f * Hash(b, 30 + k)) + k * .37f), scale * (.88f + .2f * Hash(b, 40 + k)), !right);
                    card.Face(ground, eye.transform.position);
                    card.SetTint(PhotoTiger.SceneLight());
                }
            }
        }
        for (int i = used; i < cards.Length; i++) cards[i].Visible = false;
    }
    public void Dispose() { foreach (var c in cards) c?.Dispose(); }
}
}
