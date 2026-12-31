using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PureLayer {
    sealed class FluentButton : Control {
        public Palette Theme;
        public float Zoom;
        public Glyph Icon;
        public ButtonKind Kind;
        bool hover, down;

        public FluentButton() {
            Theme=Palette.LightTheme;
            Zoom=1f;
            Icon=Glyph.None;
            Kind=ButtonKind.Subtle;
            DoubleBuffered=true;
            TabStop=true;
            Cursor=Cursors.Hand;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);
        }

        public void PerformClick() {
            if(Enabled && Visible) OnClick(EventArgs.Empty);
        }

        protected override void OnEnabledChanged(EventArgs e) {
            base.OnEnabledChanged(e);
            Cursor=Enabled?Cursors.Hand:Cursors.Default;
            if(!Enabled) { hover=false; down=false; }
            Invalidate();
        }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover=true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover=false; down=false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left && Enabled) { down=true; Focus(); Invalidate(); }
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            if(down) { down=false; Invalidate(); }
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            if(Enabled && (e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter)) {
                e.Handled=true;
                PerformClick();
                return;
            }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            float s=Zoom>0f?Zoom:1f;
            g.Clear(Parent!=null?Parent.BackColor:p.ShellBg);

            var rf=new RectangleF(0.5f,0.5f,Width-1f,Height-1f);
            float radius=6f*s;
            Color fg;

            if(!Enabled) {
                if(Kind==ButtonKind.Toolbar) {
                    fg=p.DisabledText;
                } else {
                    Art.DrawElevatedCard(g,rf,radius,p.DisabledFill,p.Border,Color.Empty,p.Border);
                    fg=p.DisabledText;
                }
            } else if(Kind==ButtonKind.Primary) {
                Color fill=down?p.AccentFillPressed:(hover?p.AccentFillHover:p.AccentFill);
                Color topHi=Color.FromArgb(46,255,255,255);
                Color botHi=Color.FromArgb(65,0,0,0);
                Art.DrawElevatedCard(g,rf,radius,fill,fill,topHi,botHi);
                fg=p.OnAccent;
            } else if(Kind==ButtonKind.Danger) {
                Color fill=down?Color.FromArgb(Math.Max(0,p.DangerSoft.R-8),Math.Max(0,p.DangerSoft.G-8),Math.Max(0,p.DangerSoft.B-8)):p.DangerSoft;
                Color border=hover?p.Danger:Color.FromArgb(p.Dark?170:190,p.Danger);
                Art.DrawElevatedCard(g,rf,radius,fill,border,Color.Empty,border);
                fg=p.Danger;
            } else if(Kind==ButtonKind.Toolbar) {
                if(hover || down) {
                    Color fill=down?p.ControlPressed:p.ControlHover;
                    using(var b=new SolidBrush(fill)) Art.FillRound(g,b,rf,radius);
                    using(var pen=new Pen(p.Border,1f)) Art.DrawRound(g,pen,rf,radius);
                }
                fg=hover?p.TextPrimary:p.TextSecondary;
            } else {
                Color fill=down?p.ControlPressed:(hover?p.ControlHover:p.ControlBg);
                Art.DrawElevatedCard(g,rf,radius,fill,p.Border,p.BorderTopHighlight,p.BorderBottom);
                fg=p.TextPrimary;
            }

            if(Focused && Enabled) {
                var focusRect=new RectangleF(1.5f,1.5f,Width-3f,Height-3f);
                using(var pen=new Pen(Kind==ButtonKind.Primary?Color.FromArgb(200,Color.White):p.Accent,1.5f)) {
                    Art.DrawRound(g,pen,focusRect,Math.Max(2f,radius-1f));
                }
            }

            float pressY=(down && Enabled)?0.8f*s:0f;
            bool hasText=!string.IsNullOrEmpty(Text);
            float iconSize=(hasText?13.5f:16f)*s;
            float stroke=Math.Max(1.3f,1.45f*s);
            if(Icon!=Glyph.None && !hasText) {
                Art.DrawGlyph(g,Icon,new RectangleF((Width-iconSize)/2f,(Height-iconSize)/2f+pressY,iconSize,iconSize),fg,stroke);
            } else if(Icon!=Glyph.None && hasText) {
                float gap=6f*s;
                var flags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
                Size ts=TextRenderer.MeasureText(g,Text,Font,new Size(Width,Height),flags);
                float totalW=iconSize+gap+ts.Width;
                float startX=(Width-totalW)/2f;
                Art.DrawGlyph(g,Icon,new RectangleF(startX,(Height-iconSize)/2f+pressY,iconSize,iconSize),fg,stroke);
                var tr=new Rectangle((int)Math.Round(startX+iconSize+gap),(int)Math.Round(pressY),ts.Width+2,Height);
                TextRenderer.DrawText(g,Text,Font,tr,fg,flags|TextFormatFlags.VerticalCenter);
            } else if(hasText) {
                var tr=new Rectangle(0,(int)Math.Round(pressY),Width,Height);
                TextRenderer.DrawText(g,Text,Font,tr,fg,
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            }
        }
    }

    sealed class TelemetryCard : Control {
        public Palette Theme;
        public float Zoom;
        public string Headline;
        public string Caption;
        public int ProgressPercent;
        public double Ratio;
        public string BadgeText;
        public int BadgeKind;
        public Font ValueFont;
        public Font CaptionFont;
        public Font BadgeFont;

        public TelemetryCard() {
            Theme=Palette.LightTheme;
            Zoom=1f;
            Headline="0 B";
            Caption="拖入文件或按 Ctrl+O 导入";
            BadgeText="待导入";
            BadgeKind=0;
            ProgressPercent=-1;
            DoubleBuffered=true;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            float s=Zoom>0f?Zoom:1f;
            g.Clear(Parent!=null?Parent.BackColor:p.ShellBg);
            var card=new RectangleF(0.5f,0.5f,Width-1f,Height-1f);
            Art.DrawElevatedCard(g,card,8f*s,p.CardBg,p.Border,p.BorderTopHighlight,p.BorderBottom);

            bool running=ProgressPercent>=0;
            int padX=(int)Math.Round(14f*s);
            int heroX=padX-(int)Math.Round(1f*s);
            Font vf=ValueFont??Font;
            Font cf=CaptionFont??Font;
            Font bf=BadgeFont??cf;

            var flags=TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding;
            Color heroFg=(!running && Headline=="0 B")?p.TextTertiary:(running?p.Accent:p.TextPrimary);
            int rightReserve=string.IsNullOrEmpty(BadgeText)?0:(int)Math.Round(66f*s);
            TextRenderer.DrawText(g,Headline??"",vf,new Rectangle(heroX,(int)Math.Round(9f*s),Math.Max(20,Width-padX*2-rightReserve),U(30,s)),heroFg,flags);

            if(!string.IsNullOrEmpty(BadgeText)) {
                var bFlags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
                Size bs=TextRenderer.MeasureText(g,BadgeText,bf,new Size(120,30),bFlags);
                float bw=Math.Max(42f*s,bs.Width+14f*s), bh=19f*s;
                var br=new RectangleF(Width-padX-bw,14.5f*s,bw,bh);
                Color bBg=BadgeKind==2?p.SuccessSoft:(BadgeKind==1?p.AccentSoft:p.WellBg);
                Color bFg=BadgeKind==2?p.Success:(BadgeKind==1?p.Accent:p.TextTertiary);
                using(var bb=new SolidBrush(bBg)) Art.FillRound(g,bb,br,bh/2f);
                if(BadgeKind>0) using(var bp=new Pen(Color.FromArgb(p.Dark?60:75,bFg),1f)) Art.DrawRound(g,bp,br,bh/2f);
                else using(var bp=new Pen(p.Border,1f)) Art.DrawRound(g,bp,br,bh/2f);
                TextRenderer.DrawText(g,BadgeText,bf,Rectangle.Round(br),bFg,bFlags|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            }

            TextRenderer.DrawText(g,Caption??"",cf,new Rectangle(padX,(int)Math.Round(41f*s),Width-padX*2,U(16,s)),p.TextSecondary,flags);

            float barH=Math.Max(5f,5f*s);
            float barY=Height-barH-10f*s;
            float barW=Math.Max(1f,Width-padX*2f);
            var track=new RectangleF(padX,barY,barW,barH);
            Color groove=Color.FromArgb(p.Dark?24:223,p.Dark?27:229,p.Dark?34:239);
            using(var tb=new SolidBrush(groove)) Art.FillRound(g,tb,track,barH/2f);
            using(var tp=new Pen(Color.FromArgb(p.Dark?90:120,p.Border),1f)) Art.DrawRound(g,tp,track,barH/2f);
            double frac=running?(Math.Max(2,Math.Min(100,ProgressPercent))/100.0):Math.Max(0.0,Math.Min(1.0,Ratio));
            if(frac>0.0) {
                float fw=Math.Max(barH,(float)(barW*frac));
                using(var fb=new SolidBrush(running?p.Accent:p.AccentFill)) {
                    Art.FillRound(g,fb,new RectangleF(padX,barY,Math.Min(barW,fw),barH),barH/2f);
                }
            }
        }

        static int U(int n,float s) { return (int)Math.Round(n*s); }
    }

    sealed class SaveModeCard : Control {
        static readonly string[] Names={ "另存副本", "备份后替换", "直接替换" };
        static readonly string[] Tags={ "推荐", ".bak", "覆盖" };
        int selectedIndex;
        int hoverIndex=-1;
        public Palette Theme;
        public float Zoom;
        public Font TagFont;
        public event EventHandler SelectedIndexChanged;

        public SaveModeCard() {
            Theme=Palette.LightTheme;
            Zoom=1f;
            DoubleBuffered=true;
            TabStop=true;
            Cursor=Cursors.Hand;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);
        }

        public int SelectedIndex {
            get { return selectedIndex; }
            set {
                int clamped=Math.Max(0,Math.Min(2,value));
                if(selectedIndex==clamped) return;
                selectedIndex=clamped;
                Invalidate();
                EventHandler h=SelectedIndexChanged;
                if(h!=null) h(this,EventArgs.Empty);
            }
        }

        RectangleF RowRect(int i) {
            float s=Zoom>0f?Zoom:1f;
            float padX=6f*s;
            float top=6f*s;
            float rh=29f*s;
            float gap=3.5f*s;
            return new RectangleF(padX,top+i*(rh+gap),Width-padX*2f,rh);
        }

        int HitTest(int y) {
            for(int i=0;i<3;i++) {
                var r=RowRect(i);
                if(y>=r.Top && y<=r.Bottom) return i;
            }
            return -1;
        }

        protected override bool IsInputKey(Keys keyData) {
            if(keyData==Keys.Up || keyData==Keys.Down) return true;
            return base.IsInputKey(keyData);
        }
        protected override void OnEnabledChanged(EventArgs e) {
            base.OnEnabledChanged(e);
            Cursor=Enabled?Cursors.Hand:Cursors.Default;
            if(!Enabled) hoverIndex=-1;
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if(!Enabled) return;
            int hit=HitTest(e.Y);
            if(hit!=hoverIndex) { hoverIndex=hit; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            if(hoverIndex!=-1) { hoverIndex=-1; Invalidate(); }
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left && Enabled) {
                Focus();
                int hit=HitTest(e.Y);
                if(hit>=0) SelectedIndex=hit;
            }
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            if(Enabled) {
                if(e.KeyCode==Keys.Up) { SelectedIndex=selectedIndex-1; e.Handled=true; return; }
                if(e.KeyCode==Keys.Down) { SelectedIndex=selectedIndex+1; e.Handled=true; return; }
            }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            float s=Zoom>0f?Zoom:1f;
            g.Clear(Parent!=null?Parent.BackColor:p.ShellBg);

            var card=new RectangleF(0.5f,0.5f,Width-1f,Height-1f);
            Art.DrawElevatedCard(g,card,8f*s,p.CardBg,Focused && Enabled?p.Accent:p.Border,p.BorderTopHighlight,p.BorderBottom);

            Font gf=TagFont??Font;
            Color unselText=Color.FromArgb(p.Dark?218:42,p.Dark?224:49,p.Dark?234:60);

            for(int i=0;i<3;i++) {
                var r=RowRect(i);
                bool active=(i==selectedIndex);
                bool hot=(!active && i==hoverIndex && Enabled);
                bool caution=(i==2);
                if(active) {
                    using(var b=new SolidBrush(caution?p.WarningSoft:p.RowSelected)) Art.FillRound(g,b,r,6f*s);
                } else if(hot) {
                    using(var b=new SolidBrush(p.RowHover)) Art.FillRound(g,b,r,6f*s);
                }

                float radioSz=15f*s;
                var radioRect=new RectangleF(14f*s,r.Y+(r.Height-radioSz)/2f,radioSz,radioSz);
                Art.DrawFluentRadio(g,radioRect,active,caution,hot,Enabled,p,s);

                Color textColor=!Enabled?p.DisabledText:(active?(caution?p.Warning:p.TextPrimary):unselText);
                Font lf=active?new Font(Font,FontStyle.Bold):Font;
                try {
                    var tr=new Rectangle((int)Math.Round(37f*s),(int)Math.Round(r.Y),Math.Max(10,Width-(int)Math.Round(96f*s)),(int)Math.Round(r.Height));
                    TextRenderer.DrawText(g,Names[i],lf,tr,textColor,
                        TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
                } finally {
                    if(active && lf!=Font) lf.Dispose();
                }

                // Right subtle tag (uniform column width ending at Width - 14px)
                var tagFlags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
                Size ts=TextRenderer.MeasureText(g,Tags[i],gf,new Size(100,30),tagFlags);
                float tw=Math.Max(40f*s,ts.Width+12f*s), th=18f*s;
                var pill=new RectangleF(Width-14f*s-tw,r.Y+(r.Height-th)/2f,tw,th);
                Color pBg, pFg;
                if(!Enabled) { pBg=p.WellBg; pFg=p.DisabledText; }
                else if(i==0 && active) { pBg=p.AccentSoft; pFg=p.Accent; }
                else if(i==2 && active) { pBg=Color.FromArgb(p.Dark?90:150,p.WarningSoft); pFg=p.Warning; }
                else { pBg=p.WellBg; pFg=p.TextTertiary; }
                using(var pb=new SolidBrush(pBg)) Art.FillRound(g,pb,pill,4f*s);
                TextRenderer.DrawText(g,Tags[i],gf,Rectangle.Round(pill),pFg,
                    tagFlags|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            }
        }
    }

    sealed class ScopeCard : Control {
        static readonly string[] Levels={ "关闭", "基础", "完整" };
        static readonly string[] Hints={ "不复检 · 最快", "复扫文件结构", "逐字节完整比对" };
        bool historyChecked;
        int checkIndex;
        bool hoverToggle;
        int hoverSeg=-1;
        public Palette Theme;
        public float Zoom;
        public Font SubFont;
        public Font SegFont;
        public event EventHandler HistoryChanged;
        public event EventHandler CheckChanged;

        public ScopeCard() {
            Theme=Palette.LightTheme;
            Zoom=1f;
            DoubleBuffered=true;
            TabStop=true;
            Cursor=Cursors.Hand;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);
        }

        public bool HistoryChecked {
            get { return historyChecked; }
            set {
                if(historyChecked==value) return;
                historyChecked=value;
                Invalidate();
                EventHandler h=HistoryChanged;
                if(h!=null) h(this,EventArgs.Empty);
            }
        }

        public int CheckIndex {
            get { return checkIndex; }
            set {
                int clamped=Math.Max(0,Math.Min(2,value));
                if(checkIndex==clamped) return;
                checkIndex=clamped;
                Invalidate();
                EventHandler h=CheckChanged;
                if(h!=null) h(this,EventArgs.Empty);
            }
        }

        RectangleF TopArea() {
            float s=Zoom>0f?Zoom:1f;
            return new RectangleF(6f*s,6f*s,Width-12f*s,41f*s);
        }
        RectangleF SegOuter() {
            float s=Zoom>0f?Zoom:1f;
            return new RectangleF(14f*s,79f*s,Width-28f*s,28f*s);
        }
        int HitSeg(int x,int y) {
            var r=SegOuter();
            if(y<r.Top || y>r.Bottom || x<r.Left || x>r.Right) return -1;
            int idx=(int)((x-r.Left)*3f/r.Width);
            return Math.Max(0,Math.Min(2,idx));
        }

        protected override void OnEnabledChanged(EventArgs e) {
            base.OnEnabledChanged(e);
            Cursor=Enabled?Cursors.Hand:Cursors.Default;
            if(!Enabled) { hoverToggle=false; hoverSeg=-1; }
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if(!Enabled) return;
            bool ht=TopArea().Contains(e.X,e.Y);
            int hs=HitSeg(e.X,e.Y);
            if(ht!=hoverToggle || hs!=hoverSeg) {
                hoverToggle=ht;
                hoverSeg=hs;
                Invalidate();
            }
        }
        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            if(hoverToggle || hoverSeg!=-1) { hoverToggle=false; hoverSeg=-1; Invalidate(); }
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left || !Enabled) return;
            Focus();
            if(TopArea().Contains(e.X,e.Y)) {
                HistoryChecked=!historyChecked;
                return;
            }
            int hs=HitSeg(e.X,e.Y);
            if(hs>=0) CheckIndex=hs;
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            if(Enabled && e.KeyCode==Keys.Space) { e.Handled=true; HistoryChecked=!historyChecked; return; }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            float s=Zoom>0f?Zoom:1f;
            g.Clear(Parent!=null?Parent.BackColor:p.ShellBg);

            var card=new RectangleF(0.5f,0.5f,Width-1f,Height-1f);
            Art.DrawElevatedCard(g,card,8f*s,p.CardBg,Focused && Enabled?p.Accent:p.Border,p.BorderTopHighlight,p.BorderBottom);

            int padX=(int)Math.Round(14f*s);
            Font sf=SubFont??Font;
            Font segF=SegFont??sf;
            Color titleFg=!Enabled?p.DisabledText:p.TextPrimary;
            var tFlags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;

            // Row 1: History switch row (y=0..51)
            if(hoverToggle && Enabled) {
                using(var hb=new SolidBrush(p.RowHover)) Art.FillRound(g,hb,TopArea(),6f*s);
            }
            TextRenderer.DrawText(g,"清理操作摘要",Font,new Rectangle(padX,(int)Math.Round(8f*s),Width-padX*2-(int)Math.Round(48f*s),(int)Math.Round(18f*s)),titleFg,tFlags|TextFormatFlags.Left);
            TextRenderer.DrawText(g,"同时移除 xmpMM:History",sf,new Rectangle(padX,(int)Math.Round(27f*s),Width-padX*2-(int)Math.Round(48f*s),(int)Math.Round(16f*s)),p.TextTertiary,tFlags|TextFormatFlags.Left);
            var track=new RectangleF(Width-padX-40f*s,16.5f*s,40f*s,20f*s);
            Art.DrawFluentSwitch(g,track,historyChecked,hoverToggle,Enabled,p,s);

            // Inset divider between setting rows
            float divY=51f*s;
            using(var dp=new Pen(p.Divider,1f)) g.DrawLine(dp,14f*s,divY,Width-14f*s,divY);

            // Row 2: Verify header + live hint + full-width 3-segment control (y=52..118)
            TextRenderer.DrawText(g,"写入后校验",Font,new Rectangle(padX,(int)Math.Round(57f*s),(int)Math.Round(110f*s),(int)Math.Round(18f*s)),titleFg,tFlags|TextFormatFlags.Left);
            TextRenderer.DrawText(g,Hints[checkIndex],sf,new Rectangle(Width/2,(int)Math.Round(57f*s),Width-Width/2-padX,(int)Math.Round(18f*s)),p.TextTertiary,tFlags|TextFormatFlags.Right);

            var outer=SegOuter();
            using(var ob=new SolidBrush(p.WellBg)) Art.FillRound(g,ob,outer,6f*s);
            using(var op=new Pen(p.Border,1f)) Art.DrawRound(g,op,outer,6f*s);

            float inset=2.5f*s;
            float segW=(outer.Width-inset*2f)/3f;
            float segH=outer.Height-inset*2f;
            Color thumbFill=p.Dark?Color.FromArgb(62,69,86):p.CardBg;
            Color thumbBorder=p.Dark?Color.FromArgb(82,91,112):p.Border;
            for(int i=0;i<3;i++) {
                var sr=new RectangleF(outer.X+inset+i*segW+0.5f,outer.Y+inset,segW-1f,segH);
                bool active=(i==checkIndex);
                bool hot=(!active && i==hoverSeg && Enabled);
                Color fg;
                if(!Enabled) {
                    if(active) using(var b=new SolidBrush(p.DisabledFill)) Art.FillRound(g,b,sr,4.5f*s);
                    fg=p.DisabledText;
                } else if(active) {
                    Art.DrawElevatedCard(g,sr,4.5f*s,thumbFill,thumbBorder,p.BorderTopHighlight,p.BorderBottom);
                    fg=p.Dark?p.TextPrimary:p.Accent;
                } else if(hot) {
                    using(var b=new SolidBrush(p.ControlHover)) Art.FillRound(g,b,sr,4.5f*s);
                    fg=p.TextPrimary;
                } else {
                    fg=p.TextSecondary;
                }
                Font lf=active?new Font(segF,FontStyle.Bold):segF;
                try {
                    TextRenderer.DrawText(g,Levels[i],lf,Rectangle.Round(sr),fg,
                        TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
                } finally {
                    if(active && lf!=segF) lf.Dispose();
                }
            }
        }
    }

    sealed class PivotSearchBar : Control {
        const int EM_SETCUEBANNER=0x1501;
        [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd,int msg,IntPtr wParam,string lParam);

        static readonly string[] Labels={ "全部", "可清理", "已完成", "异常" };
        readonly int[] counts=new int[4];
        readonly TextBox searchBox=new TextBox();
        int filterIndex;
        int hoverTab=-1;
        bool hoverClear;
        bool searchFocused;
        public Palette Theme;
        public float Zoom;
        public Font CountFont;
        public event EventHandler FilterChanged;
        public event EventHandler QueryChanged;

        public PivotSearchBar() {
            Theme=Palette.LightTheme;
            Zoom=1f;
            DoubleBuffered=true;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);

            searchBox.BorderStyle=BorderStyle.None;
            searchBox.HandleCreated+=(s,e)=>ApplyCueBanner();
            searchBox.TextChanged+=(s,e)=>{
                Invalidate(Rectangle.Round(SearchRect()));
                EventHandler h=QueryChanged;
                if(h!=null) h(this,EventArgs.Empty);
            };
            searchBox.GotFocus+=(s,e)=>{ searchFocused=true; Invalidate(Rectangle.Round(SearchRect())); };
            searchBox.LostFocus+=(s,e)=>{ searchFocused=false; Invalidate(Rectangle.Round(SearchRect())); };
            searchBox.KeyDown+=(s,e)=>{
                if(e.KeyCode==Keys.Escape && searchBox.Text.Length>0) {
                    e.SuppressKeyPress=true;
                    searchBox.Text="";
                }
            };
            Controls.Add(searchBox);
        }

        void ApplyCueBanner() {
            if(searchBox.IsHandleCreated) {
                try { SendMessage(searchBox.Handle,EM_SETCUEBANNER,(IntPtr)1,"搜索文件名..."); } catch {}
            }
        }

        public int FilterIndex {
            get { return filterIndex; }
            set {
                int clamped=Math.Max(0,Math.Min(3,value));
                if(filterIndex==clamped) return;
                filterIndex=clamped;
                Invalidate();
                EventHandler h=FilterChanged;
                if(h!=null) h(this,EventArgs.Empty);
            }
        }

        public string Query {
            get { return searchBox.Text; }
            set {
                string next=value??"";
                if(searchBox.Text==next) return;
                searchBox.Text=next;
            }
        }

        public void SetCounts(int all,int ready,int done,int err) {
            counts[0]=all; counts[1]=ready; counts[2]=done; counts[3]=err;
            Invalidate();
        }

        public void FocusSearch() {
            searchBox.Focus();
            searchBox.SelectAll();
        }

        public void ClearSearch() {
            searchBox.Text="";
        }

        public void ApplyThemeAndScale(Palette p,float s,Font f,Font cf) {
            Theme=p;
            Zoom=s;
            Font=f;
            CountFont=cf;
            searchBox.Font=f;
            searchBox.BackColor=searchFocused?p.CardBg:p.ControlBg;
            searchBox.ForeColor=p.TextPrimary;
            LayoutSearch();
            Invalidate();
        }

        RectangleF SearchRect() {
            float s=Zoom>0f?Zoom:1f;
            float sw=Math.Min(210f*s,Math.Max(140f*s,Width*0.30f));
            float sh=27f*s;
            return new RectangleF(Width-sw-12f*s,(Height-sh)/2f,sw,sh);
        }

        RectangleF ClearBtnRect() {
            float s=Zoom>0f?Zoom:1f;
            var sr=SearchRect();
            float sz=20f*s;
            return new RectangleF(sr.Right-sz-3f*s,sr.Y+(sr.Height-sz)/2f,sz,sz);
        }

        void LayoutSearch() {
            float s=Zoom>0f?Zoom:1f;
            var sr=SearchRect();
            float rightPad=!string.IsNullOrEmpty(searchBox.Text)?26f:(searchFocused?10f:48f);
            int left=(int)Math.Round(sr.X+26f*s);
            int right=(int)Math.Round(sr.Right-rightPad*s);
            int h=Math.Max(14,searchBox.PreferredHeight);
            int top=(int)Math.Round(sr.Y+(sr.Height-h)/2f);
            searchBox.SetBounds(left,top,Math.Max(20,right-left),h);
            searchBox.BackColor=searchFocused?(Theme??Palette.LightTheme).CardBg:(Theme??Palette.LightTheme).ControlBg;
        }

        RectangleF[] TabRects(Graphics g) {
            float s=Zoom>0f?Zoom:1f;
            var rects=new RectangleF[4];
            float x=8f*s;
            Font cf=CountFont??Font;
            var mFlags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
            using(var bf=new Font(Font,FontStyle.Bold)) {
                for(int i=0;i<4;i++) {
                    Size ls=TextRenderer.MeasureText(g,Labels[i],bf,new Size(120,Height),mFlags);
                    string ct=counts[i].ToString();
                    Size cs=TextRenderer.MeasureText(g,ct,cf,new Size(60,Height),mFlags);
                    float cw=Math.Max(18f*s,cs.Width+9f*s);
                    float w=7f*s+ls.Width+6f*s+cw+7f*s;
                    rects[i]=new RectangleF(x,0,w,Height);
                    x+=w+4f*s;
                }
            }
            return rects;
        }

        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            LayoutSearch();
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            int ht=-1;
            using(var g=CreateGraphics()) {
                var rects=TabRects(g);
                var sr=SearchRect();
                if(e.X<sr.Left-6f) {
                    for(int i=0;i<4;i++) if(rects[i].Contains(e.X,e.Y)) { ht=i; break; }
                }
            }
            bool hc=!string.IsNullOrEmpty(searchBox.Text) && ClearBtnRect().Contains(e.X,e.Y);
            if(ht!=hoverTab || hc!=hoverClear) {
                hoverTab=ht;
                hoverClear=hc;
                Cursor=(ht>=0 || hc)?Cursors.Hand:Cursors.Default;
                Invalidate();
            }
        }
        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            if(hoverTab!=-1 || hoverClear) { hoverTab=-1; hoverClear=false; Cursor=Cursors.Default; Invalidate(); }
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left) return;
            if(!string.IsNullOrEmpty(searchBox.Text) && ClearBtnRect().Contains(e.X,e.Y)) {
                searchBox.Text="";
                searchBox.Focus();
                return;
            }
            if(SearchRect().Contains(e.X,e.Y)) {
                searchBox.Focus();
                return;
            }
            using(var g=CreateGraphics()) {
                var rects=TabRects(g);
                for(int i=0;i<4;i++) {
                    if(rects[i].Contains(e.X,e.Y)) { FilterIndex=i; return; }
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            float s=Zoom>0f?Zoom:1f;
            LayoutSearch();
            g.Clear(p.WellBg);
            g.SmoothingMode=SmoothingMode.AntiAlias;

            // Pivot tabs (measured with Bold metrics so active state never shifts siblings)
            var rects=TabRects(g);
            Font cf=CountFont??Font;
            var sr=SearchRect();
            var mFlags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
            using(var bf=new Font(Font,FontStyle.Bold)) {
                for(int i=0;i<4;i++) {
                    var r=rects[i];
                    if(r.Right>sr.Left-6f) break;
                    bool active=(i==filterIndex);
                    bool hot=(!active && i==hoverTab);
                    if(hot) {
                        using(var hb=new SolidBrush(p.ControlHover)) {
                            Art.FillRound(g,hb,new RectangleF(r.X+1f*s,7f*s,r.Width-2f*s,Height-14f*s),5f*s);
                        }
                    }
                    Color fg=active?p.TextPrimary:(hot?p.TextPrimary:p.TextSecondary);
                    Size lsBold=TextRenderer.MeasureText(g,Labels[i],bf,new Size(120,Height),mFlags);
                    int tx=(int)Math.Round(r.X+7f*s);
                    TextRenderer.DrawText(g,Labels[i],active?bf:Font,new Rectangle(tx,0,lsBold.Width+2,Height),fg,
                        mFlags|TextFormatFlags.Left|TextFormatFlags.VerticalCenter);

                    string ct=counts[i].ToString();
                    Size cs=TextRenderer.MeasureText(g,ct,cf,new Size(60,Height),mFlags);
                    float cw=Math.Max(18f*s,cs.Width+9f*s), ch=16f*s;
                    var cRect=new RectangleF(tx+lsBold.Width+6f*s,(Height-ch)/2f,cw,ch);
                    bool zeroInactive=(!active && counts[i]==0);
                    Color cBg=(i==3 && counts[i]>0)?p.DangerSoft:(active?p.AccentSoft:(zeroInactive?Color.FromArgb(p.Dark?28:18,p.TextTertiary):p.Divider));
                    Color cFg=(i==3 && counts[i]>0)?p.Danger:(active?p.Accent:(zeroInactive?Color.FromArgb(p.Dark?110:140,p.TextTertiary):p.TextTertiary));
                    using(var cb=new SolidBrush(cBg)) Art.FillRound(g,cb,cRect,ch/2f);
                    TextRenderer.DrawText(g,ct,cf,Rectangle.Round(cRect),cFg,
                        mFlags|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);

                    if(active) {
                        float contentW=cRect.Right-tx;
                        float iw=Math.Max(20f*s,contentW*0.78f);
                        float ix=tx+(contentW-iw)/2f;
                        using(var ib=new SolidBrush(p.Accent)) {
                            Art.FillRound(g,ib,new RectangleF(ix,Height-2.6f*s,iw,2.5f*s),1.25f*s);
                        }
                    }
                }
            }

            // Bottom hairline
            using(var bp=new Pen(p.Border,1f)) g.DrawLine(bp,0,Height-1,Width,Height-1);

            // Search pill box
            Color sBg=searchFocused?p.CardBg:p.ControlBg;
            Color sBorder=searchFocused?p.Accent:p.Border;
            using(var sb=new SolidBrush(sBg)) Art.FillRound(g,sb,sr,sr.Height/2f);
            using(var sp=new Pen(sBorder,searchFocused?1.4f:1f)) Art.DrawRound(g,sp,sr,sr.Height/2f);
            float iconSz=12.5f*s;
            Art.DrawGlyph(g,Glyph.Search,new RectangleF(sr.X+8f*s,sr.Y+(sr.Height-iconSz)/2f,iconSz,iconSz),searchFocused?p.Accent:p.TextTertiary,Math.Max(1.2f,1.35f*s));
            if(!string.IsNullOrEmpty(searchBox.Text)) {
                var cr=ClearBtnRect();
                if(hoverClear) using(var cb=new SolidBrush(p.ControlHover)) Art.FillRound(g,cb,cr,cr.Height/2f);
                float cSz=10f*s;
                Art.DrawGlyph(g,Glyph.Close,new RectangleF(cr.X+(cr.Width-cSz)/2f,cr.Y+(cr.Height-cSz)/2f,cSz,cSz),hoverClear?p.TextPrimary:p.TextTertiary,Math.Max(1.2f,1.3f*s));
            } else if(!searchFocused) {
                var kFlags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
                Size ks=TextRenderer.MeasureText(g,"Ctrl+F",cf,new Size(80,24),kFlags);
                float kw=ks.Width+10f*s, kh=18f*s;
                var kr=new RectangleF(sr.Right-kw-5f*s,sr.Y+(sr.Height-kh)/2f,kw,kh);
                using(var kb=new SolidBrush(p.WellBg)) Art.FillRound(g,kb,kr,4f*s);
                using(var kp=new Pen(p.Border,1f)) Art.DrawRound(g,kp,kr,4f*s);
                TextRenderer.DrawText(g,"Ctrl+F",cf,Rectangle.Round(kr),p.TextTertiary,kFlags|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            }
        }
    }

    sealed class EdgeDropZone : Control {
        public bool Hot;
        public float Zoom;
        public Palette Theme;
        public event EventHandler BrowseFiles;
        public event EventHandler BrowseFolder;

        bool hover;
        int hoverTile=-1;
        Bitmap hero;
        float heroDpi;
        bool heroDark;

        public EdgeDropZone() {
            Zoom=1f;
            Theme=Palette.LightTheme;
            DoubleBuffered=true;
            TabStop=true;
            Cursor=Cursors.Hand;
            AccessibleName="添加 PSD 或 PSB 文件";
            AccessibleRole=AccessibleRole.PushButton;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);
        }

        internal void SetHover(bool value,int tile=-1) {
            hover=value;
            hoverTile=tile;
            Invalidate();
        }

        protected override void Dispose(bool disposing) {
            if(disposing && hero!=null) { hero.Dispose(); hero=null; }
            base.Dispose(disposing);
        }

        RectangleF TileRect(int idx) {
            float s=Zoom>0f?Zoom:1f;
            float tw=206f*s, th=40f*s, gap=12f*s;
            float totalW=tw*2f+gap;
            float sx=(Width-totalW)/2f;
            float sy=Height/2f+64f*s;
            return new RectangleF(sx+idx*(tw+gap),sy,tw,th);
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            int ht=-1;
            if(TileRect(0).Contains(e.X,e.Y)) ht=0;
            else if(TileRect(1).Contains(e.X,e.Y)) ht=1;
            if(ht!=hoverTile) { hoverTile=ht; Invalidate(); }
        }
        protected override void OnMouseEnter(EventArgs e) { hover=true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover=false; hoverTile=-1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left) return;
            Focus();
            if(TileRect(1).Contains(e.X,e.Y)) {
                EventHandler h=BrowseFolder;
                if(h!=null) h(this,EventArgs.Empty);
            } else {
                EventHandler h=BrowseFiles;
                if(h!=null) h(this,EventArgs.Empty);
            }
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            if(e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter) {
                e.SuppressKeyPress=true;
                EventHandler h=BrowseFiles;
                if(h!=null) h(this,EventArgs.Empty);
                return;
            }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            float s=Zoom>0f?Zoom:1f;
            g.Clear(p.CardBg);
            g.SmoothingMode=SmoothingMode.AntiAlias;

            bool dragActive=Hot;
            bool wellHover=!Hot && ((hover && hoverTile<0) || Focused);
            float pad=14f*s;
            var well=new RectangleF(pad,pad,Width-pad*2f,Height-pad*2f);
            float r=10f*s;
            Color topC=dragActive?p.DropHoverTop:p.WellBg;
            Color botC=dragActive?p.RowSelected:(wellHover?p.DropHoverBottom:p.WellBg);
            Color wellBorder=dragActive?p.Accent:(wellHover?Color.FromArgb(125,p.Accent):p.Border);
            float borderW=dragActive?1.8f:(wellHover?1.2f:1f);
            using(var path=Art.RoundRect(well,r))
            using(var fill=new LinearGradientBrush(Rectangle.Round(well),topC,botC,90f))
            using(var pen=new Pen(wellBorder,borderW)) {
                g.FillPath(fill,path);
                g.DrawPath(pen,path);
            }

            if(hero==null || Math.Abs(heroDpi-s)>0.01f || heroDark!=p.Dark) {
                if(hero!=null) hero.Dispose();
                hero=Art.BuildHero(s,p);
                heroDpi=s;
                heroDark=p.Dark;
            }

            int mid=Height/2;
            int iw=(int)Math.Round(240f*s), ih=(int)Math.Round(116f*s);
            g.DrawImage(hero,(Width-iw)/2,mid-(int)Math.Round(126f*s),iw,ih);

            string title=Hot?"释放鼠标以开始扫描":"将 PSD / PSB 文件或文件夹拖入此处";
            using(var tf=Art.Font(16.5f*s,true)) {
                TextRenderer.DrawText(g,title,tf,new Rectangle(0,mid-(int)Math.Round(4f*s),Width,(int)Math.Round(26f*s)),dragActive?p.Accent:p.TextPrimary,
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            }
            using(var sf=Art.Font(12f*s)) {
                TextRenderer.DrawText(g,"自动递归子目录  ·  精确剥离冗余 XMP 元数据，保留全部图层与像素",sf,
                    new Rectangle(0,mid+(int)Math.Round(24f*s),Width,(int)Math.Round(20f*s)),p.TextSecondary,
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            }

            // Two Fluent quick-action tiles
            DrawTile(g,TileRect(0),Glyph.FileDoc,"选择文件","Ctrl+O",hoverTile==0,p,s);
            DrawTile(g,TileRect(1),Glyph.Folder,"选择文件夹","Ctrl+Shift+O",hoverTile==1,p,s);
        }

        void DrawTile(Graphics g,RectangleF r,Glyph icon,string label,string keyHint,bool hot,Palette p,float s) {
            Color fill=hot?p.AccentSoft:p.ControlBg;
            Color border=hot?p.Accent:p.Border;
            Art.DrawElevatedCard(g,r,7f*s,fill,border,p.BorderTopHighlight,hot?p.Accent:p.BorderBottom);
            float isz=14f*s;
            Art.DrawGlyph(g,icon,new RectangleF(r.X+13f*s,r.Y+(r.Height-isz)/2f,isz,isz),hot?p.Accent:p.TextSecondary,Math.Max(1.3f,1.45f*s));
            using(var lf=Art.Font(12.5f*s,hot)) {
                TextRenderer.DrawText(g,label,lf,new Rectangle((int)Math.Round(r.X+33f*s),(int)Math.Round(r.Y),(int)Math.Round(r.Width-116f*s),(int)Math.Round(r.Height)),
                    hot?p.Accent:p.TextPrimary,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            }
            using(var kf=Art.UiFont(10.5f*s,false)) {
                Size ks=TextRenderer.MeasureText(g,keyHint,kf,new Size(120,30),TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
                float kw=ks.Width+8f*s, kh=19f*s;
                var kr=new RectangleF(r.Right-kw-8f*s,r.Y+(r.Height-kh)/2f,kw,kh);
                using(var kb=new SolidBrush(hot?Color.FromArgb(p.Dark?90:150,p.CardBg):p.WellBg)) Art.FillRound(g,kb,kr,4f*s);
                TextRenderer.DrawText(g,keyHint,kf,Rectangle.Round(kr),
                    hot?p.Accent:p.TextTertiary,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            }
        }
    }

    sealed class InfoBarStrip : Control {
        public Palette Theme;
        public float Zoom;
        public int Kind;
        public string Message;

        public InfoBarStrip() {
            Theme=Palette.LightTheme;
            Zoom=1f;
            Message="";
            DoubleBuffered=true;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            float s=Zoom>0f?Zoom:1f;
            Color bg=(Kind==2)?p.DangerSoft:p.WellBg;
            Color fg=(Kind==2)?p.Danger:p.TextSecondary;
            Color ic=(Kind==2)?p.Danger:(Kind==1?p.Success:p.Accent);
            Glyph glyph=(Kind==2)?Glyph.ErrorCircle:(Kind==1?Glyph.CheckCircle:Glyph.Info);

            g.Clear(bg);
            using(var dp=new Pen(p.Divider,1f)) g.DrawLine(dp,0,0,Width,0);
            float sz=14f*s;
            Art.DrawGlyph(g,glyph,new RectangleF(15f*s,(Height-sz)/2f,sz,sz),ic,Math.Max(1.3f,1.45f*s));
            var tr=new Rectangle((int)Math.Round(36f*s),0,Math.Max(0,Width-(int)Math.Round(48f*s)),Height);
            TextRenderer.DrawText(g,Message??"",Font,tr,fg,
                TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
        }
    }

    sealed class SlimScroll : Control {
        public Palette Theme;
        public float Zoom;
        public int HeaderHeight { get; set; }
        public int TotalRows { get; set; }
        public int VisibleRows { get; set; }
        public int FirstRow { get; set; }
        public event Action<int> ScrollRequested;

        bool hover, dragging;
        int dragOffsetY;

        public SlimScroll() {
            Theme=Palette.LightTheme;
            Zoom=1f;
            DoubleBuffered=true;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
        }

        int MaxFirst { get { return Math.Max(0,TotalRows-VisibleRows); } }

        RectangleF ThumbRect() {
            float s=Zoom>0f?Zoom:1f;
            int topPad=HeaderHeight+Math.Max(3,(int)Math.Round(3f*s));
            int bottomPad=Math.Max(3,(int)Math.Round(3f*s));
            float trackH=Math.Max(1f,Height-topPad-bottomPad);
            if(TotalRows<=0 || VisibleRows<=0 || TotalRows<=VisibleRows) return RectangleF.Empty;
            float thumbH=Math.Max(26f*s,trackH*VisibleRows/TotalRows);
            if(thumbH>trackH) thumbH=trackH;
            float range=trackH-thumbH;
            float ratio=MaxFirst>0?((float)FirstRow/MaxFirst):0f;
            if(ratio<0f) ratio=0f;
            if(ratio>1f) ratio=1f;
            float tw=Math.Max(4f,5f*s);
            return new RectangleF((Width-tw)/2f,topPad+range*ratio,tw,thumbH);
        }

        void EmitRowAt(float thumbTop) {
            float s=Zoom>0f?Zoom:1f;
            int topPad=HeaderHeight+Math.Max(3,(int)Math.Round(3f*s));
            int bottomPad=Math.Max(3,(int)Math.Round(3f*s));
            float trackH=Math.Max(1f,Height-topPad-bottomPad);
            var tr=ThumbRect();
            float range=trackH-tr.Height;
            int target=0;
            if(range>0f && MaxFirst>0) {
                float r=(thumbTop-topPad)/range;
                if(r<0f) r=0f;
                if(r>1f) r=1f;
                target=(int)Math.Round(r*MaxFirst);
            }
            Action<int> h=ScrollRequested;
            if(h!=null) h(target);
        }

        protected override void OnMouseEnter(EventArgs e) { hover=true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover=false; if(!dragging) Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left || MaxFirst<=0 || e.Y<HeaderHeight) return;
            var tr=ThumbRect();
            dragging=true;
            Capture=true;
            if(e.Y>=tr.Top && e.Y<=tr.Bottom) dragOffsetY=(int)(e.Y-tr.Top);
            else { dragOffsetY=(int)(tr.Height/2f); EmitRowAt(e.Y-dragOffsetY); }
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if(dragging) EmitRowAt(e.Y-dragOffsetY);
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            if(dragging) { dragging=false; Capture=false; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            g.Clear(p.CardBg);
            if(HeaderHeight>0) {
                Color hdrBg=p.Dark?Color.FromArgb(35,39,48):Color.FromArgb(249,251,254);
                using(var hb=new SolidBrush(hdrBg)) g.FillRectangle(hb,0,0,Width,HeaderHeight);
                using(var bp=new Pen(p.Border,1f)) g.DrawLine(bp,0,HeaderHeight-1,Width,HeaderHeight-1);
            }
            var tr=ThumbRect();
            if(!tr.IsEmpty) {
                Color thumb=(dragging || hover)?p.Accent:p.ScrollThumb;
                using(var b=new SolidBrush(thumb)) Art.FillRound(g,b,tr,tr.Width/2f);
            }
        }
    }

    sealed class Grid : DataGridView {
        public event EventHandler WheelScrolled;
        public string EmptyMessage;
        public Color EmptyTextColor;

        public Grid() {
            DoubleBuffered=true;
            EmptyMessage="";
            EmptyTextColor=Color.Gray;
        }

        protected override void OnMouseWheel(MouseEventArgs e) {
            int visCount=Rows.GetRowCount(DataGridViewElementStates.Visible);
            if(visCount>0) {
                int displayed=Math.Max(1,DisplayedRowCount(false));
                if(visCount>displayed) {
                    int delta=e.Delta>0?-3:3;
                    int curIdx=FirstDisplayedScrollingRowIndex;
                    if(curIdx<0) curIdx=0;
                    int steps=Math.Abs(delta);
                    int next=curIdx;
                    for(int i=0;i<steps;i++) {
                        int cand=delta>0?Rows.GetNextRow(next,DataGridViewElementStates.Visible):Rows.GetPreviousRow(next,DataGridViewElementStates.Visible);
                        if(cand<0) break;
                        next=cand;
                    }
                    if(next!=curIdx) {
                        FirstDisplayedScrollingRowIndex=next;
                        EventHandler h=WheelScrolled;
                        if(h!=null) h(this,EventArgs.Empty);
                    }
                    return;
                }
            }
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if(Rows.Count>0 && Rows.GetRowCount(DataGridViewElementStates.Visible)==0 && !string.IsNullOrEmpty(EmptyMessage)) {
                var r=new Rectangle(0,ColumnHeadersHeight,Width,Math.Max(0,Height-ColumnHeadersHeight));
                TextRenderer.DrawText(e.Graphics,EmptyMessage,Font,r,EmptyTextColor,
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            }
        }
    }

    sealed class AuthorFooter : Control {
        public Palette Theme;
        public float Zoom;
        public string AuthorText;
        public string TagText;
        public bool Compact;
        public Font NameFont;
        public Font MetaFont;
        public Font LinkFont;
        public event Action<int> LinkClicked;
        public event Action<int> HoveredLinkChanged;

        int hoverIndex=-1;
        int downIndex=-1;
        RectangleF pill0, pill1;

        public AuthorFooter() {
            Theme=Palette.LightTheme;
            Zoom=1f;
            AuthorText="PaceSpace";
            TagText="开源项目";
            DoubleBuffered=true;
            TabStop=true;
            SetStyle(ControlStyles.ResizeRedraw|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);
        }

        internal void SetHoverLink(int index) {
            hoverIndex=index;
            Invalidate();
        }

        void CalcPills(Graphics g,out RectangleF r0,out RectangleF r1) {
            float s=Zoom>0f?Zoom:1f;
            Font lf=LinkFont??Font;
            var flags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
            string t0="GitHub 仓库";
            string t1="问题反馈";
            Size s0=g!=null?TextRenderer.MeasureText(g,t0,lf,new Size(300,40),flags):TextRenderer.MeasureText(t0,lf,new Size(300,40),flags);
            Size s1=g!=null?TextRenderer.MeasureText(g,t1,lf,new Size(300,40),flags):TextRenderer.MeasureText(t1,lf,new Size(300,40),flags);

            float padX=5f*s;
            float branchSz=12f*s;
            float extSz=9.5f*s;
            float gapB=4.5f*s;
            float gapE=3.5f*s;
            float pillH=Compact?Math.Max(18f,Height-2f):21f*s;
            float w0=padX+branchSz+gapB+s0.Width+gapE+extSz+padX;
            float w1=padX+s1.Width+gapE+extSz+padX;

            if(Compact) {
                float y0=(Height-pillH)/2f;
                r0=new RectangleF(Width-w0,y0,w0,pillH);
                r1=RectangleF.Empty;
            } else {
                float y0=25f*s;
                r0=new RectangleF(0f,y0,w0,pillH);
                r1=new RectangleF(r0.Right+8f*s,y0,w1,pillH);
            }
        }

        int HitTest(int x,int y) {
            RectangleF r0, r1;
            CalcPills(null,out r0,out r1);
            if(!r0.IsEmpty && r0.Contains(x,y)) return 0;
            if(!r1.IsEmpty && r1.Contains(x,y)) return 1;
            return -1;
        }

        void UpdateHover(int next) {
            if(next==hoverIndex) return;
            hoverIndex=next;
            Cursor=hoverIndex>=0?Cursors.Hand:Cursors.Default;
            Action<int> h=HoveredLinkChanged;
            if(h!=null) h(hoverIndex);
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            UpdateHover(HitTest(e.X,e.Y));
        }
        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);
            downIndex=-1;
            UpdateHover(-1);
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left) {
                int hit=HitTest(e.X,e.Y);
                if(hit>=0) {
                    Focus();
                    downIndex=hit;
                    Invalidate();
                }
            }
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            if(e.Button==MouseButtons.Left && downIndex>=0) {
                int prev=downIndex;
                downIndex=-1;
                int hit=HitTest(e.X,e.Y);
                Invalidate();
                if(hit==prev) {
                    Action<int> h=LinkClicked;
                    if(h!=null) h(prev);
                }
            }
        }
        protected override void OnKeyDown(KeyEventArgs e) {
            if(e.KeyCode==Keys.Enter || e.KeyCode==Keys.Space) {
                e.Handled=true;
                Action<int> h=LinkClicked;
                if(h!=null) h(0);
                return;
            }
            base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        void DrawPill(Graphics g,RectangleF r,bool hasBranch,string text,bool hot,bool down,Palette p,float s) {
            if(r.IsEmpty) return;
            Font lf=LinkFont??Font;
            float radius=5f*s;
            if(hot || down) {
                using(var b=new SolidBrush(down?p.ControlPressed:p.ControlHover)) Art.FillRound(g,b,r,radius);
                using(var pen=new Pen(p.Border,1f)) Art.DrawRound(g,pen,r,radius);
            }
            Color fg=(hot || down)?p.Accent:p.TextSecondary;
            Color extFg=(hot || down)?p.Accent:p.TextTertiary;
            float pressY=down?0.6f*s:0f;
            float padX=5f*s;
            float x=r.X+padX;
            float stroke=Math.Max(1.15f,1.25f*s);
            if(hasBranch) {
                float bsz=12f*s;
                Art.DrawGlyph(g,Glyph.CodeBranch,new RectangleF(x,r.Y+(r.Height-bsz)/2f+pressY,bsz,bsz),fg,stroke);
                x+=bsz+4.5f*s;
            }
            var flags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
            Size ts=TextRenderer.MeasureText(g,text,lf,new Size(300,40),flags);
            var tr=new Rectangle((int)Math.Round(x),(int)Math.Round(r.Y+pressY),ts.Width+2,(int)Math.Round(r.Height));
            TextRenderer.DrawText(g,text,lf,tr,fg,flags|TextFormatFlags.VerticalCenter);
            float esz=9.5f*s;
            float ex=r.Right-padX-esz;
            Art.DrawGlyph(g,Glyph.ExternalLink,new RectangleF(ex,r.Y+(r.Height-esz)/2f+pressY,esz,esz),extFg,Math.Max(1.1f,1.2f*s));
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;
            Palette p=Theme??Palette.LightTheme;
            float s=Zoom>0f?Zoom:1f;
            g.Clear(Parent!=null?Parent.BackColor:p.ShellBg);
            g.SmoothingMode=SmoothingMode.AntiAlias;

            Font nf=NameFont??Font;
            Font mf=MetaFont??Font;
            CalcPills(g,out pill0,out pill1);

            if(Compact) {
                var flags=TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
                TextRenderer.DrawText(g,AuthorText??"",nf,new Rectangle((int)Math.Round(5f*s),0,Math.Max(10,(int)Math.Round(pill0.Left-10f*s)),Height),p.TextTertiary,flags);
                DrawPill(g,pill0,true,"GitHub 仓库",hoverIndex==0,downIndex==0,p,s);
            } else {
                // Subtle top hairline divider optically aligned to external headers (x=18..242 window X)
                using(var dp=new Pen(Color.FromArgb(p.Dark?150:175,p.Divider),1f)) {
                    g.DrawLine(dp,5f*s,0.5f,Width-5f*s,0.5f);
                }

                // Line 1: author name & quiet open-source tag
                int l1Top=(int)Math.Round(6f*s);
                int l1H=(int)Math.Round(16f*s);
                var mFlags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
                string prefix="作者";
                Size ps=TextRenderer.MeasureText(g,prefix,mf,new Size(120,30),mFlags);
                int ax=(int)Math.Round(5f*s);
                TextRenderer.DrawText(g,prefix,mf,new Rectangle(ax,l1Top,ps.Width+2,l1H),p.TextTertiary,mFlags|TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
                int nx=ax+ps.Width+(int)Math.Round(5f*s);
                TextRenderer.DrawText(g,AuthorText??"",nf,new Rectangle(nx,l1Top,Math.Max(10,Width-nx-(int)Math.Round(58f*s)),l1H),p.TextSecondary,mFlags|TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g,TagText??"",mf,new Rectangle((int)Math.Round(Width*0.5f),l1Top,Width-(int)Math.Round(Width*0.5f)-(int)Math.Round(5f*s),l1H),
                    p.TextTertiary,mFlags|TextFormatFlags.Right|TextFormatFlags.VerticalCenter);

                // Line 2: interactive GitHub repo & issue feedback ghost pills
                DrawPill(g,pill0,true,"GitHub 仓库",hoverIndex==0,downIndex==0,p,s);
                DrawPill(g,pill1,false,"问题反馈",hoverIndex==1,downIndex==1,p,s);
                if(hoverIndex==-1 && downIndex==-1 && !pill0.IsEmpty && !pill1.IsEmpty) {
                    float dx=(pill0.Right+pill1.Left)/2f;
                    float dy=pill0.Y+pill0.Height/2f;
                    float dr=1.1f*s;
                    using(var db=new SolidBrush(p.TextTertiary)) g.FillEllipse(db,dx-dr,dy-dr,dr*2f,dr*2f);
                }
            }

            if(Focused && !pill0.IsEmpty) {
                using(var fp=new Pen(p.Accent,1f)) Art.DrawRound(g,fp,pill0,5f*s);
            }
        }
    }
}
