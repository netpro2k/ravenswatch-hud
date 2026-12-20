using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// Keep the dark scrim interactive. The color-keyed drawing surface above it
// passes mouse events through, so even the empty parts of handles can be dragged.
sealed class Editor : Form {
    sealed class Canvas : Form {
        public Canvas() {
            FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false;
            BackColor=TransparencyKey=Color.Magenta;
            StartPosition=FormStartPosition.Manual; TopMost=true; DoubleBuffered=true;
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {
            get {var cp=base.CreateParams;cp.ExStyle|=0x08000020;return cp;}
        }
    }
    readonly Canvas canvas=new Canvas();
    readonly Hud hud;
    readonly bool oldInset;
    readonly Dictionary<string,Point> oldChanges;
    readonly int unit;
    readonly Font text,small;
    readonly string[] buttons={"Original","Ultrawide inset","Stack health","Cancel","Save   F8"};
    readonly Color gold=Color.FromArgb(254,211,135),ink=Color.FromArgb(21,23,31),pale=Color.FromArgb(240,236,221);
    string selected="Minimap";
    Point start;
    Dictionary<string,Point> drag;
    Snap.Result guides;
    Point pointer;
    bool moved,groupDrag;
    Point partyStart;
    bool saved;
    int pressed=-1;
    public Editor(Hud h,Rectangle bounds,Keys shortcut) {
        buttons[4]="Save   "+shortcut;
        hud=h; oldInset=h.Inset; oldChanges=new Dictionary<string,Point>(h.Changes);
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
        Text="Ravenswatch HUD editor"; ShowInTaskbar=false;TopMost=true;
        Bounds=bounds;BackColor=Color.Black;Opacity=0.20;
        unit=Math.Max(8,Math.Min(Width/76,Height/54));
        text=new Font("Segoe UI",unit*.82f,FontStyle.Bold,GraphicsUnit.Pixel);
        small=new Font("Segoe UI",unit*.72f,FontStyle.Regular,GraphicsUnit.Pixel);
        canvas.Bounds=Bounds;canvas.Paint+=(s,e)=>Draw(e.Graphics);
        Shown+=(s,e)=>{canvas.Show(this);Activate();};
        FormClosed+=(s,e)=>{
            if(!saved && hud.W==Width && hud.H==Height) {
                hud.Inset=oldInset;hud.Changes.Clear();
                foreach(var p in oldChanges)hud.Changes.Add(p.Key,p.Value);
                if(!hud.Game.HasExited)hud.Refresh();
            }
            canvas.Dispose();text.Dispose();small.Dispose();
        };
    }
    Rectangle Button(int i) {return new Rectangle(Width/2+(i*8-20)*unit,unit*2,unit*8-unit/4,unit*2);}
    Rectangle PanelTag(Hud.Panel p) {
        var box=p.Box;
        int w=Math.Min(box.Width,Math.Max(unit*3,unit*(p.Name.Length+3)/2)),h=unit*5/4;
        return new Rectangle(box.Left,box.Top<h?box.Top:box.Top-h,w,h);
    }
    void Label(Graphics g,Rectangle box,string caption,Color color,Color bg,Font font) {
        using(var b=new SolidBrush(bg))g.FillRectangle(b,box);
        TextRenderer.DrawText(g,caption,font,box,color,bg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|
            TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
    }
    void Draw(Graphics g) {
        foreach(var p in hud.Panels.OrderBy(x=>x.Name==selected)){
            var c=p.Name==selected?gold:pale;
            using(var pen=new Pen(c,p.Name==selected?3:2)){
                if(p.Preview)pen.DashStyle=System.Drawing.Drawing2D.DashStyle.Dash;
                g.DrawRectangle(pen,p.Box);
            }
            Label(g,PanelTag(p),p.Name,ink,c,text);
        }
        if(guides!=null)using(var pen=new Pen(Color.FromArgb(98,255,213),Math.Max(2,unit/8))){
            var x=guides.X;var y=guides.Y;
            if(x.Aligned)g.DrawLine(pen,x.Line,x.From-unit,x.Line,x.To+unit);
            if(y.Aligned)g.DrawLine(pen,y.From-unit,y.Line,y.To+unit,y.Line);
        }
        var toolbar=new Rectangle(Width/2-unit*21,unit,unit*42,unit*5);
        using(var b=new SolidBrush(ink))g.FillRectangle(b,toolbar);
        for(int i=0;i<buttons.Length;i++)
            Label(g,Button(i),buttons[i],i==4?ink:pale,i==4?gold:Color.FromArgb(53,56,68),text);
        Label(g,new Rectangle(toolbar.Left,unit*4,toolbar.Width,unit*2),
            "Drag to move    /    Ctrl to snap    /    Shift to group    /    Arrows to nudge    /    Tab to select",pale,ink,small);
    }
    Hud.Panel Hit(Point pt) {
        var order=hud.Panels.OrderByDescending(p=>p.Name==selected).ThenBy(p=>p.Box.Width*p.Box.Height);
        return order.FirstOrDefault(p=>PanelTag(p).Contains(pt)) ?? order.FirstOrDefault(p=>p.Box.Contains(pt));
    }
    public void Finish() {
        try {hud.Save();saved=true;Close();}
        catch(Exception e){MessageBox.Show(this,e.Message,"Unable to save layout");}
    }
    void BeginDrag(Point point) {
        var target=hud.Panels.First(p=>p.Name==selected);
        groupDrag=(ModifierKeys & Keys.Shift)!=0;
        partyStart=hud.PartyOffset;
        drag=hud.Panels.Where(p=>p.Name==selected || (groupDrag && (target.Party?p.Party:target.Side!=0 && p.Side==target.Side)))
            .ToDictionary(p=>p.Name,p=>p.Offset);
        start=pointer=point;moved=false;
    }
    public void RefreshPanels() {
        // A disconnect can change the available handles while the editor is open.
        if(!hud.Panels.Any(p=>p.Name==selected))selected="Minimap";
        if(drag!=null && drag.Keys.Any(name=>!hud.Panels.Any(p=>p.Name==name))){
            drag=null;guides=null;Capture=false;
        }
        canvas.Invalidate();
    }
    void DragTo(Point pt,bool snap) {
        pointer=pt;
        if(!moved && pt==start)return;
        moved=true;
        var group=hud.Panels.Where(p=>drag.ContainsKey(p.Name)).ToArray();
        if(group.Length!=drag.Count){RefreshPanels();return;}
        var boxes=group.Select(p=>{var r=p.Home;r.Offset(drag[p.Name]);return r;}).ToArray();
        var targets=hud.Panels.Where(p=>!drag.ContainsKey(p.Name)).Select(p=>p.Box).ToArray();
        var delta=Snap.Resolve(boxes,targets,ClientSize,new Point(pt.X-start.X,pt.Y-start.Y),
            snap?Math.Max(8,Height/90):0);
        guides=snap?delta:null;
        if(groupDrag && group.Any(p=>p.Party))
            hud.MoveParty(new Point(partyStart.X+delta.X.Delta,partyStart.Y+delta.Y.Delta));
        foreach(var p in group){
            if(groupDrag && p.Party)continue;
            var origin=drag[p.Name];hud.Move(p,new Point(origin.X+delta.X.Delta,origin.Y+delta.Y.Delta));
        }
        hud.Refresh();RefreshPanels();
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        if(e.Button!=MouseButtons.Left)return;
        for(int i=0;i<buttons.Length;i++)if(Button(i).Contains(e.Location)){pressed=i;return;}
        var panel=Hit(e.Location);
        if(panel==null)return;
        selected=panel.Name;BeginDrag(e.Location);Capture=true;canvas.Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        if(drag!=null && e.Button==MouseButtons.Left)DragTo(e.Location,(ModifierKeys & Keys.Control)!=0);
        else Cursor=Hit(e.Location)!=null?Cursors.SizeAll:Cursors.Default;
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        if(drag!=null && e.Button==MouseButtons.Left)DragTo(e.Location,(ModifierKeys & Keys.Control)!=0);
        drag=null;guides=null;Capture=false;canvas.Invalidate();
        int i=pressed;pressed=-1;
        if(i<0 || !Button(i).Contains(e.Location)) return;
        if(i==4)Finish();
        else if(i==3)Close();
        else {hud.Preset(i!=0,i==2);RefreshPanels();}
    }
    protected override void OnKeyUp(KeyEventArgs e) {
        if(e.KeyCode==Keys.ControlKey && drag!=null)DragTo(pointer,false);
        if(e.KeyCode==Keys.Escape)Close();
        else if(e.KeyCode==Keys.Enter)Finish();
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
        var key=keyData & Keys.KeyCode;
        if(key==Keys.Escape || key==Keys.Enter)return true;
        if(drag!=null){
            if(key==Keys.ControlKey)DragTo(pointer,true);
            return true;
        }
        if(key==Keys.Tab){
            int index=hud.Panels.FindIndex(x=>x.Name==selected);
            selected=hud.Panels[(index+1)%hud.Panels.Count].Name;canvas.Invalidate();return true;
        }
        if(key>=Keys.Left && key<=Keys.Down){
            int n=(keyData&Keys.Control)!=0?10:1;
            BeginDrag(Point.Empty);DragTo(new Point(key==Keys.Left?-n:key==Keys.Right?n:0,key==Keys.Up?-n:key==Keys.Down?n:0),false);
            drag=null;return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }
}
