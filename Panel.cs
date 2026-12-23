using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;

namespace AC8MouseFlight {
    public class Panel : Form {
        const int W=640,H=534;
        readonly float scale;
        readonly System.Windows.Forms.Timer idle=new System.Windows.Forms.Timer();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Mixer demo=new Mixer();
        readonly string pref=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"偏好.ini");
        readonly bool renderOnly;
        Profile map;
        Bridge bridge;
        double last,readTime;
        bool slide,over,look;
        Point prev;
        string message="";
        static readonly Color Ink=Hex("101820"),Card=Hex("18242E"),Line=Hex("31424F"),White=Hex("EAF0F3"),Dim=Hex("A4B7C1"),Accent=Hex("FF914E"),Teal=Hex("74E1C3");
        static Color Hex(string rgb){return ColorTranslator.FromHtml("#"+rgb);}
        static readonly Rectangle pad=new Rectangle(24,156,246,215);
        static readonly Rectangle rail=new Rectangle(303,203,295,31);
        static readonly Rectangle inv=new Rectangle(306,244,287,37),layout=new Rectangle(306,289,287,38);
        [DllImport("user32")] static extern bool SetProcessDPIAware();
        public Panel(bool offline) {
            renderOnly=offline;
            using(var g=CreateGraphics())scale=offline?1f:g.DpiX/96f;
            scale=Math.Min(scale,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-54f)/H,(Screen.PrimaryScreen.WorkingArea.Width-16f)/W));
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size((int)(W*scale),(int)(H*scale));FormBorderStyle=FormBorderStyle.FixedSingle;
            BackColor=Ink;DoubleBuffered=true;MaximizeBox=false;KeyPreview=true;
            Text="AC8 鼠标飞控   /   AC8 Mouse Flight";
            var iconPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AC8MouseFlight.ico");
            if(File.Exists(iconPath))Icon=new Icon(iconPath);
            map=Profile.Load();
            LoadPrefs(); last=clock.Elapsed.TotalSeconds;
            if(offline)return;
            idle.Interval=16; idle.Tick+=RefreshState;
        }
        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            if(!renderOnly){bridge=new Bridge(Handle);Sync();idle.Start();}
        }
        void LoadPrefs() {
            try{
                if(File.Exists(pref)){
                    foreach(string line in File.ReadAllLines(pref)){
                        var kv=line.Split('=');int v;
                        if(kv.Length!=2||!int.TryParse(kv[1],out v))continue;
                        if(kv[0]=="sensitivity")demo.Jet.Sensitivity=Math.Max(30,Math.Min(220,v));
                        if(kv[0]=="invert")demo.Jet.Invert=v==1;
                        if(kv[0]=="layout")demo.Layout=v==1;
                    }
                }
            }catch(Exception){message="无法读取偏好，使用默认值";}
        }
        void Sync() {
            if(bridge==null)return;
            bridge.Control.Layout=demo.Layout;
            bridge.Control.Jet.Invert=demo.Jet.Invert;
            bridge.Control.Jet.Sensitivity=demo.Jet.Sensitivity;
        }
        void Save() {
            Sync();
            try{File.WriteAllLines(pref,new string[]{"sensitivity="+demo.Jet.Sensitivity,"invert="+(demo.Jet.Invert?1:0),"layout="+(demo.Layout?1:0)});}
            catch(IOException){message="偏好本次生效，文件无法保存";}
            catch(UnauthorizedAccessException){message="偏好本次生效，目录只读";}
        }
        protected override void OnFormClosing(FormClosingEventArgs e) {
            idle.Stop();if(bridge!=null)bridge.Dispose();bridge=null;
            base.OnFormClosing(e);
        }
        protected override void OnDeactivate(EventArgs e) {
            base.OnDeactivate(e);demo.Reset();look=over=slide=false;
        }
        protected override void WndProc(ref Message m) {
            if(bridge!=null){
                if(m.Msg==0xFF)bridge.OnInput(m.LParam);
                if(m.Msg==Bridge.Wake)bridge.Tick();
            }
            base.WndProc(ref m);
        }
        void RefreshState(object sender,EventArgs ev) {
            if(bridge==null)return;
            bridge.Poll();
            double t=clock.Elapsed.TotalSeconds;
            if(!bridge.Armed&&t-readTime>1.2) {
                map=Profile.Load();readTime=t;
                if(bridge.Notice.StartsWith("请")&&map.Check(demo.Layout)=="")bridge.Notice="";
                if(WindowState!=FormWindowState.Minimized)Invalidate();
            }
            if(ActiveForm!=this||bridge.Armed){last=t;return;}
            if(t-last>.18){last=t;demo.Reset();}
            while(t-last>=1.0/120){demo.Tick(map,look);last+=1.0/120;}
            if(over||Math.Abs(demo.Jet.X)+Math.Abs(demo.Jet.Y)>.0001||demo.Mask()!=0)Invalidate(new Rectangle(0,0,(int)(280*scale),(int)(380*scale)));
        }
        Point FromScreenUnit(Point p){return new Point((int)(p.X/scale),(int)(p.Y/scale));}
        void Adjust(Point p){
            demo.Jet.Sensitivity=(int)Math.Round(Math.Max(0,Math.Min(1,(p.X-310)/280.0))*38)*5+30;
            Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            var p=FromScreenUnit(e.Location);
            if(e.Button!=MouseButtons.Left)return;
            if(rail.Contains(p)){slide=true;Capture=true;Adjust(p);return;}
            if(inv.Contains(p))demo.Jet.Invert=!demo.Jet.Invert;
            else if(layout.Contains(p))demo.Layout=!demo.Layout;
            else return;
            demo.Reset();Save();Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            if(slide){slide=false;Capture=false;Save();}
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            var p=FromScreenUnit(e.Location);
            if(slide){Adjust(p);return;}
            bool inside=pad.Contains(p);
            Cursor=inside?Cursors.Cross:(inv.Contains(p)||layout.Contains(p)||rail.Contains(p)?Cursors.Hand:Cursors.Default);
            if(inside&&over&&ActiveForm==this&&!look)demo.Jet.Feed(p.X-prev.X,p.Y-prev.Y);
            prev=p;over=inside;
        }
        protected override void OnMouseLeave(EventArgs e){over=false;base.OnMouseLeave(e);}
        protected override bool IsInputKey(Keys key){return true;}
        void Key(int key,bool down) {
            if(key==16)key=160; if(key==17)key=162;
            if(key==map.Look||key==map.Look2)look=down;
            if(key==27)demo.Reset();else demo.Set(key,down);
            demo.Tick(map,look);Invalidate();
        }
        protected override void OnKeyDown(KeyEventArgs e){ Key(e.KeyValue,true);base.OnKeyDown(e); }
        protected override void OnKeyUp(KeyEventArgs e){Key(e.KeyValue,false);base.OnKeyUp(e);}
        static void Block(Graphics g,Color c,float x,float y,float w,float h){
            using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);
        }
        static void Dot(Graphics g,Color c,float x,float y,float r){
            using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,r*2,r*2);
        }
        static void Say(Graphics g,string text,float x,float y,float sz,Color color,bool bold=false,bool mono=false){
            using(var f=new Font(mono?"Consolas":"Microsoft YaHei UI",sz,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(color))g.DrawString(text,f,b,x,y,StringFormat.GenericTypographic);
        }
        static void Toggle(Graphics g,Rectangle box,string label,bool on){
            Say(g,label,box.X+3,box.Y+8,14,White);
            int x=box.Right-39,y=box.Y+18;
            using(var p=new Pen(on?Teal:Line,19)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x+9,y,x+28,y);}
            Dot(g,on?Ink:Dim,x+(on?28:9),y,6.3f);
        }
        void Pad(Graphics g) {
            Block(g,Card,24,156,246,215);
            Say(g,"输入预览",40,168,13,White,true);
            Say(g,"仅在本窗试手",170,169,11,Dim);
            float x=147,y=265;
            using(var p=new Pen(Line,1)){
                g.DrawLine(p,x-95,y,x+95,y);g.DrawLine(p,x,y-66,x,y+66);
                for(int j=26;j<69;j+=33)g.DrawEllipse(p,x-j,y-j,j*2,j*2);
            }
            double rx=demo.Jet.X,ry=demo.Jet.Y;
            if(demo.X!=0&&Math.Abs(rx)<.001)rx=demo.X;
            if(demo.Y!=0&&Math.Abs(ry)<.001)ry=demo.Y;
            float px=x+(float)rx*80,py=y+(float)ry*59;
            using(var p=new Pen(Accent,1.7f)){g.DrawLine(p,x,y,px,py);}
            Dot(g,Color.FromArgb(46,Accent),px,py,11);Dot(g,Accent,px,py,5);
            Say(g,"拉",138,183,12,Dim);Say(g,"压",138,328,12,Dim);
            string status=look?"自由观察":demo.Gas&&demo.Slow?"双油门输入":demo.Gas?"加速":demo.Slow?"减速":demo.Turn<0?"左偏航":demo.Turn>0?"右偏航":"在此移动鼠标或按飞行键";
            Say(g,status,40,347,12,Teal);
        }
        void Render(Graphics g) {
            g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;g.Clear(Ink);
            bool live=bridge!=null&&bridge.Armed;
            string issue=map.Check(demo.Layout);
            Color state=live?Teal:issue==""?Teal:Accent;
            Block(g,Accent,24,25,4,35);
            Say(g,"AC8 鼠标飞控",40,21,25,White,true);
            Say(g,"MOUSE FLIGHT",230,31,15,Dim,true,true);
            Dot(g,state,521,42,4.5f);
            Say(g,live?"接入中":issue==""?"准备就绪":"待设置",536,31,15,state,true);
            Block(g,Card,24,78,592,66);
            Say(g,live?"飞行控制已启用":issue==""?"进入单人飞行后按 F8 接入":issue,39,87,15,state,true);
            string note="Esc 或切出游戏会自动断开。回到飞行后按 F8 重新接入。";
            if(issue!="")note="系统设置 → 鼠标设置。应用后返回游戏，工具会重新读取。";
            if(!map.Camera&&issue=="")note="游戏的鼠标视角已关闭，如需用鼠标转头请单独开启。";
            if(bridge!=null&&bridge.Notice!=""&&issue==""&&!live)note=bridge.Notice;
            if(message!="")note=message;
            Say(g,note,39,114,12,Dim);
            Pad(g);
            Block(g,Card,282,156,334,215);
            Say(g,"鼠标灵敏度",307,174,14,White,true);Say(g,demo.Jet.Sensitivity+"%",548,175,16,Accent,true,true);
            float pos=(demo.Jet.Sensitivity-30)/190f*280;
            Block(g,Line,310,216,280,4);Block(g,Accent,310,216,pos,4);Dot(g,Accent,310+pos,218,7);
            Toggle(g,inv,"上下反转",demo.Jet.Invert);
            Toggle(g,layout,"飞行键盘布局",demo.Layout);
            Say(g,demo.Layout?"仅接入时临时换键，关闭后恢复原键位。":"使用 AC8 自己的键位，仅转换鼠标飞行。",308,334,12,Dim);
            Say(g,"飞行操作",24,387,14,White,true);
            Say(g,"F8  接入 / 断开",484,388,13,Teal,true);
            string[,] help=demo.Layout?
              new string[,]{{"W / S","加减速"},{"A / D","左右偏航"},{"空格","持续拉起"},{"左 Shift","加速"},{"方向键","俯仰 / 滚转"},{"左 Ctrl","持续压头"}}:
              new string[,]{{Pair(6,7),"加减速"},{Pair(4,5),"左右偏航"},{Profile.Label(map.Action[3]),"持续拉起"},{Profile.Label(map.Action[6]),"加速"},{Pair(2,3),"压头 / 拉起"},{Pair(0,1),"左右滚转"}};
            for(int n=0;n<6;n++){
                int x=25+n%3*202,y=419+n/3*33;
                Say(g,help[n,0],x,y,14,Accent,true);Say(g,help[n,1],x+81,y,13,White);
            }
            Block(g,Line,24,486,592,1);
            Say(g,"鼠标横移滚转，"+(demo.Jet.Invert?"上推":"下拉")+"抬头。"+Profile.Label(map.Look!=0?map.Look:map.Look2)+" 自由观察。鼠标按键、武器和目标选择沿用游戏设置。",24,500,12,Dim);
        }
        string Pair(int a,int b){return Profile.Label(map.Action[a])+" / "+Profile.Label(map.Action[b]);}
        protected override void OnPaint(PaintEventArgs e){ Render(e.Graphics); }
        [STAThread]
        static void Main(string[] args){
            SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length==1&&args[0]=="--preview"){
                using(Panel f=new Panel(true))
                using(var pic=new Bitmap(W,H))
                using(var g=Graphics.FromImage(pic)){
                    f.Render(g);pic.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview.png"),System.Drawing.Imaging.ImageFormat.Png);
                }return;
            }
            bool first;
            // Keep the local prototype mutex to prevent two remappers running at once.
            using(Mutex m=new Mutex(true,@"Local\CapeFlightAC8",out first)){
                if(!first){MessageBox.Show("AC8 鼠标飞控已经打开，请从任务栏切回。","AC8 鼠标飞控");return;}
                using(Panel f=new Panel(false)){
                    Application.ThreadException+=delegate(object sender,ThreadExceptionEventArgs e){
                        if(f.bridge!=null)f.bridge.Stop("运行异常，已断开");
                        f.Close();
                    };
                    try{Application.Run(f);}finally{ if(f.bridge!=null)f.bridge.Dispose(); }
                }
            }
        }
    }
}
