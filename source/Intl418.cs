using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using System.Reflection;
using System.Collections.Generic;
namespace V15Voice {
public static class Intl418 {
 public static void Add(VoiceCatalog c,string root){
  var f=new FileInfo(Path.Combine(root,"model","voices.bin"));
  if(!f.Exists||f.Length!=28200960)return;
  string[] names={"Siwis","Luc · Mix FR","Marc · Mix FR","Claire · Mix FR","Alpha","Gongitsune","Nezumi","Tebukuro","Kumo"};
  string[] info={"Siwis · FR","Adam 65% + Siwis 35%","Liam 70% + Siwis 30%","Bella 40% + Siwis 60%"};
  for(int i=0;i<names.Length;i++){
   bool fr=i<4;int sid=fr?30+i:37+i-4;
   c.Add(new VoiceProfile{Key=(fr?"FR:":"JP:")+sid,Speaker=sid,Kind=fr?EngineKind.French:EngineKind.Japanese,Name=(fr?"FR · ":"JP · ")+names[i],Gender=i==1||i==2||i==8?"Nam":"Nữ",Description=fr?info[i]:"日本語 · "+names[i],Styles=String.Join("|",VoiceStyles.Names.Skip(1).OrderByDescending(s=>s=="Kể chuyện")),Source="Kokoro · "+(fr?"Français":"日本語")});
  }
  Narration419.Add(c,root);
 }
 static string frFile;
 public static string French(string root){
  lock(gate){
   if(frFile!=null&&File.Exists(frFile))return Path.GetFileName(frFile);
   var dir=Path.Combine(root,"model");byte[] raw=File.ReadAllBytes(Path.Combine(dir,"voices.bin"));
   const int size=130560;if(raw.Length!=54*size*4)throw new Exception("Cần model Kokoro v1.0 54 giọng.");
   float[] data=new float[size*54];Buffer.BlockCopy(raw,0,data,0,raw.Length);
   int[] other={11,15,2};float[] weight={.65f,.7f,.4f};
   for(int j=0;j<3;j++)for(int i=0;i<size;i++)data[(31+j)*size+i]=data[other[j]*size+i]*weight[j]+data[30*size+i]*(1-weight[j]);
   Buffer.BlockCopy(data,0,raw,0,raw.Length);
   string target=Path.Combine(dir,"fr418-"+Guid.NewGuid().ToString("N")+".bin");
   File.WriteAllBytes(target,raw);frFile=target;AppDomain.CurrentDomain.ProcessExit+=(s,e)=>{try{File.Delete(target);}catch{}};
   return Path.GetFileName(target);
  }
 }
 static object tagger;
 static MethodInfo parse;
 static readonly object gate=new object();
 static readonly string[] rows={"アイウエオ","カキクケコ","ガギグゲゴ","サシスセソ","ザジズゼゾ","タチツテト","ダヂヅデド","ナニヌネノ","ハヒフヘホ","バビブベボ","パピプペポ","マミムメモ","ラリルレロ","ヤユヨ","ワヰヱヲ","ァィゥェォ","ャュョ","ンッーヴ"};
 static readonly string[] sounds={"a i u e o","ka ki ku ke ko","ga gi gu ge go","sa ɕi su se so","za ʥi zu ze zo","ta ʨi ʦu te to","da ʥi zu de do","na ni nu ne no","ha hi fu he ho","ba bi bu be bo","pa pi pu pe po","ma mi mu me mo","ra ri ru re ro","ja ju jo","wa i e o","a i u e o","ja ju jo","ɴ ʔ ː vu"};
 const string symbols="aiueokgsztdnhfbpmjrwvɕʥʨʦɴʔːçɲᶀᶃᶄᶆᶈᶉ,.!?";
 static readonly Dictionary<char,string> kana=new Dictionary<char,string>();
 static Intl418(){for(int i=0;i<rows.Length;i++){var words=sounds[i].Split(' ');for(int j=0;j<words.Length;j++)kana[rows[i][j]]=words[j];}}
 static string Read(string root,string text){
  lock(gate){
   if(tagger==null){
    var dir=Path.Combine(root,"source","intl418");
    var type=Assembly.LoadFrom(Path.Combine(dir,"LibNMeCab.dll")).GetType("NMeCab.Specialized.MeCabIpaDicTagger",true);
    tagger=type.GetMethod("Create",new[]{typeof(string),typeof(string[])}).Invoke(null,new object[]{dir,new string[0]});
    parse=type.GetMethod("Parse",new[]{typeof(string)});
   }
   StringBuilder result=new StringBuilder();
   foreach(object node in (IEnumerable)parse.Invoke(tagger,new object[]{text})){
    var t=node.GetType();string word=(string)t.GetProperty("Surface").GetValue(node,null);
    string[] fields=Convert.ToString(t.GetProperty("Feature").GetValue(node,null)).Split(',');
    result.Append(fields.Length>=9&&fields[8]!="*"?fields[8]:word);
   }
   return result.ToString();
  }
 }
 public static string Japanese(string root,string text){
  string input=Read(root,text.Normalize(NormalizationForm.FormKC));var ps=new StringBuilder();
  string[] alphabet="エー ビー シー ディー イー エフ ジー エイチ アイ ジェー ケー エル エム エヌ オー ピー キュー アール エス ティー ユー ブイ ダブリュー エックス ワイ ゼット".Split(' ');
  var expanded=new StringBuilder();
  foreach(char x in input.ToUpperInvariant()){
   if(x>='A'&&x<='Z')expanded.Append(alphabet[x-'A']);
   else if(x>='0'&&x<='9')expanded.Append("ゼロ イチ ニ サン ヨン ゴ ロク ナナ ハチ キュー".Split(' ')[x-'0']);
   else expanded.Append(x>='ぁ'&&x<='ゖ'?(char)(x+96):x);
  }
  input=expanded.ToString();
  for(int i=0;i<input.Length;i++){
   char ch=input[i];string piece;
   if(kana.TryGetValue(ch,out piece)){
    if(i+1<input.Length){
     char y=input[i+1];int j="ャュョ".IndexOf(y);int k="キギシジチニヒビピミリ".IndexOf(ch);
     if(j>=0&&k>=0){piece="ᶄᶃɕʥʨɲçᶀᶈᶆᶉ"[k].ToString()+"auo"[j];i++;}
     else if("ァィゥェォ".IndexOf(y)>=0&&"フヴシジチェテデウツトド".IndexOf(ch)>=0){
      string start=ch=='ウ'?"w":piece.Substring(0,piece.Length-1);piece=start+kana[y];i++;
     }
    }
    ps.Append(piece);
   }else if("。、，,！!？?.".IndexOf(ch)>=0)ps.Append(".,,,!!??."["。、，,！!？?.".IndexOf(ch)]);
   else if(Char.IsLetterOrDigit(ch))throw new Exception("Chưa đọc được “"+ch+"”. Hãy nhập cách đọc bằng kana.");
  }
  if(ps.Length==0)throw new Exception("Không có âm tiết tiếng Nhật.");
  return new String(ps.ToString().Select(x=>(char)(0x4e00+symbols.IndexOf(x))).ToArray());
 }
}
}
