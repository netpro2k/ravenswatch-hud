using System;
using System.Drawing;

class SnapTests {
    static int count;
    static void Check(bool condition,string label) {
        if(!condition)throw new Exception(label);
        count++;
    }
    static void Main() {
        var screen=new Size(3440,1440);
        var health=new Rectangle(1340,1098,461,140);
        var stats=new Rectangle(1801,1171,300,67);
        var moving=new[]{stats};
        var targets=new[]{health};
        var result=Snap.Resolve(moving,targets,screen,new Point(13,-7),16);
        Check(result.X.Aligned && result.X.Line==health.Right && result.X.Delta==0,"left touching right");
        Check(result.Y.Aligned && result.Y.Line==health.Bottom && result.Y.Delta==0,"matching bottoms");
        result=Snap.Resolve(moving,targets,screen,new Point(13,-7),0);
        Check(!result.X.Aligned && !result.Y.Aligned && result.X.Delta==13 && result.Y.Delta==-7,"free dragging");
        result=Snap.Resolve(moving,targets,screen,new Point(17,0),16);
        Check(!result.X.Aligned && result.X.Delta==17 && result.Y.Aligned,"outside capture radius");
        result=Snap.Resolve(moving,targets,screen,new Point(-460,-74),16);
        Check(result.X.Delta==-461 && result.Y.Delta==-73,"left and top");
        result=Snap.Resolve(moving,targets,screen,new Point(-299,-139),16);
        Check(result.X.Delta==-300 && result.Y.Delta==-140,"right and above");
        result=Snap.Resolve(moving,targets,screen,new Point(-760,65),16);
        Check(result.X.Delta==-761 && result.Y.Delta==67,"left of and below");
        var bar=new Rectangle(1209,1266,1022,152);
        result=Snap.Resolve(new[]{health,stats},new[]{bar},screen,new Point(-127,21),16);
        Check(result.X.Delta==-131 && result.Y.Delta==28,"rigid group to bar");
        result=Snap.Resolve(new[]{health,stats},new[]{bar},screen,new Point(3000,2000),16);
        Check(result.X.Delta==screen.Width-stats.Right && result.Y.Delta==screen.Height-health.Bottom,"group screen limits");
        result=Snap.Resolve(moving,new[]{health,new Rectangle(1795,100,400,100)},screen,new Point(-1,4),16);
        Check(result.X.Line==health.Right,"prefer closest");
        result=Snap.Resolve(new[]{new Rectangle(10,10,40,40)},new[]{new Rectangle(0,0,38,38)},screen,new Point(-10,-10),16);
        Check(result.X.Delta==-10 && result.Y.Delta==-10,"corner");
        Console.WriteLine(count+" snap tests passed");
    }
}
