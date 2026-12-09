using System;
using System.Drawing;
using System.Drawing.Imaging;

public static class SaluteArmMotion
{
    public static Bitmap Render(Bitmap source, double t)
    {
        var result=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppArgb);
        double ua=1.88+(3.4108-1.88)*t, la=1.52+(-1.1284-1.52)*t;
        var shoulder=new PointF(510,575);
        var elbow=new PointF((float)(510+150.416*Math.Cos(ua)),(float)(575+150.416*Math.Sin(ua)));
        using(var g=Graphics.FromImage(result))
        {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            var wrist=new PointF((float)(elbow.X+105.119*Math.Cos(la)),(float)(elbow.Y+105.119*Math.Sin(la)));
            using(var path=new System.Drawing.Drawing2D.GraphicsPath())
            using(var edge=new Pen(Color.FromArgb(23,31,52),78))
            using(var fill=new Pen(Color.FromArgb(120,165,244),70))
            using(var highlight=new Pen(Color.FromArgb(150,187,251),25)) {
                edge.StartCap=edge.EndCap=System.Drawing.Drawing2D.LineCap.Round;
                fill.StartCap=fill.EndCap=System.Drawing.Drawing2D.LineCap.Round;
                highlight.StartCap=highlight.EndCap=System.Drawing.Drawing2D.LineCap.Round;
                path.AddLine(shoulder,elbow);path.AddLine(elbow,wrist);
                edge.LineJoin=fill.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
                g.DrawPath(edge,path);g.DrawPath(fill,path);
                g.DrawLine(highlight,new PointF(shoulder.X-10,shoulder.Y-8),new PointF(elbow.X-8,elbow.Y-8));
            }
            DrawPart(g,source,new PointF(365,535),elbow,la+1.1284,
                new PointF[]{new PointF(340,300),new PointF(550,300),new PointF(550,450),new PointF(420,480),new PointF(350,445)});
        }
        return result;
    }
    static void DrawPart(Graphics g,Bitmap source,PointF origin,PointF target,double angle,PointF[] polygon)
    {
        var state=g.Save();
        g.TranslateTransform(target.X,target.Y);
        g.RotateTransform((float)(angle*180/Math.PI));
        g.TranslateTransform(-origin.X,-origin.Y);
        using(var path=new System.Drawing.Drawing2D.GraphicsPath()) {
            path.AddPolygon(polygon);g.SetClip(path);g.DrawImageUnscaled(source,0,0);
        }
        g.Restore(state);
    }
    public static Bitmap RenderHand(Bitmap source,double t)
    {
        double ua=1.88+(3.4108-1.88)*t, la=1.52+(-1.1284-1.52)*t;
        var elbow=new PointF((float)(510+150.416*Math.Cos(ua)),(float)(575+150.416*Math.Sin(ua)));
        var output=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(output)) {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            DrawPart(g,source,new PointF(365,535),elbow,la+1.1284,
                new PointF[]{new PointF(340,300),new PointF(550,300),new PointF(550,450),new PointF(420,480),new PointF(350,445)});
        }
        return output;
    }
}
