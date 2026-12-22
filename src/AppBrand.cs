using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
public static class AppBrand {
 [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern int SetCurrentProcessExplicitAppUserModelID(string id);
 public static void Initialize(){SetCurrentProcessExplicitAppUserModelID("Nocturnal.DownloadManager");}
 static readonly Icon logo=ReadIcon();
 static Icon ReadIcon(){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("logo")){return stream==null?SystemIcons.Application:new Icon(stream,new Size(32,32));}}
 public static void Apply(Form form){form.Icon=logo;}
 // A logo do cabeçalho vem do PNG embutido (assets/logo.png), não do .ico:
 // Icon.ToBitmap() perde o alfa e vira ruído pixelado, e ampliar 32px para
 // 48px borra. Renderiza em 96px com bicúbica e cantos arredondados; o
 // PictureBox reduz com qualidade.
 public static Bitmap LogoBitmap(){
  try{
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("logoPng")){
    if(stream!=null)using(var source=new Bitmap(stream)){
     var result=new Bitmap(96,96);
     using(var g=Graphics.FromImage(result)){
      g.SmoothingMode=SmoothingMode.AntiAlias;
      g.InterpolationMode=InterpolationMode.HighQualityBicubic;
      g.PixelOffsetMode=PixelOffsetMode.HighQuality;
      using(var path=new GraphicsPath()){
       int r=18,d=r*2;
       path.AddArc(0,0,d,d,180,90);path.AddArc(95-d,0,d,d,270,90);
       path.AddArc(95-d,95-d,d,d,0,90);path.AddArc(0,95-d,d,d,90,90);
       path.CloseFigure();g.SetClip(path);
       g.DrawImage(source,new Rectangle(0,0,96,96));
      }
     }
     return result;
    }
   }
  }catch{}
  try{return logo.ToBitmap();}catch{return SystemIcons.Application.ToBitmap();}
 }
}
