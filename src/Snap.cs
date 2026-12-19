using System;
using System.Drawing;

// Compute from the pointer and drag-start rectangles on every event. Snaps
// never accumulate, so releasing Ctrl immediately returns to free movement.
static class Snap {
    internal sealed class Axis {
        public int Delta, Line, From, To;
        public bool Aligned;
        int best, separation=int.MaxValue;
        readonly int min, max, raw;
        public Axis(int requested, int low, int high, int radius) {
            min=Math.Min(0,low); max=Math.Max(0,high);
            raw=Delta=Math.Max(min,Math.Min(max,requested));
            best=radius;
        }
        public void Consider(int source, int target, int gap, int start, int end) {
            int candidate=target-source;
            int distance=Math.Abs(candidate-raw);
            if(candidate<min || candidate>max || distance>best ||
                (distance==best && gap>=separation))return;
            best=distance;separation=gap;
            Delta=candidate;Line=target;Aligned=true;From=start;To=end;
        }
    }
    internal sealed class Result {
        public Axis X,Y;
    }
    static void Compare(Axis axis, int a, int b, int low, int high,
                        int c, int d, int lo, int hi) {
        int gap=Math.Max(0,Math.Max(low-hi,lo-high));
        int from=Math.Min(low,lo),to=Math.Max(high,hi);
        axis.Consider(a,c,gap,from,to);
        axis.Consider(b,d,gap,from,to);
        axis.Consider(a,d,gap,from,to);
        axis.Consider(b,c,gap,from,to);
    }
    public static Result Resolve(Rectangle[] moving, Rectangle[] targets, Size screen,
                                 Point requested, int radius) {
        Rectangle bounds=moving[0];
        foreach(var r in moving)bounds=Rectangle.Union(bounds,r);
        var x=new Axis(requested.X,-bounds.Left,screen.Width-bounds.Right,radius);
        var y=new Axis(requested.Y,-bounds.Top,screen.Height-bounds.Bottom,radius);
        int dx=x.Delta,dy=y.Delta;
        if(radius>0)foreach(var r in moving)foreach(var t in targets) {
            Compare(x,r.Left,r.Right,r.Top+dy,r.Bottom+dy,t.Left,t.Right,t.Top,t.Bottom);
            Compare(y,r.Top,r.Bottom,r.Left+dx,r.Right+dx,t.Top,t.Bottom,t.Left,t.Right);
        }
        return new Result{X=x,Y=y};
    }
}
