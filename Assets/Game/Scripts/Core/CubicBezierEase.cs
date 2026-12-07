using System;

namespace KraftForm.Core
{
    /// <summary>
    /// CSS <c>cubic-bezier(x1, y1, x2, y2)</c> timing function: the curve from (0,0) to (1,1) with control points
    /// (x1,y1) and (x2,y2), read as y at a given x. Solved like browsers do: a few Newton steps on x(t), then bisection
    /// when the slope is too flat. Pure and allocation free; values checked against CSS in CubicBezierEaseTests.
    /// </summary>
    public readonly struct CubicBezierEase
    {
        public readonly float X1, Y1, X2, Y2;

        public CubicBezierEase(float x1, float y1, float x2, float y2) { X1 = x1; Y1 = y1; X2 = x2; Y2 = y2; }

        /// <summary>y of the curve at <paramref name="x"/> (clamped to 0..1). y may leave 0..1 when a control y does.</summary>
        public float Eval(float x) => Eval(x, X1, Y1, X2, Y2);

        /// <summary>CSS cubic-bezier(x1, y1, x2, y2) at time x.</summary>
        public static float Eval(float x, float x1, float y1, float x2, float y2)
        {
            if (x <= 0) return 0;
            if (x >= 1) return 1;
            double t = SolveT(x, x1, x2);
            return (float)Coord(t, y1, y2);
        }

        /// <summary>One coordinate of the curve at parameter t (endpoints 0 and 1).</summary>
        static double Coord(double t, double a, double b)
        {
            double u = 1 - t;
            return 3 * u * u * t * a + 3 * u * t * t * b + t * t * t;
        }

        static double Slope(double t, double a, double b)
        {
            double u = 1 - t;
            return 3 * u * u * a + 6 * u * t * (b - a) + 3 * t * t * (1 - b);
        }

        static double SolveT(double x, double x1, double x2)
        {
            double t = x;
            for (int i = 0; i < 8; i++)
            {
                double err = Coord(t, x1, x2) - x;
                if (Math.Abs(err) < 1e-7) return t;
                double d = Slope(t, x1, x2);
                if (Math.Abs(d) < 1e-6) break;
                t -= err / d;
                if (t < 0 || t > 1) break;
            }
            double lo = 0, hi = 1;
            t = x;
            for (int i = 0; i < 40; i++)
            {
                double v = Coord(t, x1, x2);
                if (Math.Abs(v - x) < 1e-7) break;
                if (v < x) lo = t; else hi = t;
                t = (lo + hi) * 0.5;
            }
            return t;
        }

        // ---------- the curves of the screen and popup transitions (owner pick "E, triangle tiles", 2026-12-07) ----------

        /// <summary>Wave pacing of the tile delays: cubic-bezier(.45,0,.55,1).</summary>
        public static readonly CubicBezierEase Pacing = new CubicBezierEase(0.45f, 0f, 0.55f, 1f);
        /// <summary>A tile flipping away (forward): cubic-bezier(.7,0,.84,0).</summary>
        public static readonly CubicBezierEase FlipOut = new CubicBezierEase(0.7f, 0f, 0.84f, 0f);
        /// <summary>A tile flipping in (back): cubic-bezier(.45,0,.55,1).</summary>
        public static readonly CubicBezierEase FlipIn = new CubicBezierEase(0.45f, 0f, 0.55f, 1f);
        /// <summary>Popup opening: cubic-bezier(.22,1,.36,1).</summary>
        public static readonly CubicBezierEase PopupOpen = new CubicBezierEase(0.22f, 1f, 0.36f, 1f);
        /// <summary>Popup closing: cubic-bezier(.55,0,1,.45).</summary>
        public static readonly CubicBezierEase PopupClose = new CubicBezierEase(0.55f, 0f, 1f, 0.45f);
        /// <summary>Level-clear confetti: cubic-bezier(.1,.8,.3,1).</summary>
        public static readonly CubicBezierEase Burst = new CubicBezierEase(0.1f, 0.8f, 0.3f, 1f);
    }
}
