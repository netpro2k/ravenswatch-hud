using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

// Ravenswatch 1.06.02.03. The UI root and window layout are documented in
// RSMM's docs/_re/ui-hud-builders.md. Only change the local HUD.
sealed partial class Hud : IDisposable {
    const string Build = "E04DB5C457DD301016E2F22D18BD780B368AE9E3A34653FA363457B42DD17A68";
    [DllImport("kernel32")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32")] static extern bool ReadProcessMemory(IntPtr h,long p,byte[] b,int n,out IntPtr read);
    [DllImport("kernel32")] static extern bool WriteProcessMemory(IntPtr h,long p,byte[] b,int n,out IntPtr written);
    readonly IntPtr handle;
    readonly long image;
    public readonly Process Game;
    public int W,H;
    public bool Ready;
    public List<Panel> Panels = new List<Panel>();
    public readonly Dictionary<string,Point> Changes = new Dictionary<string,Point>();
    public bool Inset = true;
    public int Margin { get { return Inset ? Math.Max(0,(W-(H*16/9))/2) : 0; } }
    string settings { get { return Path.Combine(Path.GetDirectoryName(typeof(Hud).Assembly.Location),
        "Layouts",W+"x"+H+".txt"); } }

    public Hud(Process game) {
        Game=game;
        var module=game.MainModule;
        using(var file=File.OpenRead(module.FileName))
        using(var sha=SHA256.Create())
            if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=Build)
                throw new InvalidOperationException("Unsupported Ravenswatch build. No changes made. This version requires 1.06.02.03 (Steam, November 23).");
        image=module.BaseAddress.ToInt64();
        handle=GetCurrentProcess();
    }
    byte[] Read(long ptr,int n) {
        var b=new byte[n]; IntPtr got;
        if(ptr<65536 || !ReadProcessMemory(handle,ptr,b,n,out got) || (long)got!=n) throw new IOException();
        return b;
    }
    long Ptr(long p) { return BitConverter.ToInt64(Read(p,8),0); }
    sealed class Node {
        public long Address,Type,Next,Parent,First,NamePtr;
        public int Count,Width,Height;
        public string Name;
        public Point Pos,Current;
        public Node(Hud hud,long a) {
            Address=a;
            var b=hud.Read(a,0x2d8);
            Func<int,long> q=o=>BitConverter.ToInt64(b,o);
            Func<int,int> i=o=>BitConverter.ToInt32(b,o);
            Type=q(0)-hud.image;
            Next=q(8); Parent=q(0x298); First=q(0x2a8); Count=i(0x2a0);
            NamePtr=q(0x280);
            int len=i(0x288)&0x7fffffff;
            Name=len>0 && len<=96 ? Encoding.UTF8.GetString(hud.Read(NamePtr,len)).TrimEnd('\0') : "";
            Pos=new Point(i(0x2b8),i(0x2bc)); Current=new Point(i(0x2c8),i(0x2cc));
            Width=i(0x2d0); Height=i(0x2d4);
        }
        public IEnumerable<Node> Children(Hud hud) {
            long c=First;
            for(int n=0;n<Count && n<128 && c>0;n++) {
                var child=new Node(hud,c);
                if(child.Parent!=Address) throw new IOException();
                yield return child;
                c=child.Next;
            }
        }
        public Node Child(Hud hud,string name) {
            var item=Children(hud).FirstOrDefault(x=>x.Name==name);
            if(item==null) throw new IOException();
            return item;
        }
    }
    public sealed class Panel {
        public string Name;
        public int Side;
        public bool Party, Preview;
        public Rectangle Home;
        public Point Offset;
        public Rectangle Box { get { var r=Home;r.Offset(Offset);return r; } }
    }
    sealed class State {
        public Point Original, Last;
        public long Address,Parent,NamePtr;
        public int W,H;
    }
    readonly Dictionary<string,State> records=new Dictionary<string,State>();
    State Track(Node node,string key=null) {
        key=key??node.Name;
        State state;
        if(!records.TryGetValue(key,out state) || state.Address!=node.Address ||
            state.Parent!=node.Parent || state.NamePtr!=node.NamePtr || state.W!=node.Width || state.H!=node.Height) {
            state=new State { Original=node.Pos,Last=node.Pos,Address=node.Address,Parent=node.Parent,
                NamePtr=node.NamePtr,W=node.Width,H=node.Height };
            records[key]=state;
        }
        return state;
    }
    void Position(Node n, State s, Point delta, long onlyChild=0) {
        var dest=new Point(s.Original.X+delta.X,s.Original.Y+delta.Y);
        if(n.Pos==dest && n.Current==dest) { s.Last=dest; return; }
        // Leave animations or another editor alone. Recheck identity immediately
        // before changing the two local XY pairs used by UiWindow_SetPosition.
        if((n.Pos!=s.Last && n.Pos!=s.Original) || n.Current!=n.Pos) return;
        var now=new Node(this,n.Address);
        if(now.Type!=n.Type || now.Name!=n.Name || now.NamePtr!=n.NamePtr || now.Parent!=n.Parent ||
            (onlyChild!=0 && (now.Count!=1 || now.First!=onlyChild)) ||
            now.Pos!=n.Pos || now.Current!=n.Current || now.Width!=n.Width || now.Height!=n.Height)
            throw new IOException();
        var xy=BitConverter.GetBytes(dest.X).Concat(BitConverter.GetBytes(dest.Y)).ToArray();
        IntPtr wrote;
        foreach(int field in new[]{0x2b8,0x2c8})
            if(!WriteProcessMemory(handle,n.Address+field,xy,8,out wrote) || wrote.ToInt64()!=8) throw new IOException();
        s.Last=dest;
    }
    static readonly Dictionary<string,string> labels=new Dictionary<string,string>{
        {"Minimap_Frame","Minimap"},{"Time_Elements","Clock"},{"Consumables_Frame","Resources"},
        {"Melodies","Melodies"},{"Status_Elements","Health + XP"},{"Bonus_Frame","Stats"},
        {"Skill & MO NavZone","Talents + items"},{"Ability_Frame","Action bar"}};
    const string PartyRow="Party";
    const string Subtitles="Subtitles";
    const int Slots=4;
    static string SlotLabel(int slot) { return "Party "+(slot+1); }
    Point Change(string label) {
        Point result;
        Changes.TryGetValue(label,out result);
        return result;
    }
    public Point PartyOffset { get {return Change(PartyRow);} }
    public void MoveParty(Point change) { Changes[PartyRow]=change; }

