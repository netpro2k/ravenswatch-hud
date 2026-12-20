// Compile with Hud.cs only, into an empty temporary directory. The test
// constructs HUD windows in this test process and never opens the game.
using System;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

sealed partial class Hud {
    Hud(long testImage) {
        Game=Process.GetCurrentProcess();
        handle=GetCurrentProcess();
        image=testImage;
    }
    sealed class Fixture : IDisposable {
        readonly List<IntPtr> memory=new List<IntPtr>();
        readonly Dictionary<long,long> tail=new Dictionary<long,long>();
        public readonly long Image,Right,Row,Template,HudRoot;
        public long Dialog,Frame;
        public readonly long[] Slots=new long[4],Cards=new long[4];
        long Allocate(int bytes) {
            var p=Marshal.AllocHGlobal(bytes);
            memory.Add(p);
            Marshal.Copy(new byte[bytes],0,p,bytes);
            return p.ToInt64();
        }
        public void Dispose(){foreach(var p in memory)Marshal.FreeHGlobal(p);}
        static void Link(long p,long v){Marshal.WriteInt64(new IntPtr(p),v);}
        static void Int(long p,int v){Marshal.WriteInt32(new IntPtr(p),v);}
        public static Point XY(long p){
            return new Point(Marshal.ReadInt32(new IntPtr(p+0x2b8)),Marshal.ReadInt32(new IntPtr(p+0x2bc)));
        }
        long Window(long parent,string name,int width,int height,int x=0,int y=0,long type=0xf54958) {
            long p=Allocate(0x2d8);
            Link(p,Image+type);
            var bytes=Encoding.UTF8.GetBytes(name);
            if(bytes.Length>0){
                long text=Allocate(bytes.Length);
                Marshal.Copy(bytes,0,new IntPtr(text),bytes.Length);
                Link(p+0x280,text);Int(p+0x288,bytes.Length);
            }
            Int(p+0x2b8,x);Int(p+0x2bc,y);Int(p+0x2c8,x);Int(p+0x2cc,y);
            Int(p+0x2d0,width);Int(p+0x2d4,height);
            if(parent!=0){
                Link(p+0x298,parent);
                Int(parent+0x2a0,Marshal.ReadInt32(new IntPtr(parent+0x2a0))+1);
                if(tail.ContainsKey(parent))Link(tail[parent]+8,p);
                else Link(parent+0x2a8,p);
                tail[parent]=p;
            }
            return p;
        }
        public Fixture(){
            Image=Allocate(8)-0x1476c58;
            long system=Allocate(0x98),ptr=Allocate(8);
            Link(Image+0x1476c58,system); Link(system+0x90,ptr);
            long root=Window(0,"",3440,1440,type:0xf52ca8);
            Link(ptr,root);
            long desktop=Window(root,"Main scene desktop",3440,1440,type:0xf44938);
            long layer=Window(desktop,"",3440,1440);
            long hud=HudRoot=Window(layer,"HUD",3440,1440,type:0xf53720);
            long top=Window(hud,"HUD Top Deffered Frame",3440,1440);
            long left=Window(Window(top,"LEFT_FRAME",1397,1397,34,21),"HUD_Frame_Left",1397,1397);
            Right=Window(Window(top,"RIGHT FRAME",1397,1397,2009,21),"HUD_Frame_Right",1397,1397);
            long center=Window(Window(top,"CENTER FRAME",2452,1397,494,21),"HUD_Frame_Center",2452,1397);
            foreach(var name in labels.Keys)Window(name=="Ability_Frame"?center:name=="Status_Elements" || name=="Bonus_Frame" || name=="Skill & MO NavZone"?left:Right,name,200,100);
            Row=Window(Right,"Peers_Hero_Miniatures_Frame",447,251,883,545,0xf705f0);
            Template=Window(Row,"Hero_Miniature_Size_Ref",112,251,335);
            for(int i=0;i<4;i++){
                Slots[i]=Window(Row,"",112,251,new[]{335,223,112,0}[i]);
                Cards[i]=Window(Slots[i],"Main_Frame",112,251);
            }
        }
        public void AddDialog(bool valid=true) {
            Dialog=Window(HudRoot,"",3440,1440);
            Frame=Window(Dialog,"Subtitle Frame",1135,101,1152,1123);
            Window(Frame,"Back Picture",1135,101,type:0xf54030);
            Window(Frame,"Subtitle Back Picture",1135,101,type:0xf55ad8);
            Window(Frame,"BarkSetup Label",1135,40,0,-40,0xf546e0);
            Window(Frame,"Bark Speaker Label",1101,40,17,0,0xf546e0);
            Window(Frame,valid?"Bark Label":"Other",1101,61,17,35,0xf546e0);
        }
        public void Animate(){Int(Frame+0x2cc,1118);}
        public void Detach(){Int(Dialog+0x2a0,0);}
        public void PartySize(int size) { Int(Row+0x2a0,size+1); }
        public void HideParty(){Int(Right+0x2a0,Marshal.ReadInt32(new IntPtr(Right+0x2a0))-1);}
    }
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static void Main(){
        using(var f=new Fixture()){
            var hud=new Hud(f.Image);
            f.PartySize(1); hud.Refresh();
            Check(hud.Ready && hud.Panels.Count==13 && hud.Panels.Count(p=>p.Party && p.Preview)==4,"Solo previews");
            Check(!File.Exists(hud.settings),"Run in a fresh test directory");
            var slot=hud.Panels.Single(p=>p.Name=="Party 2");
            hud.Move(slot,new Point(-390,-80));
            hud.MoveParty(new Point(-100,25));
            hud.Refresh(); hud.Save();
            Check(Fixture.XY(f.Row)==new Point(783,570),"Row translation");
            Check(Fixture.XY(f.Cards[1])==Point.Empty,"Preview only changes settings");
            hud.Dispose();
            Check(Fixture.XY(f.Row)==new Point(883,545),"Restore row");
            hud=new Hud(f.Image);
            foreach(int size in new[]{2,3,4,2,1,4}){
                f.PartySize(size);
                hud.Refresh();hud.Refresh();
                Check(hud.Ready && hud.Panels.Count==13,"Enabled for party size "+size);
                Check(hud.Panels.Count(p=>p.Party && p.Preview)==(size==1?4:4-size),"Preview count");
                Check(Fixture.XY(f.Right)==new Point(-440,0),"Right inset once");
                Check(Fixture.XY(f.Template)==new Point(335,0),"Template intact");
                Check(Fixture.XY(f.Row)==new Point(783,570),"Group stays put");
                if(size>1){
                    Check(Fixture.XY(f.Cards[1])==new Point(50,-80),"Loaded card position");
                    Check(hud.Panels.Single(p=>p.Name=="Party 2").Box.Location==new Point(2625,511),"Screen coordinates");
                }
                Check(Fixture.XY(f.Cards[0])==Point.Empty,"Sibling unaffected");
            }
            foreach(var panel in hud.Panels.Where(p=>p.Party)){
                var i=int.Parse(panel.Name.Substring(6));
                hud.Move(panel,new Point(-540+i,25-i));
            }
            hud.Refresh();
            for(int i=0;i<4;i++) Check(Fixture.XY(f.Cards[i])==new Point(i+1,-i-1),"Independent slots");
            hud.Preset(false,false);
            Check(f.Cards.All(c=>Fixture.XY(c)==Point.Empty) && Fixture.XY(f.Row)==new Point(883,545),"Original preset");
            f.PartySize(0);hud.Refresh();
            Check(hud.Ready && hud.Panels.Count(p=>p.Party && p.Preview)==4,"Empty roster");
            f.PartySize(6);hud.Refresh();
            Check(hud.Ready && hud.Panels.Any(p=>p.Name=="Party"),"Fallback row");
            f.HideParty();hud.Refresh();
            Check(hud.Ready && hud.Panels.Count==9,"Missing optional party row");
            var preview=hud.Panels.Single(p=>p.Name==Subtitles);
            Check(preview.Preview && preview.Home==new Rectangle(1152,1123,1135,101),"Subtitle preview bounds");
            hud.Move(preview,new Point(20,-210));
            hud.Save();
            hud.Dispose();
            hud=new Hud(f.Image);
            f.AddDialog(false);
            long unrelated=f.Dialog;
            hud.Refresh();
            Check(hud.Ready && hud.Panels.Single(p=>p.Name==Subtitles).Preview && Fixture.XY(unrelated)==Point.Empty,
                  "Unknown subtitle hierarchy is untouched");
            f.AddDialog();
            f.Animate();
            hud.Refresh();hud.Refresh();
            var caption=hud.Panels.Single(p=>p.Name==Subtitles);
            Check(!caption.Preview && caption.Box.Location==new Point(1172,913),"Loaded subtitle placement");
            Check(Fixture.XY(f.Dialog)==new Point(20,-210) && Fixture.XY(unrelated)==Point.Empty,"Only subtitle parent moved");
            Check(Fixture.XY(f.Frame)==new Point(1152,1123) &&
                  Marshal.ReadInt32(new IntPtr(f.Frame+0x2cc))==1118,"Subtitle animation preserved");
            f.Detach();hud.Refresh();
            Check(hud.Ready && hud.Panels.Single(p=>p.Name==Subtitles).Preview,"Preview during dialogue rebuild");
            f.AddDialog();hud.Refresh();
            Check(Fixture.XY(f.Dialog)==new Point(20,-210),"Recreated subtitles positioned");
            hud.Preset(false,false);
            Check(Fixture.XY(f.Dialog)==Point.Empty,"Original subtitle position");
            hud.Panels.Single(p=>p.Name=="Action bar").Home=new Rectangle(1270,1200,900,200);
            hud.Preset(true,true);
            Check(hud.Panels.Single(p=>p.Name==Subtitles).Box.Bottom + hud.H/50 <=
                  hud.Panels.Single(p=>p.Name=="Health + XP").Box.Top,"Stack clears subtitles");
            hud.Dispose();
            Check(Fixture.XY(f.Dialog)==Point.Empty,"Restore subtitles");
            Console.WriteLine("Subtitle preview, animation, save, rebuild, stack and restore passed.");
            Console.WriteLine("Party sizes, roster changes, group and individual offsets, save, restore and fallback passed.");
        }
    }
}
