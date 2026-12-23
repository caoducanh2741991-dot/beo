using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;
using V15Voice;
class Check534{
 static Preview534 f;
 static T Field<T>(string n){return (T)typeof(Preview534).GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);}
 static void Mouse(string n,int x,int y){typeof(Preview534).GetMethod(n,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,new object[]{null,new MouseEventArgs(MouseButtons.Left,1,x,y,0)});}
 [STAThread]static int Main(string[] a){
  Application.EnableVisualStyles();
  f=new Preview534(a[0],a[1],a[2],"",0);
  var t=new Timer{Interval=120};int step=0,ok=1;var watch=Stopwatch.StartNew();
  t.Tick+=(s,e)=>{
   t.Stop();
   try{
    if(Field<Label>("hint").Text.StartsWith("Không xem")||watch.Elapsed.TotalSeconds>55)throw new Exception("Timeout "+step+" "+Field<Label>("hint").Text);
    if(step==0&&Field<Bitmap>("frame")!=null){
     var r=Preview534.Fit(Field<Panel>("view").ClientSize,Field<Bitmap>("frame").Size);
     int x=(int)(r.X+r.Width*.18),y=(int)(r.Y+r.Height*.65);
     int x1=(int)(r.X+r.Width*.81),y1=(int)(r.Y+r.Height*.83);
     Mouse("Down",x,y);Mouse("Motion",x1,y1);Mouse("Up",x1,y1);
     var box=Preview534.Decode(f.Value);
     if(Math.Abs(box.Left-.18)>.01||Math.Abs(box.Bottom-.83)>.01)throw new Exception("Drag "+f.Value);
     Console.WriteLine("PASS drag "+f.Value);step++;
    }else if(step>0&&step<5&&Field<Button>("apply").Enabled){
     Console.WriteLine("PASS rendered style "+(step-1));
     if(step<4)Field<ComboBox>("style").SelectedIndex=step;
     else Field<Button>("play").PerformClick();
     step++;
    }else if(step==5&&Field<int>("current")>350){
     Field<Button>("play").PerformClick();
     Console.WriteLine("PASS playback "+Field<int>("current"));ok=0;f.Close();return;
    }
    t.Start();
   }catch(Exception ex){Console.WriteLine(ex);f.Close();}
  };
  t.Start();Application.Run(f);return ok;
 }
}