    // The game lays out unnamed wrappers from the right. Move Main_Frame inside
    // each wrapper so the game still controls its list, order and size template.
    // Never use a player name, player ID or the shared "Main_Frame" as a key.
    sealed class Card {
        public Node Main;
        public Rectangle Bounds;
    }
    Card[] PartyCards(Node row) {
        if(row.Count<1 || row.Count>Slots+1)return null;
        var children=row.Children(this).ToList();
        if(children.Count!=row.Count)return null;
        var template=children.FirstOrDefault(n=>n.Name=="Hero_Miniature_Size_Ref" && n.Type==0xf54958);
        if(template==null || template.Width<=0 || Math.Abs(template.Width*Slots-row.Width)>Slots ||
           template.Height!=row.Height)return null;
        var cards=new Card[Slots];
        for(int i=0;i<Slots;i++){
            // Round from the same edge for every slot so fractional scaling
            // (e.g. 447 px split across four cards) doesn't accumulate.
            int x=(row.Width*(Slots-1-i)+Slots/2)/Slots;
            cards[i]=new Card{Bounds=new Rectangle(x,0,template.Width,template.Height)};
        }
        foreach(var wrapper in children){
            if(wrapper==template)continue;
            if(wrapper.Type!=0xf54958 || wrapper.Name!="" || wrapper.Count!=1 ||
               wrapper.Width<=0 || Math.Abs(wrapper.Width-template.Width)>1 || wrapper.Height!=row.Height)return null;
            int i=(int)Math.Round((double)(row.Width-wrapper.Current.X-wrapper.Width)*Slots/row.Width);
            if(i<0 || i>=Slots || cards[i].Main!=null)return null;
            var main=wrapper.Children(this).FirstOrDefault();
            if(main==null || main.Name!="Main_Frame" || main.Type!=0xf54958 ||
               main.Width!=wrapper.Width || main.Height!=wrapper.Height)return null;
            cards[i].Main=main;
            cards[i].Bounds=new Rectangle(wrapper.Current,new Size(main.Width,main.Height));
        }
        return cards;
    }
    void AddParty(Node row,Point outer,int shift,bool restore,List<Panel> panels,List<Action> moves) {
        if(row.Width<=0 || row.Height<=0 || row.Width>W || row.Height>H)return;
        var origin=Track(row);
        var home=new Point(outer.X+origin.Original.X,outer.Y+origin.Original.Y);
        var group=restore?Point.Empty:PartyOffset;
        var offset=new Point(shift+group.X,group.Y);
        moves.Add(()=>Position(row,origin,group));
        Card[] cards;
        try { cards=PartyCards(row); }
        catch(IOException){cards=null;} // changing roster, only move the container
        if(cards==null) {
            panels.Add(new Panel{Name=PartyRow,Side=-1,Party=true,Home=new Rectangle(home,new Size(row.Width,row.Height)),Offset=offset});
            return;
        }
        int populated=cards.Count(c=>c.Main!=null);
        for(int i=0;i<Slots;i++){
            var label=SlotLabel(i);
            var change=restore?Point.Empty:Change(label);
            var box=cards[i].Bounds;
            box.Offset(home);
            var main=cards[i].Main;
            if(main!=null){
                var state=Track(main,"card:"+main.Address);
                box.Offset(state.Original);
                moves.Add(()=>Position(main,state,change));
            }
            panels.Add(new Panel{Name=label,Side=-1,Party=true,Preview=main==null || populated==1,
                Home=box,Offset=new Point(offset.X+change.X,offset.Y+change.Y)});
        }
    }
    // Bark_Subtitle_UI animates Subtitle Frame itself. Move its dedicated
    // full-screen parent instead, keeping the speaker and both backdrops together.
    Node SubtitleFrame(Node slot) {
        if(slot.Name!="" || slot.Type!=0xf54958 || slot.Count!=1 ||
           slot.Width!=W || slot.Height!=H)return null;
        var frame=slot.Children(this).FirstOrDefault();
        if(frame==null || frame.Name!="Subtitle Frame" || frame.Type!=0xf54958 ||
           frame.Width<=0 || frame.Height<=0 || frame.Width>W || frame.Height>H ||
           frame.Count!=5)return null;
        var parts=frame.Children(this).ToList();
        if(!parts.Any(p=>p.Name=="Bark Label" && p.Type==0xf546e0) ||
           !parts.Any(p=>p.Name=="Bark Speaker Label" && p.Type==0xf546e0))return null;
        return frame;
    }
    void AddSubtitles(List<Node> children,bool restore,List<Panel> panels) {
        var change=restore?Point.Empty:Change(Subtitles);
        // The game anchors this 33% x 7% frame by its bottom center at 85%.
        int w=(int)Math.Round(W*.33), h=(int)Math.Round(H*.07);
        var box=new Rectangle((W-w)/2,(int)Math.Round(H*.85)-h,w,h);
        bool preview=true;
        foreach(var slot in children) {
            try {
                var frame=SubtitleFrame(slot);
                if(frame==null)continue;
                var origin=Track(slot,Subtitles);
                origin.Original=Point.Empty;
                box=new Rectangle(frame.Pos,new Size(frame.Width,frame.Height));
                preview=false;
                Position(slot,origin,change,frame.Address);
                break;
            } catch(IOException) {
                // A dialogue line can disappear without invalidating the HUD.
                continue;
            }
        }
        panels.Add(new Panel{Name=Subtitles,Home=box,Offset=change,Preview=preview});
    }
    public void Refresh(bool restore=false) {
        try {
            long system=Ptr(image+0x1476c58);
            var root=new Node(this,Ptr(Ptr(system+0x90)));
            if(root.Type!=0xf52ca8 || root.Width<640 || root.Width>16384 || root.Height<360 || root.Height>8640) throw new IOException();
            var desktop=root.Child(this,"Main scene desktop");
            if(desktop.Type!=0xf44938) throw new IOException();
            var layer=new Node(this,desktop.First);
            if(layer.Parent!=desktop.Address || layer.Type!=0xf54958) throw new IOException();
            var hud=layer.Child(this,"HUD");
            if(hud.Type!=0xf53720) throw new IOException();
            var children=hud.Children(this).ToList();
            var top=children.FirstOrDefault(x=>x.Name=="HUD Top Deffered Frame" && x.Type==0xf54958);
            if(top==null || top.Width!=root.Width || top.Height!=root.Height) throw new IOException();
            if(W!=root.Width || H!=root.Height) {
                W=root.Width; H=root.Height; records.Clear(); Load();
            }
            var panels=new List<Panel>();
            var moves=new List<Action>();
            // The objective strip lives outside the three hero HUD frames.
            foreach(var slot in children.Where(x=>x.Type==0xf54958 && x.Name=="" && x.Count==1)){
                var quest=slot.Children(this).FirstOrDefault();
                if(quest==null || quest.Type!=0xf54958 || quest.Name!="Quest Frame")continue;
                var origin=Track(quest);
                moves.Add(()=>Position(quest,origin,new Point(restore?0:-Margin,0)));
                break;
            }
            foreach(int side in new[]{1,-1,0}) {
                var outer=top.Child(this,side==1?"LEFT_FRAME":side==-1?"RIGHT FRAME":"CENTER FRAME");
                var frame=outer.Child(this,side==1?"HUD_Frame_Left":side==-1?"HUD_Frame_Right":"HUD_Frame_Center");
                if(outer.Type!=0xf54958 || frame.Type!=0xf54958 || frame.Width!=outer.Width || frame.Height!=outer.Height)
                    throw new IOException();
                int shift=restore?0:side*Margin;
                var parent=Track(frame);
                // Frame origins are zero in the stock layout, including after a reload.
                parent.Original=Point.Empty;
                moves.Add(()=>Position(frame,parent,new Point(shift,0)));
                foreach(var n in frame.Children(this)) {
                    if(side==-1 && n.Name=="Peers_Hero_Miniatures_Frame" && n.Type==0xf705f0){
                        AddParty(n,outer.Current,shift,restore,panels,moves);
                        continue;
                    }
                    string label;
                    if(!labels.TryGetValue(n.Name,out label) || (n.Type!=0xf54958 && n.Type!=0xf705f0)) continue;
                    var s=Track(n);
                    var box=new Rectangle(outer.Current.X+s.Original.X,outer.Current.Y+s.Original.Y,n.Width,n.Height);
                    if(label=="Clock"){box.X+=box.Width-box.Height;box.Width=box.Height;}
                    if(label=="Talents + items"){box.X+=box.Width*2/7;box.Width=box.Width*5/7;}
                    if(label=="Action bar"){box.Y-=box.Height/4;box.Height+=box.Height/4;}
                    if(label=="Minimap") box.Height=box.Height*4/5;
                    var change=Change(label);
                    var offset=new Point(shift+change.X,change.Y);
                    var panel=new Panel{Name=label,Side=side,Home=box,Offset=offset};
                    panels.Add(panel);
                    moves.Add(()=>Position(n,s,restore?Point.Empty:change));
                }
            }
            if(panels.Count(p=>!p.Party)!=labels.Count || panels.Select(p=>p.Name).Distinct().Count()!=panels.Count) throw new IOException();
            foreach(var move in moves) move();
            AddSubtitles(children,restore,panels);
            Panels=panels;
            Ready=true;
        } catch(IOException) {Ready=false;}
    }
    public void Move(Panel panel,Point offset) {
        var group=panel.Party && panel.Name!=PartyRow ? PartyOffset : Point.Empty;
        Changes[panel.Name]=new Point(offset.X-panel.Side*Margin-group.X,offset.Y-group.Y);
    }
    public void Preset(bool inset,bool stack) {
        Inset=inset;Changes.Clear();
        if(stack) {
            var bar=Panels.First(p=>p.Name=="Action bar").Home;
            var hp=Panels.First(p=>p.Name=="Health + XP");
            var stats=Panels.First(p=>p.Name=="Stats");
            int x=W/2-(hp.Home.Width+stats.Home.Width)/2;
            int y=bar.Top-hp.Home.Height-H/50;
            Move(hp,new Point(x-hp.Home.X,y-hp.Home.Y));
            Move(stats,new Point(x+hp.Home.Width-stats.Home.X,y+hp.Home.Height-stats.Home.Height-stats.Home.Y));
            var subtitles=Panels.First(p=>p.Name==Subtitles);
            int top=Math.Max(0,Math.Min(y,y+hp.Home.Height-stats.Home.Height)-H/50-subtitles.Home.Height);
            if(subtitles.Home.Top>top)Move(subtitles,new Point(0,top-subtitles.Home.Top));
        }
        Refresh();
    }
    public void Save() {
        Directory.CreateDirectory(Path.GetDirectoryName(settings));
        var lines=new List<string>{Inset?"Inset":"Original"};
        foreach(var e in Changes) lines.Add(e.Key+"|"+e.Value.X+"|"+e.Value.Y);
        File.WriteAllLines(settings+".new",lines);
        if(File.Exists(settings))File.Replace(settings+".new",settings,null);
        else File.Move(settings+".new",settings);
    }
    void Load() {
        Changes.Clear(); Inset=true;
        if(!File.Exists(settings))return;
        var lines=File.ReadAllLines(settings);
        if(lines.Length==0)return;
        Inset=lines[0]!="Original";
        foreach(var line in lines.Skip(1)){
            var row=line.Split('|'); int x,y;
            if(row.Length!=3 || !int.TryParse(row[1],out x) || !int.TryParse(row[2],out y)) continue;
            bool card=Enumerable.Range(0,Slots).Any(i=>row[0]==SlotLabel(i));
            if(!card && row[0]!=PartyRow && row[0]!=Subtitles && !labels.ContainsValue(row[0]))continue;
            // Individual slots can move back across the screen after a group move.
            int limit=card?2:1;
            if(x>=-W*limit && x<=W*limit && y>=-H*limit && y<=H*limit)Changes[row[0]]=new Point(x,y);
        }
    }
    public void Dispose() {
        if(!Game.HasExited) Refresh(true);
    }
}
