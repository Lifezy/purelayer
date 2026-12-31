using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace PureLayer {
    enum Glyph {
        None, Plus, Folder, Refresh, Trash, Sun, Moon, OpenFolder,
        Search, Close, Play, Info, CheckCircle, ErrorCircle, FileDoc,
        CodeBranch, ExternalLink
    }
    enum ButtonKind { Toolbar, Subtle, Primary, Danger }

    sealed class Palette {
        public bool Dark;
        public Color ShellBg, CardBg, WellBg;
        public Color ControlBg, ControlHover, ControlPressed;
        public Color Border, BorderBottom, BorderTopHighlight, Divider;
        public Color RowHover, RowSelected;
        public Color TextPrimary, TextSecondary, TextTertiary;
        public Color Accent, AccentHover, AccentFill, AccentFillHover, AccentFillPressed, OnAccent, AccentSoft;
        public Color PsbFill, PsbText;
        public Color Success, SuccessSoft, Warning, WarningSoft, Danger, DangerSoft;
        public Color DisabledFill, DisabledText, ScrollThumb;
        public Color DropHoverTop, DropHoverBottom;

        public static readonly Palette LightTheme=new Palette {
            Dark=false,
            ShellBg=Color.FromArgb(239,243,249),
            CardBg=Color.FromArgb(255,255,255),
            WellBg=Color.FromArgb(245,247,251),
            ControlBg=Color.FromArgb(255,255,255),
            ControlHover=Color.FromArgb(243,246,251),
            ControlPressed=Color.FromArgb(233,239,248),
            Border=Color.FromArgb(223,229,238),
            BorderBottom=Color.FromArgb(196,205,218),
            BorderTopHighlight=Color.FromArgb(0,255,255,255),
            Divider=Color.FromArgb(236,240,246),
            RowHover=Color.FromArgb(245,248,253),
            RowSelected=Color.FromArgb(235,243,254),
            TextPrimary=Color.FromArgb(26,29,36),
            TextSecondary=Color.FromArgb(92,100,112),
            TextTertiary=Color.FromArgb(134,144,158),
            Accent=Color.FromArgb(0,103,192),
            AccentHover=Color.FromArgb(0,91,161),
            AccentFill=Color.FromArgb(0,103,192),
            AccentFillHover=Color.FromArgb(0,91,161),
            AccentFillPressed=Color.FromArgb(0,78,140),
            OnAccent=Color.White,
            AccentSoft=Color.FromArgb(230,240,251),
            PsbFill=Color.FromArgb(239,234,252),
            PsbText=Color.FromArgb(91,60,196),
            Success=Color.FromArgb(15,123,15),
            SuccessSoft=Color.FromArgb(223,246,221),
            Warning=Color.FromArgb(157,93,0),
            WarningSoft=Color.FromArgb(255,244,206),
            Danger=Color.FromArgb(196,43,28),
            DangerSoft=Color.FromArgb(253,231,233),
            DisabledFill=Color.FromArgb(236,240,245),
            DisabledText=Color.FromArgb(152,161,174),
            ScrollThumb=Color.FromArgb(182,192,206),
            DropHoverTop=Color.FromArgb(255,255,255),
            DropHoverBottom=Color.FromArgb(234,243,254)
        };

        public static readonly Palette DarkTheme=new Palette {
            Dark=true,
            ShellBg=Color.FromArgb(27,29,35),
            CardBg=Color.FromArgb(39,43,53),
            WellBg=Color.FromArgb(33,37,46),
            ControlBg=Color.FromArgb(48,53,66),
            ControlHover=Color.FromArgb(57,63,78),
            ControlPressed=Color.FromArgb(43,48,60),
            Border=Color.FromArgb(55,61,74),
            BorderBottom=Color.FromArgb(44,49,60),
            BorderTopHighlight=Color.FromArgb(20,255,255,255),
            Divider=Color.FromArgb(48,53,65),
            RowHover=Color.FromArgb(46,51,64),
            RowSelected=Color.FromArgb(37,54,79),
            TextPrimary=Color.FromArgb(243,245,248),
            TextSecondary=Color.FromArgb(174,182,196),
            TextTertiary=Color.FromArgb(121,130,146),
            Accent=Color.FromArgb(76,194,255),
            AccentHover=Color.FromArgb(114,208,255),
            AccentFill=Color.FromArgb(0,120,212),
            AccentFillHover=Color.FromArgb(22,134,220),
            AccentFillPressed=Color.FromArgb(0,104,186),
            OnAccent=Color.White,
            AccentSoft=Color.FromArgb(31,52,77),
            PsbFill=Color.FromArgb(47,40,76),
            PsbText=Color.FromArgb(186,162,255),
            Success=Color.FromArgb(108,203,95),
            SuccessSoft=Color.FromArgb(29,55,36),
            Warning=Color.FromArgb(247,201,72),
            WarningSoft=Color.FromArgb(59,49,24),
            Danger=Color.FromArgb(255,153,164),
            DangerSoft=Color.FromArgb(68,35,39),
            DisabledFill=Color.FromArgb(38,42,52),
            DisabledText=Color.FromArgb(96,104,118),
            ScrollThumb=Color.FromArgb(76,85,102),
            DropHoverTop=Color.FromArgb(41,47,60),
            DropHoverBottom=Color.FromArgb(32,51,74)
        };
    }

    static class Art {
        public static Font Font(float size,bool bold=false) {
            return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }

        public static Font UiFont(float size,bool bold=false) {
            return new Font(bold?"Segoe UI Semibold":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }

        public static GraphicsPath RoundRect(RectangleF r,float radius) {
            var path=new GraphicsPath();
            if(r.Width<=0f || r.Height<=0f) return path;
            float d=Math.Min(radius*2f,Math.Min(r.Width,r.Height));
            if(d<=1f) {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X,r.Y,d,d,180,90);
            path.AddArc(r.Right-d,r.Y,d,d,270,90);
            path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
            path.AddArc(r.X,r.Bottom-d,d,d,90,90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g,Brush b,RectangleF r,float radius) {
            if(r.Width<=0f || r.Height<=0f) return;
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var p=RoundRect(r,radius)) g.FillPath(b,p);
            g.SmoothingMode=old;
        }

        public static void DrawRound(Graphics g,Pen p,RectangleF r,float radius) {
            if(r.Width<=0f || r.Height<=0f) return;
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=RoundRect(r,radius)) g.DrawPath(p,path);
            g.SmoothingMode=old;
        }

        public static void DrawElevatedCard(Graphics g,RectangleF r,float radius,Color fill,Color border,Color topHighlight,Color bottomBorder) {
            if(r.Width<=0f || r.Height<=0f) return;
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=RoundRect(r,radius)) {
                using(var b=new SolidBrush(fill)) g.FillPath(b,path);
                if(topHighlight.A>0) {
                    var state=g.Save();
                    g.SetClip(path,CombineMode.Intersect);
                    using(var hp=new Pen(topHighlight,1f)) {
                        g.DrawLine(hp,r.X+radius*0.6f,r.Y+0.8f,r.Right-radius*0.6f,r.Y+0.8f);
                    }
                    g.Restore(state);
                }
                if(bottomBorder.A>0 && bottomBorder!=border) {
                    var state=g.Save();
                    g.SetClip(path,CombineMode.Intersect);
                    using(var bp=new Pen(bottomBorder,1.1f)) {
                        g.DrawLine(bp,r.X+radius*0.55f,r.Bottom-0.5f,r.Right-radius*0.55f,r.Bottom-0.5f);
                    }
                    g.Restore(state);
                }
                if(border.A>0) {
                    using(var p=new Pen(border,1f)) g.DrawPath(p,path);
                }
            }
            g.SmoothingMode=old;
        }

        // Microsoft Edge / Fluent 2 layered glass prism mark (100x100 logical grid).
        public static void Mark(Graphics g,float x,float y,float size) {
            var state=g.Save();
            try {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.TranslateTransform(x,y);
                g.ScaleTransform(size/100f,size/100f);

                // Bottom deep cobalt sheet
                using(var p=RoundRect(new RectangleF(14,50,72,38),12))
                using(var b=new LinearGradientBrush(new PointF(14,50),new PointF(86,88),Color.FromArgb(0,78,154),Color.FromArgb(0,56,120))) {
                    var m=new Matrix();
                    m.RotateAt(-6f,new PointF(50,69));
                    p.Transform(m);
                    g.FillPath(b,p);
                }

                // Middle azure fluent layer
                using(var p=RoundRect(new RectangleF(16,32,70,40),12))
                using(var b=new LinearGradientBrush(new PointF(16,32),new PointF(86,72),Color.FromArgb(0,120,212),Color.FromArgb(0,95,184))) {
                    var m=new Matrix();
                    m.RotateAt(4f,new PointF(51,52));
                    p.Transform(m);
                    g.FillPath(b,p);
                    using(var rim=new Pen(Color.FromArgb(80,255,255,255),1.2f)) g.DrawPath(rim,p);
                }

                // Top sky-cyan translucent glass sheet with corner glint
                using(var p=RoundRect(new RectangleF(18,12,64,40),12))
                using(var b=new LinearGradientBrush(new PointF(18,12),new PointF(82,52),Color.FromArgb(41,151,255),Color.FromArgb(92,225,230))) {
                    g.FillPath(b,p);
                    var clipState=g.Save();
                    g.SetClip(p,CombineMode.Intersect);
                    using(var sheen=new LinearGradientBrush(new PointF(18,10),new PointF(68,38),Color.FromArgb(125,255,255,255),Color.FromArgb(0,255,255,255))) {
                        g.FillPolygon(sheen,new[]{
                            new PointF(16,10),new PointF(84,10),new PointF(56,38),new PointF(16,30)
                        });
                    }
                    g.Restore(clipState);
                    using(var rim=new Pen(Color.FromArgb(185,255,255,255),1.6f)) g.DrawPath(rim,p);
                }
            } finally {
                g.Restore(state);
            }
        }

        // Edge empty-state isometric PSD layer window -> detached <XMP/> chip illustration.
        public static Bitmap BuildHero(float dpi,Palette p) {
            float s=dpi>0f?dpi:1f;
            int w=(int)Math.Ceiling(240f*s), h=(int)Math.Ceiling(116f*s);
            var image=new Bitmap(w,h,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(image)) {
                g.Clear(Color.Transparent);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(s,s);

                // Soft cobalt ambient glow behind illustration
                using(var glowPath=new GraphicsPath()) {
                    glowPath.AddEllipse(24,8,192,98);
                    using(var pgb=new PathGradientBrush(glowPath)) {
                        pgb.CenterColor=Color.FromArgb(p.Dark?42:28,p.AccentFill);
                        pgb.SurroundColors=new[]{Color.FromArgb(0,p.AccentFill)};
                        g.FillPath(pgb,glowPath);
                    }
                }

                // Left layered PSD window card
                var cardBack=new RectangleF(24,20,92,72);
                using(var b=new SolidBrush(Color.FromArgb(p.Dark?48:24,p.AccentFill))) {
                    FillRound(g,b,new RectangleF(16,28,88,68),8);
                }
                DrawElevatedCard(g,cardBack,8,p.CardBg,p.Border,p.BorderTopHighlight,p.BorderBottom);
                // Window top titlebar dots
                Color[] dots=p.Dark?
                    new[]{Color.FromArgb(95,108,128),Color.FromArgb(78,90,110),Color.FromArgb(65,76,94)}:
                    new[]{Color.FromArgb(202,212,226),Color.FromArgb(212,221,234),Color.FromArgb(222,229,239)};
                for(int i=0;i<3;i++) {
                    using(var db=new SolidBrush(dots[i])) g.FillEllipse(db,33+i*9,29,4.5f,4.5f);
                }
                using(var sep=new Pen(p.Divider,1f)) g.DrawLine(sep,25,40,115,40);

                // Simulated layer rows inside card
                using(var tb=new SolidBrush(p.AccentFill)) FillRound(g,tb,new RectangleF(33,49,14,14),4);
                using(var lb1=new SolidBrush(p.TextTertiary)) FillRound(g,lb1,new RectangleF(53,51,50,4.5f),2.2f);
                using(var lb2=new SolidBrush(p.Border)) FillRound(g,lb2,new RectangleF(53,58,34,3.5f),1.7f);
                using(var tb2=new SolidBrush(p.PsbFill)) FillRound(g,tb2,new RectangleF(33,70,14,14),4);
                using(var lb3=new SolidBrush(p.PsbText)) FillRound(g,lb3,new RectangleF(36.5f,75,7,4),1.5f);
                using(var lb4=new SolidBrush(p.TextTertiary)) FillRound(g,lb4,new RectangleF(53,72,44,4.5f),2.2f);
                using(var lb5=new SolidBrush(p.Border)) FillRound(g,lb5,new RectangleF(53,79,28,3.5f),1.7f);

                // Dashed extraction bridge connector
                using(var dash=new Pen(Color.FromArgb(p.Dark?170:155,p.Accent),1.5f)) {
                    dash.DashPattern=new float[]{3.5f,3f};
                    g.DrawLine(dash,120,56,149,56);
                }
                using(var arrowPen=new Pen(p.Accent,1.6f)) {
                    arrowPen.StartCap=LineCap.Round;
                    arrowPen.EndCap=LineCap.Round;
                    arrowPen.LineJoin=LineJoin.Round;
                    g.DrawLines(arrowPen,new[]{new PointF(145,51.5f),new PointF(150.5f,56),new PointF(145,60.5f)});
                }

                // Right detached translucent <XMP/> metadata chip
                var state=g.Save();
                g.TranslateTransform(188,56);
                g.RotateTransform(6f);
                var chip=new RectangleF(-32,-19,64,38);
                using(var cb=new SolidBrush(p.AccentSoft)) FillRound(g,cb,chip,9);
                using(var cp=new Pen(Color.FromArgb(p.Dark?190:170,p.Accent),1.4f)) DrawRound(g,cp,chip,9);
                using(var cf=UiFont(10.5f,true))
                using(var brush=new SolidBrush(p.Accent)) {
                    var sf=new StringFormat { Alignment=StringAlignment.Center, LineAlignment=StringAlignment.Center };
                    g.DrawString("XMP",cf,brush,new RectangleF(-32,-16,64,20),sf);
                    sf.Dispose();
                }
                using(var strik=new Pen(Color.FromArgb(140,p.Accent),1.5f)) {
                    strik.StartCap=LineCap.Round;
                    strik.EndCap=LineCap.Round;
                    g.DrawLine(strik,-16,7,16,7);
                }
                g.Restore(state);

                // Small clean sparkle badge on left card corner (confirming clean pixels)
                using(var okB=new SolidBrush(p.Success)) g.FillEllipse(okB,104,13,18,18);
                using(var okRing=new Pen(p.CardBg,2f)) g.DrawEllipse(okRing,104,13,18,18);
                using(var ck=new Pen(Color.White,1.8f)) {
                    ck.StartCap=LineCap.Round;
                    ck.EndCap=LineCap.Round;
                    ck.LineJoin=LineJoin.Round;
                    g.DrawLines(ck,new[]{new PointF(109,22.2f),new PointF(112,25.2f),new PointF(117.5f,19.2f)});
                }
            }
            return image;
        }

        public static void DrawGlyph(Graphics g,Glyph kind,RectangleF box,Color color,float stroke) {
            if(kind==Glyph.None) return;
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float x=box.X, y=box.Y, w=box.Width, h=box.Height;
            float cx=x+w/2f, cy=y+h/2f;
            using(var pen=new Pen(color,stroke)) {
                pen.StartCap=LineCap.Round;
                pen.EndCap=LineCap.Round;
                pen.LineJoin=LineJoin.Round;
                switch(kind) {
                    case Glyph.Plus:
                        g.DrawLine(pen,cx,y+h*0.18f,cx,y+h*0.82f);
                        g.DrawLine(pen,x+w*0.18f,cy,x+w*0.82f,cy);
                        break;
                    case Glyph.Folder:
                        using(var path=new GraphicsPath()) {
                            path.AddLine(x+w*0.10f,y+h*0.26f,x+w*0.42f,y+h*0.26f);
                            path.AddLine(x+w*0.42f,y+h*0.26f,x+w*0.52f,y+h*0.38f);
                            path.AddLine(x+w*0.52f,y+h*0.38f,x+w*0.90f,y+h*0.38f);
                            path.AddLine(x+w*0.90f,y+h*0.38f,x+w*0.90f,y+h*0.80f);
                            path.AddLine(x+w*0.90f,y+h*0.80f,x+w*0.10f,y+h*0.80f);
                            path.CloseFigure();
                            g.DrawPath(pen,path);
                        }
                        break;
                    case Glyph.OpenFolder:
                        using(var path=new GraphicsPath()) {
                            path.AddLine(x+w*0.12f,y+h*0.76f,x+w*0.12f,y+h*0.26f);
                            path.AddLine(x+w*0.12f,y+h*0.26f,x+w*0.40f,y+h*0.26f);
                            path.AddLine(x+w*0.40f,y+h*0.26f,x+w*0.50f,y+h*0.38f);
                            path.AddLine(x+w*0.50f,y+h*0.38f,x+w*0.82f,y+h*0.38f);
                            path.AddLine(x+w*0.82f,y+h*0.38f,x+w*0.82f,y+h*0.50f);
                            g.DrawPath(pen,path);
                        }
                        using(var front=new GraphicsPath()) {
                            front.AddLine(x+w*0.12f,y+h*0.76f,x+w*0.24f,y+h*0.50f);
                            front.AddLine(x+w*0.24f,y+h*0.50f,x+w*0.92f,y+h*0.50f);
                            front.AddLine(x+w*0.92f,y+h*0.50f,x+w*0.80f,y+h*0.76f);
                            front.CloseFigure();
                            g.DrawPath(pen,front);
                        }
                        break;
                    case Glyph.Refresh:
                        float r=Math.Min(w,h)*0.34f;
                        g.DrawArc(pen,new RectangleF(cx-r,cy-r,r*2f,r*2f),-55f,285f);
                        double ang=-55.0*Math.PI/180.0;
                        float ax=cx+(float)(Math.Cos(ang)*r);
                        float ay=cy+(float)(Math.Sin(ang)*r);
                        g.DrawLine(pen,ax,ay,ax-w*0.22f,ay+h*0.02f);
                        g.DrawLine(pen,ax,ay,ax-w*0.02f,ay-h*0.22f);
                        break;
                    case Glyph.Trash:
                        g.DrawLine(pen,x+w*0.16f,y+h*0.28f,x+w*0.84f,y+h*0.28f);
                        g.DrawLine(pen,x+w*0.36f,y+h*0.28f,x+w*0.40f,y+h*0.15f);
                        g.DrawLine(pen,x+w*0.40f,y+h*0.15f,x+w*0.60f,y+h*0.15f);
                        g.DrawLine(pen,x+w*0.60f,y+h*0.15f,x+w*0.64f,y+h*0.28f);
                        using(var bin=new GraphicsPath()) {
                            bin.AddLine(x+w*0.24f,y+h*0.28f,x+w*0.29f,y+h*0.84f);
                            bin.AddLine(x+w*0.29f,y+h*0.84f,x+w*0.71f,y+h*0.84f);
                            bin.AddLine(x+w*0.71f,y+h*0.84f,x+w*0.76f,y+h*0.28f);
                            g.DrawPath(pen,bin);
                        }
                        g.DrawLine(pen,x+w*0.43f,y+h*0.44f,x+w*0.44f,y+h*0.69f);
                        g.DrawLine(pen,x+w*0.57f,y+h*0.44f,x+w*0.56f,y+h*0.69f);
                        break;
                    case Glyph.Sun:
                        float sr=Math.Min(w,h)*0.20f;
                        g.DrawEllipse(pen,cx-sr,cy-sr,sr*2f,sr*2f);
                        float r1=Math.Min(w,h)*0.31f, r2=Math.Min(w,h)*0.43f;
                        for(int i=0;i<8;i++) {
                            double a=i*Math.PI/4.0;
                            float cos=(float)Math.Cos(a), sin=(float)Math.Sin(a);
                            g.DrawLine(pen,cx+cos*r1,cy+sin*r1,cx+cos*r2,cy+sin*r2);
                        }
                        break;
                    case Glyph.Moon:
                        using(var moon=new GraphicsPath()) {
                            float mr=Math.Min(w,h)*0.36f;
                            var outer=new RectangleF(cx-mr,cy-mr,mr*2f,mr*2f);
                            moon.AddArc(outer,28f,248f);
                            moon.AddBezier(
                                cx+mr*0.36f,cy-mr*0.92f,
                                cx+mr*0.02f,cy-mr*0.22f,
                                cx+mr*0.28f,cy+mr*0.34f,
                                cx+mr*0.88f,cy+mr*0.47f);
                            moon.CloseFigure();
                            using(var b=new SolidBrush(color)) g.FillPath(b,moon);
                        }
                        break;
                    case Glyph.Search:
                        float cr=Math.Min(w,h)*0.28f;
                        g.DrawEllipse(pen,x+w*0.16f,y+h*0.16f,cr*2f,cr*2f);
                        g.DrawLine(pen,x+w*0.62f,y+h*0.62f,x+w*0.85f,y+h*0.85f);
                        break;
                    case Glyph.Close:
                        g.DrawLine(pen,x+w*0.23f,y+h*0.23f,x+w*0.77f,y+h*0.77f);
                        g.DrawLine(pen,x+w*0.77f,y+h*0.23f,x+w*0.23f,y+h*0.77f);
                        break;
                    case Glyph.Play:
                        using(var b=new SolidBrush(color))
                        using(var tri=new GraphicsPath()) {
                            tri.AddPolygon(new[]{
                                new PointF(x+w*0.26f,y+h*0.18f),
                                new PointF(x+w*0.82f,cy),
                                new PointF(x+w*0.26f,y+h*0.82f)
                            });
                            g.FillPath(b,tri);
                        }
                        break;
                    case Glyph.FileDoc:
                        using(var doc=new GraphicsPath()) {
                            doc.AddLine(x+w*0.22f,y+h*0.12f,x+w*0.60f,y+h*0.12f);
                            doc.AddLine(x+w*0.60f,y+h*0.12f,x+w*0.80f,y+h*0.32f);
                            doc.AddLine(x+w*0.80f,y+h*0.32f,x+w*0.80f,y+h*0.88f);
                            doc.AddLine(x+w*0.80f,y+h*0.88f,x+w*0.22f,y+h*0.88f);
                            doc.CloseFigure();
                            g.DrawPath(pen,doc);
                        }
                        g.DrawLine(pen,x+w*0.58f,y+h*0.12f,x+w*0.58f,y+h*0.32f);
                        g.DrawLine(pen,x+w*0.58f,y+h*0.32f,x+w*0.80f,y+h*0.32f);
                        break;
                    case Glyph.Info:
                        using(var b=new SolidBrush(color)) {
                            float er=Math.Min(w,h)*0.44f;
                            g.FillEllipse(b,cx-er,cy-er,er*2f,er*2f);
                        }
                        using(var ip=new Pen(Color.White,Math.Max(1.4f,stroke))) {
                            ip.StartCap=LineCap.Round; ip.EndCap=LineCap.Round;
                            g.DrawLine(ip,cx,y+h*0.44f,cx,y+h*0.72f);
                        }
                        using(var db=new SolidBrush(Color.White)) {
                            float dr=Math.Max(1.2f,w*0.09f);
                            g.FillEllipse(db,cx-dr,y+h*0.24f-dr*0.3f,dr*2f,dr*2f);
                        }
                        break;
                    case Glyph.CheckCircle:
                        using(var b=new SolidBrush(color)) {
                            float er=Math.Min(w,h)*0.44f;
                            g.FillEllipse(b,cx-er,cy-er,er*2f,er*2f);
                        }
                        using(var cp=new Pen(Color.White,Math.Max(1.4f,stroke))) {
                            cp.StartCap=LineCap.Round; cp.EndCap=LineCap.Round; cp.LineJoin=LineJoin.Round;
                            g.DrawLines(cp,new[]{
                                new PointF(x+w*0.29f,y+h*0.51f),
                                new PointF(x+w*0.44f,y+h*0.66f),
                                new PointF(x+w*0.72f,y+h*0.35f)
                            });
                        }
                        break;
                    case Glyph.ErrorCircle:
                        using(var b=new SolidBrush(color)) {
                            float er=Math.Min(w,h)*0.44f;
                            g.FillEllipse(b,cx-er,cy-er,er*2f,er*2f);
                        }
                        using(var ep=new Pen(Color.White,Math.Max(1.4f,stroke))) {
                            ep.StartCap=LineCap.Round; ep.EndCap=LineCap.Round;
                            g.DrawLine(ep,x+w*0.35f,y+h*0.35f,x+w*0.65f,y+h*0.65f);
                            g.DrawLine(ep,x+w*0.65f,y+h*0.35f,x+w*0.35f,y+h*0.65f);
                        }
                        break;
                    case Glyph.CodeBranch:
                        float nr=Math.Min(w,h)*0.11f;
                        float lx=x+w*0.26f, rx=x+w*0.74f;
                        float ty=y+h*0.23f, by=y+h*0.77f, ry=y+h*0.30f;
                        g.DrawLine(pen,lx,ty+nr,lx,by-nr);
                        g.DrawBezier(pen,
                            lx,y+h*0.62f,
                            lx+w*0.02f,y+h*0.46f,
                            rx,y+h*0.56f,
                            rx,ry+nr);
                        g.DrawEllipse(pen,lx-nr,ty-nr,nr*2f,nr*2f);
                        g.DrawEllipse(pen,lx-nr,by-nr,nr*2f,nr*2f);
                        g.DrawEllipse(pen,rx-nr,ry-nr,nr*2f,nr*2f);
                        break;
                    case Glyph.ExternalLink:
                        g.DrawLine(pen,x+w*0.22f,y+h*0.78f,x+w*0.78f,y+h*0.22f);
                        g.DrawLines(pen,new[]{
                            new PointF(x+w*0.42f,y+h*0.22f),
                            new PointF(x+w*0.78f,y+h*0.22f),
                            new PointF(x+w*0.78f,y+h*0.58f)
                        });
                        break;
                }
            }
            g.SmoothingMode=old;
        }

        // Standard Fluent 2 40x20 toggle switch (outline off, filled on, thumb expands on hover).
        public static void DrawFluentSwitch(Graphics g,RectangleF track,bool on,bool hover,bool enabled,Palette p,float s) {
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float r=track.Height/2f;
            if(on) {
                Color fill=!enabled?p.DisabledFill:(hover?p.AccentHover:p.AccentFill);
                using(var b=new SolidBrush(fill)) FillRound(g,b,track,r);
                float knob=(hover && enabled?13.5f:12f)*s;
                float pad=(track.Height-knob)/2f;
                Color kc=!enabled?p.DisabledText:(p.Dark?Color.FromArgb(20,24,30):Color.White);
                using(var kb=new SolidBrush(kc)) g.FillEllipse(kb,track.Right-pad-knob,track.Y+pad,knob,knob);
            } else {
                Color bg=!enabled?p.DisabledFill:(hover?p.ControlHover:Color.Transparent);
                Color stroke=!enabled?p.Border:(hover?p.TextSecondary:p.TextTertiary);
                if(bg.A>0) using(var b=new SolidBrush(bg)) FillRound(g,b,track,r);
                using(var pen=new Pen(stroke,Math.Max(1.1f,1.3f*s))) DrawRound(g,pen,track,r);
                float knob=(hover && enabled?13f:11f)*s;
                float pad=(track.Height-knob)/2f;
                Color kc=!enabled?p.DisabledText:(hover?p.TextPrimary:p.TextSecondary);
                using(var kb=new SolidBrush(kc)) g.FillEllipse(kb,track.X+pad,track.Y+pad,knob,knob);
            }
            g.SmoothingMode=old;
        }

        public static void DrawCheckBox(Graphics g,Rectangle box,int state,bool readOnly,bool completed,bool hot,Palette p,float s) {
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float radius=Math.Max(3f,4f*s);
            var rf=new RectangleF(box.X+0.5f,box.Y+0.5f,box.Width-1f,box.Height-1f);
            if(readOnly) {
                var df=new RectangleF(rf.X+0.5f,rf.Y+0.5f,rf.Width-1f,rf.Height-1f);
                using(var b=new SolidBrush(completed?p.SuccessSoft:p.WellBg)) FillRound(g,b,df,radius);
                using(var pen=new Pen(completed?Color.FromArgb(p.Dark?110:140,p.Success):p.Border,1f)) DrawRound(g,pen,df,radius);
                if(completed) {
                    using(var cp=new Pen(p.Success,Math.Max(1.4f,1.6f*s))) {
                        cp.StartCap=LineCap.Round; cp.EndCap=LineCap.Round; cp.LineJoin=LineJoin.Round;
                        g.DrawLines(cp,new[]{
                            new PointF(df.X+df.Width*0.25f,df.Y+df.Height*0.52f),
                            new PointF(df.X+df.Width*0.43f,df.Y+df.Height*0.70f),
                            new PointF(df.X+df.Width*0.76f,df.Y+df.Height*0.33f)
                        });
                    }
                }
                g.SmoothingMode=old;
                return;
            }
            if(state==1 || state==2) {
                using(var b=new SolidBrush(hot?p.AccentFillHover:p.AccentFill)) FillRound(g,b,rf,radius);
                using(var pen=new Pen(Color.White,Math.Max(1.6f,1.8f*s))) {
                    pen.StartCap=LineCap.Round; pen.EndCap=LineCap.Round; pen.LineJoin=LineJoin.Round;
                    if(state==1) {
                        g.DrawLines(pen,new[]{
                            new PointF(rf.X+rf.Width*0.24f,rf.Y+rf.Height*0.52f),
                            new PointF(rf.X+rf.Width*0.43f,rf.Y+rf.Height*0.71f),
                            new PointF(rf.X+rf.Width*0.77f,rf.Y+rf.Height*0.31f)
                        });
                    } else {
                        g.DrawLine(pen,rf.X+rf.Width*0.26f,rf.Y+rf.Height*0.5f,rf.X+rf.Width*0.74f,rf.Y+rf.Height*0.5f);
                    }
                }
            } else {
                using(var b=new SolidBrush(hot?p.ControlHover:p.ControlBg)) FillRound(g,b,rf,radius);
                using(var pen=new Pen(hot?p.Accent:p.BorderBottom,Math.Max(1f,1.2f*s))) DrawRound(g,pen,rf,radius);
            }
            g.SmoothingMode=old;
        }

        public static void DrawFluentRadio(Graphics g,RectangleF box,bool selected,bool caution,bool hot,bool enabled,Palette p,float s) {
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(selected) {
                Color outer=!enabled?p.DisabledFill:(caution?p.Warning:(hot?p.AccentFillHover:p.AccentFill));
                using(var b=new SolidBrush(outer)) g.FillEllipse(b,box);
                float dot=(hot && enabled?6.5f:5.8f)*s;
                Color inner=!enabled?p.DisabledText:Color.White;
                using(var ib=new SolidBrush(inner)) g.FillEllipse(ib,box.X+(box.Width-dot)/2f,box.Y+(box.Height-dot)/2f,dot,dot);
            } else {
                Color bg=!enabled?p.DisabledFill:(hot?p.ControlHover:p.ControlBg);
                Color stroke=!enabled?p.Border:(hot?p.Accent:(p.Dark?p.TextTertiary:p.BorderBottom));
                using(var b=new SolidBrush(bg)) g.FillEllipse(b,box);
                using(var pen=new Pen(stroke,Math.Max(1.1f,1.3f*s))) g.DrawEllipse(pen,box);
            }
            g.SmoothingMode=old;
        }
    }

    sealed class MenuPalette : ProfessionalColorTable {
        readonly Palette p;
        public MenuPalette(Palette palette) { p=palette; UseSystemColors=false; }
        public override Color ToolStripDropDownBackground { get { return p.CardBg; } }
        public override Color MenuBorder { get { return p.Border; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuItemSelected { get { return p.RowHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return p.RowHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return p.RowHover; } }
        public override Color ImageMarginGradientBegin { get { return p.CardBg; } }
        public override Color ImageMarginGradientMiddle { get { return p.CardBg; } }
        public override Color ImageMarginGradientEnd { get { return p.CardBg; } }
        public override Color SeparatorDark { get { return p.Divider; } }
        public override Color SeparatorLight { get { return p.Divider; } }
    }

    sealed class ThemedMenuRenderer : ToolStripProfessionalRenderer {
        readonly Palette p;
        public ThemedMenuRenderer(Palette palette) : base(new MenuPalette(palette)) {
            p=palette;
            RoundedEdges=true;
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            e.TextColor=e.Item.Enabled?p.TextPrimary:p.DisabledText;
            base.OnRenderItemText(e);
        }
    }
}
