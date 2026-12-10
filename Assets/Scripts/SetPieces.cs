using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// Temple Run style set pieces built into the forest sections: the second branch at each fork,
// cliff gaps, mine cart rails through Moss Caverns and the zip line over Firefly Grove.
public sealed partial class Forest
{
    // Height of the zip line rope above the trail, with a gentle sag between the posts.
    public static float RopeHeight(float z)
    {
        float u = Clamp01(Repeat(z - Trail.ZipStart, 800) / Trail.ZipLength);
        return 5.1f - .7f * Sin(u * PI);
    }
    sealed partial class Segment
    {
        Surface steel, chasm;
        public int version = int.MinValue;
        void SetPieceSurfaces(Transform t)
        {
            steel = new Surface("Steel", t);
            chasm = new Surface("Silt", t);
        }
        void SetPieceFlush() { steel.Commit(); chasm.Commit(); }

        // ---- Forks
        // The fork whose second branch reaches into this section, or NaN.
        static float ForkNear(int z0)
        {
            float f = Route.ForkAfter(z0 - Route.BranchLength - 15);
            return f <= z0 + Length + 15 ? f : float.NaN;
        }
        // Side (+1 right, -1 left) of the main path that the other branch leaves on.
        static int OpenSide(float fork) => -(-1 * Route.Sign(fork) * (Route.Flipped(fork) ? -1 : 1));
        int open;
        float fork;
        void PrepareFork(int z0)
        {
            fork = ForkNear(z0);
            open = float.IsNaN(fork) ? 0 : OpenSide(fork);
        }
        bool Cleared(int side) => open != 0 && side == open;
        static Vector3 Alt(float z, float f)
        {
            Route.Alternate(z, f, out float x, out float h, out float y);
            return new Vector3(x, h, y);
        }
        static Vector3 AltRight(float z, float f) => Vector3.Cross(Vector3.up, (Alt(z + .12f, f) - Alt(z - .12f, f)).normalized);
        void Branch(int z0)
        {
            if (open == 0) return;
            float from = Max(z0, fork), to = Min(z0 + Length, fork + Route.BranchLength);
            for (float z = from; z < to; z++)
            {
                Vector3 a = Alt(z, fork), b = Alt(z + 1, fork), ra = AltRight(z, fork), rb = AltRight(z + 1, fork);
                var lift = U * .015f;
                floor.Face(a - ra * 2.5f + lift, b - rb * 2.5f + lift, b + rb * 2.5f + lift, a + ra * 2.5f + lift, 0, z * .2f, 1, (z + 1) * .2f);
                foreach (int s in sides)
                {
                    var na = a + ra * 2.5f * s; var nb = b + rb * 2.5f * s;
                    var va = a + ra * 3.1f * s + U * .1f; var vb = b + rb * 3.1f * s + U * .1f;
                    if (s < 0) grass.Face(va, vb, nb, na, .06f, z * .2f, .18f, (z + 1) * .2f);
                    else grass.Face(na, nb, vb, va, .74f, z * .2f, .86f, (z + 1) * .2f);
                    // Flat forest floor around the branch once it has left the main path.
                    if (z > fork + 14)
                    {
                        var fa = a + ra * 16 * s - U * .04f; var fb = b + rb * 16 * s - U * .04f;
                        if (s < 0) earth.Face(fa, fb, vb, va, 0, z * .2f, 4, (z + 1) * .2f);
                        else earth.Face(va, vb, fb, fa, 0, z * .2f, 4, (z + 1) * .2f);
                    }
                }
                // Trees line the branch so it reads as a real path into the forest.
                if (z > fork + 18 && (int)z % 4 == 0)
                    foreach (int s in sides) { Tree(a + ra * R(5.5f, 9) * s - U * .1f, R(7, 12)); Plant(a + ra * R(3.2f, 4.6f) * s, R(.5f, 1.1f)); }
            }
            // The T: trees and rocks straight ahead of the fork, and a wall where the branch leaves view.
            if (fork >= z0 && fork < z0 + Length)
            {
                Basis(fork);
                for (int k = -4; k <= 4; k++)
                {
                    Tree(P(k * 3.2f + R(-.6f, .6f), -.2f, 31 + R(0, 4)), R(9, 14));
                    Rock(P(k * 3.2f + 1.4f, -.15f, 28.5f + R(0, 1.5f)), R(.7f, 1.6f));
                }
            }
            if (fork + Route.BranchLength > z0 && fork + Route.BranchLength <= z0 + Length)
            {
                float e = fork + Route.BranchLength;
                Vector3 c = Alt(e, fork), r = AltRight(e, fork), f = Vector3.Cross(r, U);
                for (int k = -3; k <= 3; k++) { Rock(c + r * k * 1.7f + f * R(-.4f, .8f), R(1.2f, 2.2f)); Tree(c + r * k * 2.6f + f * R(2, 5), R(9, 14)); }
            }
        }

