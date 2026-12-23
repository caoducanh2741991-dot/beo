namespace V15Voice {
using System.Diagnostics;
using System.Threading;
using System.Drawing.Drawing2D;
public sealed class Preview534:Form {
 class View:Panel { public View(){DoubleBuffered=true;ResizeRedraw=true;} }
 View view=new View();
 TrackBar bar=new TrackBar();
 Label clock=new Label(),hint=new Label();
 CheckBox show=new CheckBox();
 ComboBox style=new ComboBox();
 Button play=new Button(),apply=new Button();
 System.Windows.Forms.Timer delay=new System.Windows.Forms.Timer{Interval=180};
 string python,script,path;
 Bitmap frame;
 Process proc;
 int generation,duration,current;
 bool playing,drag;
 int grip;
 PointF anchor;
 RectangleF box,start;
 public string Value {get{return Encode(box);}}
 public int StyleIndex {get{return style.SelectedIndex;}}
 public static string[] Styles={"Hòa nền mềm","Làm mờ","Khảm ô","Phủ đen"};
 static string Encode(RectangleF r){return String.Join(",",new[]{r.Left,r.Top,r.Right,r.Bottom}.Select(v=>Math.Round(v*10000).ToString(CultureInfo.InvariantCulture)));}
 public static RectangleF Decode(string s){
  try{var a=s.Split(',').Select(v=>Int32.Parse(v,CultureInfo.InvariantCulture)/10000f).ToArray();
   if(a.Length==4&&a[0]>=0&&a[1]>=0&&a[2]<=1&&a[3]<=1&&a[2]-a[0]>=.0099&&a[3]-a[1]>=.0099)return RectangleF.FromLTRB(a[0],a[1],a[2],a[3]);
  }catch{}return RectangleF.Empty;
 }
 public static RectangleF Fit(Size canvas,Size source){
  float z=Math.Min(canvas.Width/(float)source.Width,canvas.Height/(float)source.Height);
  return new RectangleF((canvas.Width-z*source.Width)/2,(canvas.Height-z*source.Height)/2,z*source.Width,z*source.Height);
 }
 RectangleF DisplayArea(){return frame==null?RectangleF.Empty:Fit(view.ClientSize,frame.Size);}
 static float Clamp(float x,float max){return Math.Max(0,Math.Min(max,x));}
 PointF Unit(Point p){var r=DisplayArea();return new PointF(Clamp((p.X-r.X)/r.Width,1),Clamp((p.Y-r.Y)/r.Height,1));}
 RectangleF ScreenBox(){var r=DisplayArea();return new RectangleF(r.X+box.X*r.Width,r.Y+box.Y*r.Height,box.Width*r.Width,box.Height*r.Height);}
 PointF[] Corners(RectangleF r){return new[]{new PointF(r.Left,r.Top),new PointF(r.Right,r.Top),new PointF(r.Left,r.Bottom),new PointF(r.Right,r.Bottom)};}
 int Hit(Point p){
  if(box.IsEmpty)return -1;
  var r=ScreenBox();var c=Corners(r);
  for(int i=0;i<4;i++)if(Math.Abs(c[i].X-p.X)<=9&&Math.Abs(c[i].Y-p.Y)<=9)return i;
  return r.Contains(p)?4:-1;
 }
 void PaintFrame(object sender,PaintEventArgs e){
  if(frame==null)return;
  var g=e.Graphics;g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(frame,DisplayArea());
  if(box.IsEmpty||playing)return;
  var r=ScreenBox();
  using(var pen=new Pen(Color.Turquoise,2))g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);
  foreach(var p in Corners(r)){g.FillRectangle(Brushes.Black,p.X-5,p.Y-5,10,10);g.FillRectangle(Brushes.White,p.X-4,p.Y-4,8,8);}
 }
 void Down(object sender,MouseEventArgs e){
  if(frame==null||e.Button!=MouseButtons.Left||!DisplayArea().Contains(e.Location))return;
  StopStream();drag=true;view.Capture=true;start=box;grip=Hit(e.Location);anchor=Unit(e.Location);
  if(grip>=0&&grip<4)anchor=Corners(box)[3-grip];
 }
 void Motion(object sender,MouseEventArgs e){
  if(frame==null)return;
  if(!drag){int i=Hit(e.Location);view.Cursor=i==4?Cursors.SizeAll:i<0?Cursors.Cross:i==0||i==3?Cursors.SizeNWSE:Cursors.SizeNESW;return;}
  var p=Unit(e.Location);
  if(grip==4)box=new RectangleF(Clamp(start.X+p.X-anchor.X,1-start.Width),Clamp(start.Y+p.Y-anchor.Y,1-start.Height),start.Width,start.Height);
  else box=RectangleF.FromLTRB(Math.Min(p.X,anchor.X),Math.Min(p.Y,anchor.Y),Math.Max(p.X,anchor.X),Math.Max(p.Y,anchor.Y));
  view.Invalidate();
 }
 void Up(object sender,MouseEventArgs e){
  if(!drag)return;Motion(sender,e);drag=false;view.Capture=false;
  if(box.Width<.01f||box.Height<.01f)box=start;
  view.Invalidate();Queue();
 }
 static string Stamp(int ms){return TimeSpan.FromMilliseconds(ms).ToString(@"mm\:ss\.f");}
 void UpdateTime(){clock.Text=Stamp(current)+" / "+Stamp(duration);bar.Value=Math.Min(bar.Maximum,current);}
 void StopStream(){
  generation++;delay.Stop();playing=false;play.Text="Phát";
  var p=proc;proc=null;if(p!=null)try{if(!p.HasExited)p.Kill();}catch{}
 }
 void Queue(){StopStream();apply.Enabled=false;UpdateTime();delay.Start();}
 async void LoadPreview(bool run){
  StopStream();int id=generation;int initial=current;
  playing=run;play.Text=run?"Tạm dừng":"Phát";apply.Enabled=false;
  bool masked=show.Checked&&!box.IsEmpty;
  hint.Text="Đang đọc video…";
  var folder=Path.Combine(Path.GetTempPath(),"beo534_"+Guid.NewGuid().ToString("N"));
  try{
   Directory.CreateDirectory(folder);
   string args="-X utf8 "+KokoroEngine.Q(script)+" "+KokoroEngine.Q(path)+" "+current+" "+(run?"1":"0")+" "+(masked?Value:"off")+" "+style.SelectedIndex+" "+KokoroEngine.Q(folder);
   var pi=new ProcessStartInfo(python,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardErrorEncoding=System.Text.Encoding.UTF8};
   using(var p=Process.Start(pi)){
    proc=p;var errors=p.StandardError.ReadToEndAsync();
    await Task.Run(()=>{
     using(var r=new BinaryReader(p.StandardOutput.BaseStream)){
      int length=r.ReadInt32();int count=0;
      var timer=Stopwatch.StartNew();
      while(generation==id){
       var h=r.ReadBytes(6);if(h.Length==0&&count>0)break;
       if(h.Length<6||h[0]!=66||h[1]!=77)throw new IOException("Không đọc được hình xem trước. "+(errors.Wait(1200)?errors.Result:""));
       int size=BitConverter.ToInt32(h,2);if(size<54||size>32000000)throw new IOException("Khung hình không hợp lệ.");
       byte[] body=r.ReadBytes(size-6);if(body.Length!=size-6)throw new EndOfStreamException();
       Bitmap next;
       using(var ms=new MemoryStream()){ms.Write(h,0,6);ms.Write(body,0,body.Length);ms.Position=0;using(var b=new Bitmap(ms))next=new Bitmap(b);}
       if(count==0)timer.Restart();
       int wait=(int)(count*1000L/12-timer.ElapsedMilliseconds);
       if(wait>0)Thread.Sleep(wait);
       if(generation!=id||IsDisposed){next.Dispose();break;}
       Invoke((Action)(()=>{
        if(id!=generation){next.Dispose();return;}
        if(frame!=null)frame.Dispose();frame=next;
        duration=length;bar.Maximum=Math.Max(1,duration-1);current=Math.Min(bar.Maximum,initial+count*1000/12);
        UpdateTime();view.Invalidate();apply.Enabled=play.Enabled=true;apply.Enabled=!box.IsEmpty;
        hint.Text="Kéo để khoanh vùng • Kéo trong khung để di chuyển • Kéo góc để đổi kích thước";
       }));
       count++;
      }
      p.WaitForExit();if(p.ExitCode!=0&&generation==id)throw new IOException("Không thể phát video.");
     }
    });
    await errors;
   }
  }catch(Exception ex){if(generation==id&&!IsDisposed){hint.Text="Không xem được video. "+ex.Message;apply.Enabled=false;}}
  finally{
   if(generation==id&&!IsDisposed){proc=null;playing=false;play.Text="Phát";view.Invalidate();}
   try{Directory.Delete(folder,true);}catch{}
  }
 }
 public Preview534(string py,string worker,string video,string saved,int choice){
  python=py;script=worker;path=video;box=Decode(saved);
  Text="BÉO  •  Xem trước và chọn vùng che    |    "+Path.GetFileName(path);
  StartPosition=FormStartPosition.CenterParent;Size=new Size(1060,770);MinimumSize=new Size(800,560);Font=new Font("Segoe UI",10);
  var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(8)};
  grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  foreach(int h in new[]{32,48,32,55})grid.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
  Controls.Add(grid);view.Dock=DockStyle.Fill;view.BackColor=Color.FromArgb(20,24,31);
  view.Paint+=PaintFrame;view.MouseDown+=Down;view.MouseMove+=Motion;view.MouseUp+=Up;grid.Controls.Add(view,0,0);
  bar.Dock=DockStyle.Fill;bar.TickStyle=TickStyle.None;bar.Maximum=1;bar.Scroll+=(s,e)=>{current=bar.Value;Queue();};grid.Controls.Add(bar,0,1);
  var line=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true};
  play.Enabled=false;play.Text="Phát";play.AutoSize=true;
  play.Click+=(s,e)=>{if(playing){StopStream();view.Invalidate();}else{if(current>=duration-110)current=0;LoadPreview(true);}};
  line.Controls.Add(play);
  foreach(int step in new[]{-1000,1000}){
   int n=step;var b=new Button{Text=n<0?"−1 giây":"+1 giây",AutoSize=true};
   b.Click+=(s,e)=>{current=Math.Max(0,Math.Min(bar.Maximum,current+n));Queue();};line.Controls.Add(b);
  }
  clock.AutoSize=true;clock.Margin=new Padding(10,9,16,0);line.Controls.Add(clock);
  show.Checked=true;show.AutoSize=true;show.Text="Xem lớp che";show.Margin=new Padding(6,8,6,0);show.CheckedChanged+=(s,e)=>Queue();line.Controls.Add(show);grid.Controls.Add(line,0,2);
  hint.Dock=DockStyle.Fill;grid.Controls.Add(hint,0,3);
  var bottom=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true};
  style.DropDownStyle=ComboBoxStyle.DropDownList;style.Width=185;style.Items.AddRange(Styles);style.SelectedIndex=choice;style.SelectedIndexChanged+=(s,e)=>Queue();bottom.Controls.Add(style);
  var clear=new Button{Text="Vẽ lại",AutoSize=true};clear.Click+=(s,e)=>{box=RectangleF.Empty;view.Invalidate();Queue();};bottom.Controls.Add(clear);
  apply.Text="Áp dụng vùng che";apply.AutoSize=true;apply.Enabled=false;apply.DialogResult=DialogResult.OK;bottom.Controls.Add(apply);
  var cancel=new Button{Text="Hủy",AutoSize=true,DialogResult=DialogResult.Cancel};bottom.Controls.Add(cancel);CancelButton=cancel;grid.Controls.Add(bottom,0,4);
  delay.Tick+=(s,e)=>LoadPreview(false);
  Shown+=(s,e)=>LoadPreview(false);
  FormClosing+=(s,e)=>StopStream();FormClosed+=(s,e)=>{delay.Dispose();if(frame!=null)frame.Dispose();};
 }
}
}
