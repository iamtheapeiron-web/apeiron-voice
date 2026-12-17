using System;
using System.Drawing;
using System.Drawing.Drawing2D;
public static class Ink {
    public static GraphicsPath Box(float x,float y,float w,float h,float r){
        float d=Math.Min(2*r,Math.Min(w,h));
        var path=new GraphicsPath();
        path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
        path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
        path.CloseFigure();return path;
    }
    public static void Text(Graphics g,string text,Color c,float size,float x,float y,float w,float h,bool bold=false,bool center=false){
        if(w<=0)return;
        using(var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(c))
        using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(text,font,brush,new RectangleF(x,y,w,h),fmt);
    }
    public static void Icon(Graphics g,int kind,Color color,float x,float y,float size){
        var old=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/24,size/24);
        using(var p=new Pen(color,2){StartCap=LineCap.Round,EndCap=LineCap.Round}){
            if(kind==2){
                g.DrawEllipse(p,9,9,6,6);
                foreach(int a in new[]{-42,138})foreach(int r in new[]{7,11})g.DrawArc(p,12-r,12-r,2*r,2*r,a,84);
            }else if(kind==3){
                g.DrawArc(p,3,3,18,18,180,180);g.DrawRectangle(p,3,12,4,6);g.DrawRectangle(p,17,12,4,6);
                g.DrawArc(p,11,14,10,8,0,90);g.DrawLine(p,12,22,16,22);
            }else if(kind==4){
                g.DrawEllipse(p,5,5,14,14);g.DrawEllipse(p,10,10,4,4);
                for(int i=0;i<8;i++){double a=i*Math.PI/4;float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);g.DrawLine(p,12+7*dx,12+7*dy,12+9*dx,12+9*dy);}
            }else{
                using(var path=Box(9,2,6,13,3))g.DrawPath(p,path);
                g.DrawArc(p,5,5,14,14,0,180);g.DrawLine(p,12,19,12,22);g.DrawLine(p,9,22,15,22);
                if(kind==1){p.Width=2.8f;g.DrawLine(p,2,2,22,22);}
            }
        }
        g.Restore(old);
    }
    public static void Badge(Graphics g,string caption,int size){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var old=g.Save();g.ScaleTransform(size/80f,size/80f);
        g.Clear(Color.FromArgb(13,18,29));
        // Avoid Mono's Split(char, StringSplitOptions), absent on Windows Framework.
        int separator=caption.IndexOf('\n');
        string win=separator<0?caption:caption.Substring(0,separator);
        string obs=separator<0?"OBS ?":caption.Substring(separator+1);
        for(int i=0;i<2;i++){
            string row=i==0?win:obs;bool unknown=row.Contains("?"),on=row.Contains(" ON");
            Color tone=unknown?Color.FromArgb(255,198,93):on?Color.FromArgb(98,242,188):Color.FromArgb(255,130,124);
            int y=4+37*i;
            using(var path=Box(4,y,72,35,9))
            using(var brush=new SolidBrush(Color.FromArgb(34,tone)))g.FillPath(brush,path);
            if(unknown)Text(g,"?",tone,23,7,y,25,34,true,true);
            else Icon(g,on?0:1,tone,8,y+6,23);
            Text(g,i==0?"WIN":"OBS",tone,14,31,y,43,34,true,true);
            if(row.EndsWith("*"))using(var b=new SolidBrush(Color.White))g.FillEllipse(b,68,y+3,5,5);
        }
        g.Restore(old);
    }
}