        // ---- Cliff gaps: no path, a stone chasm instead.
        static bool Gap(float z) => Trail.InGap(z + .5f);
        void Chasm(TrailRow near, TrailRow far, float z)
        {
            var down = U * 7;
            stone.Face(near.leftVerge - down, far.leftVerge - down, far.leftVerge, near.leftVerge, 0, 0, 1, 3);
            stone.Face(near.rightVerge, far.rightVerge, far.rightVerge - down, near.rightVerge - down, 0, 0, 1, 3);
            chasm.Face(near.leftVerge - down, near.rightVerge - down, far.rightVerge - down, far.leftVerge - down);
            if (!Gap(z - 1)) stone.Face(near.leftVerge, near.rightVerge, near.rightVerge - down, near.leftVerge - down, 0, 0, 3, 3);
            if (!Gap(z + 1)) stone.Face(far.rightVerge, far.leftVerge, far.leftVerge - down, far.rightVerge - down, 0, 0, 3, 3);
        }

        // ---- Mine cart rails: sleepers and two rails per lane, with timber portals at each end.
        void Rails(int z0)
        {
            for (int k = 0; k < Length; k++)
            {
                float z = z0 + k;
                if (Trail.CartAt(z + .5f) <= 0) continue;
                Basis(z + .5f);
                wood.Face(P(-2.7f, .03f, -.13f), P(-2.7f, .03f, .13f), P(2.7f, .03f, .13f), P(2.7f, .03f, -.13f), 0, 0, 4, .3f);
                for (int lane = -1; lane <= 1; lane++)
                    foreach (int s in sides)
                    {
                        float x = lane * 1.85f + s * .42f;
                        Vector3 a = Point(z, x), b = Point(z + 1, x);
                        Vector3 r = Heading(z) * Vector3.right * .045f, h = U * .12f;
                        steel.Face(a + h - r, b + h - r, b + h + r, a + h + r);
                        steel.Face(a - r, b - r, b + h - r, a + h - r);
                        steel.Face(a + h + r, b + h + r, b + r, a + r);
                    }
                bool first = Trail.CartAt(z - .5f) <= 0, last = Trail.CartAt(z + 1.5f) <= 0;
                if (first || last)
                {
                    foreach (int s in sides) Limb(P(s * 3.3f, -.3f, 0), P(s * 3.3f, 4.2f, 0), .2f, .17f, 8);
                    Limb(P(-3.6f, 4, 0), P(3.6f, 4, 0), .22f, .22f, 8);
                }
            }
        }

        // ---- Zip line: posts at both ends and a rope down the centre of the trail.
        void Rope(int z0)
        {
            float start = Floor((z0 - Trail.ZipStart + 40) / 800) * 800 + Trail.ZipStart;
            float from = start - 3, to = start + Trail.ZipLength + 3;
            if (start < Trail.ZipStart || to < z0 || from > z0 + Length) return;
            for (float z = Max(z0, from); z < Min(z0 + Length, to); z += 2)
            {
                Vector3 a = Line(z) + U * RopeHeight(z), b = Line(z + 2) + U * RopeHeight(z + 2);
                Limb(a, b, .035f, .035f, 5);
            }
            foreach (float end in new[] { from, to })
                if (end >= z0 && end < z0 + Length)
                {
                    Basis(end);
                    foreach (int s in sides) Limb(P(s * 1.3f, -.3f, 0), P(s * .25f, 5.6f, 0), .19f, .14f, 8);
                    Limb(P(-.8f, 5.25f, 0), P(.8f, 5.25f, 0), .12f, .12f, 6);
                }
        }
    }
}
}
