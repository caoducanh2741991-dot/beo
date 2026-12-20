using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace V15Voice {
public sealed class CloneReferenceReview {
 public double Duration,ActiveSeconds,LeadingSilence,TrailingSilence,RmsDb,PeakDb;
 public readonly List<string> Warnings=new List<string>();
 public string Summary {get{return String.Format(System.Globalization.CultureInfo.GetCultureInfo("vi-VN"),"Mẫu {0:0.0}s · có tín hiệu khoảng {1:0.0}s · RMS {2:0.0} dBFS",Duration,ActiveSeconds,RmsDb)+"\r\n"+(Warnings.Count==0?"Mức tín hiệu phù hợp sơ bộ. Vẫn cần nghe kiểm tra giọng, nhiễu và bản chép lời.":String.Join("\r\n",Warnings));}}
}
public static class CloneQuality52 {
 public static CloneReferenceReview Review(Wave w,bool vi=false,double sourceTruePeak=Double.NaN){
  if(w==null||w.Samples==null||w.Samples.Length==0||w.Rate<8000||w.Rate>96000)throw new ArgumentException("Mẫu âm thanh không hợp lệ.");
  var r=new CloneReferenceReview{Duration=w.Duration};int step=Math.Max(1,w.Rate/50);double total=0,peak=0;var rms=new List<double>();
  for(int i=0;i<w.Samples.Length;i+=step){double sum=0;int count=Math.Min(step,w.Samples.Length-i);for(int j=0;j<count;j++){double x=w.Samples[i+j];sum+=x*x;peak=Math.Max(peak,Math.Abs(x));}total+=sum;rms.Add(Math.Sqrt(sum/count));}
  r.RmsDb=20*Math.Log10(Math.Max(1e-9,Math.Sqrt(total/w.Samples.Length)/32768));r.PeakDb=20*Math.Log10(Math.Max(1e-9,peak/32768));
  double threshold=Math.Max(70,rms.Max()*.035);int first=-1,last=-1;long active=0;
  for(int i=0;i<rms.Count;i++)if(rms[i]>=threshold){if(first<0)first=i;last=i;active+=Math.Min(step,w.Samples.Length-i*step);}
  r.ActiveSeconds=active/(double)w.Rate;r.LeadingSilence=first<0?r.Duration:first*step/(double)w.Rate;r.TrailingSilence=last<0?r.Duration:Math.Max(0,r.Duration-(last+1)*step/(double)w.Rate);
  if(r.ActiveSeconds<(vi?2:5))r.Warnings.Add("Ít tín hiệu hữu ích; chọn đoạn nói liên tục, rõ hơn.");
  if(r.LeadingSilence>.8||r.TrailingSilence>.8)r.Warnings.Add("Có khoảng yên dài ở đầu/cuối; chỉnh vị trí và độ dài mẫu.");
  if(r.ActiveSeconds<r.Duration*.55)r.Warnings.Add("Nhiều khoảng yên; thử mẫu có lời đọc đều hơn.");
  if(r.RmsDb<-34)r.Warnings.Add("Mẫu nhỏ tiếng; nên chọn bản thu rõ hơn thay vì tự tăng gain.");
  if(!Double.IsNaN(sourceTruePeak)&&sourceTruePeak>=-.1)r.Warnings.Add("Đỉnh nguồn sát/vượt 0 dBFS; nghe kiểm tra méo/clipping.");
  return r;
 }
 public static string ReferenceText(EngineKind kind,bool full,string text){
  if(kind!=EngineKind.Qwen||!full)return "";
  string value=(text??"").Trim();if(value.Length==0)throw new ArgumentException("Chế độ ưu tiên độ giống Qwen cần nhập đúng toàn bộ lời trong đoạn mẫu. Nếu không có lời chính xác, chọn Chỉ âm sắc.");
  if(value.Length>1000)throw new ArgumentException("Bản chép lời mẫu tối đa 1.000 ký tự; kiểm tra lại đoạn đã chọn.");
  return value;
 }
 public static string TestText(EngineKind kind){return kind==EngineKind.VieNeu?"Có một điều rất nhỏ mà chúng ta thường bỏ qua. Và đôi khi, chính điều đó lại thay đổi cả câu chuyện.":"Sometimes, the smallest detail changes the whole story. But what happened next was something nobody expected.";}
}
public partial class MainForm {
 async void TestClone52(string file,double offset,double length,EngineKind kind,string transcript){
  if(busy)return;
  string folder=Path.Combine(Path.GetTempPath(),"beo_clone52_"+Guid.NewGuid().ToString("N"));bool started=false;string original=Path.Combine(folder,"reference.wav");var output=new List<KeyValuePair<string,string>>();
  try{
   Directory.CreateDirectory(folder);active=new KokoroEngine{Root=root};var importer=active;started=true;SetBusy(true);double sourcePeak=Double.NaN;
   status.Text="Đang kiểm tra mẫu…";
   Wave reference=await Task.Run(()=>UserVoices.Import(root,file,original,offset,length,()=>importer.Cancelled,kind==EngineKind.VieNeu,p=>sourcePeak=p));var review=CloneQuality52.Review(reference,kind==EngineKind.VieNeu,sourcePeak);
   if(importer.Cancelled)throw new OperationCanceledException();importer.Dispose();active=null;
   string text=CloneQuality52.TestText(kind);
   var modes=new List<string>{transcript};if(kind==EngineKind.Qwen&&!String.IsNullOrWhiteSpace(transcript))modes.Add("");
   foreach(string words in modes){string label=kind==EngineKind.Qwen?(words.Length>0?"Qwen · âm thanh + lời mẫu":"Qwen · chỉ âm sắc"):kind.ToString();string wav=Path.Combine(folder,"test"+output.Count+".wav");
    var profile=new VoiceProfile{Name="Mẫu đối chứng",Kind=kind,ModelFolder=kind==EngineKind.Qwen?"qwen_base":kind==EngineKind.Chatterbox?"chatter_nano":"vieneu_v3",Speaker=-1,ReferencePath=original,ReferenceText=words};
    var engine=EngineFor(profile,true);active=engine;status.Text="Đang tạo "+label+" (1.0x, không cache)…";
    try{engine.CheckFiles();await Task.Run(()=>engine.Generate(text,1.0,wav));if(engine.Cancelled)throw new OperationCanceledException();output.Add(new KeyValuePair<string,string>(label,wav));}finally{engine.Dispose();active=null;}
   }
   SetBusy(false);status.Text="Đã tạo mẫu đối chứng · nghe và chọn cách phù hợp.";
   using(var dialog=new Form{Text="So sánh độ giống giọng",StartPosition=FormStartPosition.CenterParent,Size=new Size(650,420),MinimumSize=new Size(520,320),Font=new Font("Segoe UI",10)}){
    var layout=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};dialog.Controls.Add(layout);
    layout.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(580,0),Text=review.Summary});
    layout.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(580,0),Text="Câu thử mới (không dùng lại lời gốc): "+text});
    layout.Controls.Add(Btn("▶ Nghe mẫu gốc",(s,e)=>Play(original)));
    foreach(var item in output){string path=item.Value;layout.Controls.Add(Btn("▶ "+item.Key,(s,e)=>Play(path)));}
    layout.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(580,0),Text="Nghe âm sắc, nhịp, phát âm và độ tự nhiên. Không có điểm % giống giọng tự động; chọn lại chế độ trong tab Clone nếu cần."});
    layout.Controls.Add(Btn("Đóng",(s,e)=>dialog.Close()));dialog.ShowDialog(this);
   }
  }catch(OperationCanceledException){status.Text="Đã dừng thử giọng.";}catch(Exception e){Error(e);}finally{if(started){if(active!=null)active.Dispose();active=null;SetBusy(false);}if(player!=null)player.Stop();try{Directory.Delete(folder,true);}catch{}}
 }
}
}

