using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Collections.Generic;
namespace V15Voice {
public partial class MainForm {
 sealed class Canvas541:PictureBox {
  public Canvas541(){SetStyle(ControlStyles.Selectable|ControlStyles.ResizeRedraw|ControlStyles.OptimizedDoubleBuffer,true);TabStop=true;}
  protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);var h=e as HandledMouseEventArgs;if(h!=null)h.Handled=true;}
 }
 readonly Timer auto541=new Timer{Interval=230};
 readonly Timer seek541=new Timer{Interval=200};
 readonly Label hint541=new Label{AutoSize=true,Margin=new Padding(5,8,0,0)};
 RectangleF box541;
 PointF grab541;
 float originX541,originY541,startDistance541;
 int startSize541,drag541,selected541=-1,focusWord541;
 bool snapX541,snapY541,large541;
 string sample541="A hidden cabin",line541="",caption541="";
 double at541;
 Match cue541;
 readonly Dictionary<int,string[]> words541=new Dictionary<int,string[]>();
 static readonly Regex blocks541=new Regex(@"(?m)^\s*(\d+)[ \t]*\r?\n(\d+:\d\d:\d\d[,.]\d{3})[ \t]*-->[ \t]*(\d+:\d\d:\d\d[,.]\d{3})[ \t]*\r?\n([^\r\n]+(?:\r?\n[^\r\n]+)*)",RegexOptions.Compiled);
 int Value541(string k){var c=opts540[k];return c is ComboBox?((ComboBox)c).SelectedIndex:(int)((NumericUpDown)c).Value;}
 void Set541(string k,double v){var z=(NumericUpDown)opts540[k];z.Value=Math.Min(z.Maximum,Math.Max(z.Minimum,(decimal)Math.Round(v)));}
 Color Ink541(string k){return (Color)opts540[k].Tag;}
 static double Time541(string v){var z=Regex.Split(v,"[:,.]");return double.Parse(z[0])*3600+int.Parse(z[1])*60+int.Parse(z[2])+int.Parse(z[3])*.001;}
 void Times541(){
  words541.Clear();if(item540==null)return;
  try{string p=Path.Combine(item540.folder,"ccwords.tsv");if(File.Exists(p))foreach(var line in File.ReadLines(p)){
   var x=line.Split('\t');if(x.Length>=4)words541[int.Parse(x[0])]=x;
  }}catch{words541.Clear();}
 }
 void Current541(){
  if(frame540.IsDisposed)return;cue541=null;selected541=-1;
  double a=0,b=1;
  foreach(Match m in blocks541.Matches(script540.Text)){
   try{double l=Time541(m.Groups[2].Value),r=Time541(m.Groups[3].Value);if(l<=at541&&at541<r){cue541=m;selected541=int.Parse(m.Groups[1].Value);a=l;b=r;break;}}catch(FormatException){}catch(OverflowException){}
  }
  line541=cue541==null?sample541:Regex.Replace(cue541.Groups[4].Value.Trim(),@"\s+"," ");
  string[] tokens=Regex.Matches(line541,@"[一-鿿ぁ-ヿ]|[^\s一-鿿ぁ-ヿ]+").Cast<Match>().Select(m=>m.Value).ToArray();
  if(tokens.Length==0){caption541="";frame540.Invalidate();return;}
  int active=cue541==null?Math.Min(1,tokens.Length-1):Math.Min(tokens.Length-1,(int)((at541-a)/(b-a)*tokens.Length));
  string[] stamp;
  if(cue541!=null&&words541.TryGetValue(selected541,out stamp)&&stamp.Length==tokens.Length+4&&stamp[3]==line541&&stamp[1]==Math.Round(a*1000).ToString()&&stamp[2]==Math.Round(b*1000).ToString()){
   for(int k=0;k<tokens.Length;k++){int ms;if(int.TryParse(stamp[4+k],out ms)&&ms<=at541*1000)active=k;}
  }
  int i=0,end=0;
  while(i<tokens.Length){
   end=Math.Min(tokens.Length,i+Value541("words"));
   while(end>i+1&&String.Join(" ",tokens.Skip(i).Take(end-i)).Length>Math.Max(10,1650/Value541("size")))end--;
   if(end<tokens.Length&&end-i>=3){
    if(tokens.Length-end==1)end--;
    while(end-i>2&&Regex.IsMatch(tokens[end-1],@"^(a|an|the|of|to|and|but|for|in|with|from|at|by|into|on|his|her|their|its)$",RegexOptions.IgnoreCase))end--;
    for(int j=end-1;j>i+1;j--)if(Regex.IsMatch(tokens[j-1],@"[.,!?;:。，！？]$")){end=j;break;}
   }
   if(active<end)break;i=end;
  }
  focusWord541=active-i;
  if(Value541("kind")==3)end=active+1;
  caption541=String.Join(line541.Contains(" ")?" ":"",tokens.Skip(i).Take(end-i));
  if(Value541("kind")==1)caption541=caption541.ToUpperInvariant();
  hint541.Text=cue541==null?"Chữ mẫu":"Câu "+selected541;
  frame540.Invalidate();
 }
 RectangleF Video541(){
  var im=frame540.Image;if(im==null)return RectangleF.Empty;
  float w=frame540.ClientSize.Width,h=frame540.ClientSize.Height,sc=Math.Min(w/im.Width,h/im.Height);
  return new RectangleF((w-im.Width*sc)/2,(h-im.Height*sc)/2,im.Width*sc,im.Height*sc);
 }
 static PointF[] Corners541(RectangleF b){return new[]{new PointF(b.Left,b.Top),new PointF(b.Right,b.Top),new PointF(b.Right,b.Bottom),new PointF(b.Left,b.Bottom)};}
 int Hit541(Point p){
  if(box541.IsEmpty)return -1;var points=Corners541(box541);
  for(int i=0;i<4;i++)if(Math.Abs(points[i].X-p.X)<=6&&Math.Abs(points[i].Y-p.Y)<=6)return i;
  return -1;
 }
 void Paint541(object sender,PaintEventArgs ev){
  var g=ev.Graphics;var video=Video541();box541=RectangleF.Empty;
  if(video.Width<8||video.Height<8||String.IsNullOrEmpty(caption541))return;
  var save=g.Save();
  try{
   g.SmoothingMode=SmoothingMode.AntiAlias;
   float sc=Math.Min(video.Width,video.Height)/1080f;
   float cx=video.X+video.Width*Value541("x")/100f,cy=video.Y+video.Height*Value541("y")/100f;
   float fs=(float)Math.Min(Math.Max(3,Value541("size")*sc),video.Width*.92/Math.Max(.68,caption541.Sum(ch=>ch>255?1:.68)));
   var fontStyle=Value541("kind")==4?FontStyle.Regular:FontStyle.Bold;
   using(var f=new Font(((ComboBox)opts540["font"]).Text,Math.Max(2,fs),fontStyle,GraphicsUnit.Pixel))
   using(var fam=f.FontFamily)
   using(var fmt=(StringFormat)StringFormat.GenericTypographic.Clone())
   using(var path=new GraphicsPath()){
    fmt.FormatFlags|=StringFormatFlags.MeasureTrailingSpaces;
    float em=fs*fam.GetEmHeight(f.Style)/Math.Max(1,(int)fam.GetLineSpacing(f.Style));
    path.AddString(caption541,fam,(int)f.Style,em,PointF.Empty,fmt);
    var r=path.GetBounds();if(r.Width<=0)return;
    using(var m=new Matrix()){m.Translate(cx-r.X-r.Width/2,cy-r.Y-r.Height/2);path.Transform(m);}
    r=path.GetBounds();box541=r;box541.Inflate(5,5);
    g.SetClip(video);
    int alpha=255*Value541("box")/100;
    if(alpha>0)using(var bg=new SolidBrush(Color.FromArgb(alpha,0,0,0)))g.FillRectangle(bg,RectangleF.Inflate(r,fs*.14f,fs*.14f));
    float off=sc*Value541("shadow");
    if(off>0){g.TranslateTransform(off,off);using(var shadow=new SolidBrush(Color.FromArgb(150,0,0,0)))g.FillPath(shadow,path);g.TranslateTransform(-off,-off);}
    int edge=Value541("edge");
    if(edge>0)using(var p=new Pen(Ink541("outline"),2*edge*sc){LineJoin=LineJoin.Round})g.DrawPath(p,path);
    using(var br=new SolidBrush(Ink541("fg")))g.FillPath(br,path);
    if(Value541("kind")==2){
     var tokens=Regex.Matches(caption541,caption541.Contains(" ")?@"\S+":@".");
     var token=tokens[Math.Min(tokens.Count-1,focusWord541)];
     float total=g.MeasureString(caption541,f,Int32.MaxValue,fmt).Width;
     if(total>0){
      float left=g.MeasureString(caption541.Substring(0,token.Index),f,Int32.MaxValue,fmt).Width;
      float right=g.MeasureString(caption541.Substring(0,token.Index+token.Length),f,Int32.MaxValue,fmt).Width;
      var st=g.Save();
      g.SetClip(new RectangleF(r.Left+r.Width*left/total-1,r.Top-1,r.Width*(right-left)/total+2,r.Height+2),CombineMode.Intersect);
      using(var hi=new SolidBrush(Ink541("hi")))g.FillPath(hi,path);g.Restore(st);
     }
    }
   }
   g.Restore(save);save=g.Save();
   using(var pen=new Pen(Color.Turquoise,1)){
    if(snapX541)g.DrawLine(pen,cx,video.Top,cx,video.Bottom);
    if(snapY541)g.DrawLine(pen,video.Left,cy,video.Right,cy);
    g.DrawRectangle(pen,box541.X,box541.Y,box541.Width,box541.Height);
    foreach(var p in Corners541(box541)){g.FillRectangle(Brushes.White,p.X-4,p.Y-4,8,8);g.DrawRectangle(Pens.Teal,p.X-4,p.Y-4,8,8);}
   }
  }finally{g.Restore(save);}
 }
 void Press541(object s,MouseEventArgs e){
  if(e.Button!=MouseButtons.Left||e.Clicks>1||frame540.Image==null)return;
  frame540.Focus();int k=Hit541(e.Location);
  if(k<0&&!box541.Contains(e.Location))return;
  drag541=k<0?1:2;grab541=e.Location;
  originX541=Value541("x");originY541=Value541("y");startSize541=Value541("size");
  startDistance541=Math.Max(1,Radius541(e.Location));frame540.Capture=true;
 }
 float Radius541(Point p){
  var r=Video541();double x=p.X-r.X-r.Width*originX541/100,y=p.Y-r.Y-r.Height*originY541/100;
  return (float)Math.Sqrt(x*x+y*y);
 }
 void Move541(object s,MouseEventArgs e){
  var r=Video541();if(r.Width<1||r.Height<1)return;
  if(drag541==0){var h=Hit541(e.Location);frame540.Cursor=h>=0?(h%2==0?Cursors.SizeNWSE:Cursors.SizeNESW):box541.Contains(e.Location)?Cursors.SizeAll:Cursors.Default;return;}
  if(drag541==2)Set541("size",startSize541*Radius541(e.Location)/startDistance541);
  else{
   double x=originX541+(e.X-grab541.X)*100/r.Width,y=originY541+(e.Y-grab541.Y)*100/r.Height;
   snapX541=Math.Abs(x-50)*r.Width<=450;snapY541=Math.Abs(y-50)*r.Height<=450;
   Set541("x",snapX541?50:x);Set541("y",snapY541?50:y);
  }
  frame540.Invalidate();
 }
 void End541(){drag541=0;snapX541=snapY541=false;frame540.Capture=false;frame540.Invalidate();}
 void Edit541(){
  var cue=cue541;
  if(cue==null&&script540.Text.Trim().Length>0){note540.Text="Vị trí này không có lời thoại. Tua đến câu muốn sửa.";return;}
  using(var editor=new Form{Text=cue==null?"Chỉnh chữ mẫu · không xuất vào video":"Sửa câu "+selected541+" · giữ mốc thời gian",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(500,119),MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
   var text=new TextBox{Text=line541,Left=12,Top=12,Width=475,Height=51,Multiline=true};
   var ok=new Button{Text="Áp dụng",Left=278,Top=76,Width=100,Height=31,DialogResult=DialogResult.OK};
   var no=new Button{Text="Hủy",Left=388,Top=76,Width=100,Height=31,DialogResult=DialogResult.Cancel};
   editor.Controls.AddRange(new Control[]{text,ok,no});editor.AcceptButton=ok;editor.CancelButton=no;
   if(editor.ShowDialog(this)!=DialogResult.OK||String.IsNullOrWhiteSpace(text.Text))return;
   string v=Regex.Replace(text.Text.Trim(),@"\s+"," ");
   if(cue==null){sample541=v;Current541();}
   else{script540.Select(cue.Groups[4].Index,cue.Groups[4].Length);script540.SelectedText=v;Save540();}
  }
 }
 void Wire541(TableLayoutPanel g,TableLayoutPanel mid,FlowLayoutPanel bar){
  frame540.Paint+=Paint541;
  frame540.MouseEnter+=(s,e)=>{if(frame540.Image!=null&&drag541==0&&!script540.Focused)frame540.Focus();};
  frame540.MouseDown+=Press541;frame540.MouseMove+=Move541;
  frame540.MouseCaptureChanged+=(s,e)=>{if(!frame540.Capture&&drag541!=0)End541();};
  frame540.MouseUp+=(s,e)=>End541();
  frame540.MouseWheel+=(s,e)=>{if(frame540.Image!=null&&e.Delta!=0){Set541("size",Value541("size")+Math.Sign(e.Delta)*3);var h=e as HandledMouseEventArgs;if(h!=null)h.Handled=true;}};
  frame540.MouseDoubleClick+=(s,e)=>{if(box541.Contains(e.Location)){End541();Edit541();}};
  script540.TextChanged+=(s,e)=>Current541();
  foreach(var pair in opts540){
   var c=pair.Value;bool regroup=pair.Key=="size"||pair.Key=="words"||pair.Key=="kind";
   EventHandler changed=(s,e)=>{if(lock540)return;if(regroup)Current541();else frame540.Invalidate();};
   if(c is NumericUpDown)((NumericUpDown)c).ValueChanged+=changed;
   if(c is ComboBox)((ComboBox)c).SelectedIndexChanged+=changed;
  }
  var big=Btn("Phóng lớn",null);big.Name="zoom541";
  float normal=g.ColumnStyles[0].Width;
  big.Click+=(s,e)=>{
   large541=!large541;
   mid.SuspendLayout();g.SuspendLayout();
   g.GetControlFromPosition(0,0).Visible=!large541;
   g.ColumnStyles[0].Width=large541?0:normal;
   foreach(int i in new[]{3,4}){mid.GetControlFromPosition(0,i).Visible=!large541;mid.RowStyles[i].Height=large541?0:(i==3?26:36);}
   mid.RowStyles[0].Height=large541?100:64;big.Text=large541?"Thu gọn":"Phóng lớn";
   g.ResumeLayout(true);mid.ResumeLayout(true);frame540.Invalidate();
  };
  bar.Controls.Add(big);bar.Controls.Add(hint541);
  auto541.Tick+=async(s,e)=>{auto541.Stop();if(!busy&&item540!=null&&page540.Visible&&!IsDisposed)await Run540("frame");};
  seek541.Tick+=(s,e)=>{seek541.Stop();if(!busy&&item540!=null&&!IsDisposed)Schedule541();};
  pos540.Scroll+=(s,e)=>{auto541.Stop();seek541.Stop();seek541.Start();};
  pos540.MouseDown+=(s,e)=>seek541.Stop();
  pos540.MouseUp+=(s,e)=>{seek541.Stop();Schedule541();};
  page540.VisibleChanged+=(s,e)=>{if(page540.Visible&&item540!=null&&frame540.Image==null&&!busy)Schedule541();};
  Disposed+=(s,e)=>{auto541.Dispose();seek541.Dispose();if(frame540.Image!=null)frame540.Image.Dispose();};
 }
 void Schedule541(){if(IsDisposed||Disposing)return;auto541.Stop();if(item540!=null)auto541.Start();}
}}
