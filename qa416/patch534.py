from pathlib import Path
for n in ['App','BeoBrand','Updater','DubbingUi53','Dubbing53']:
 p=Path('source')/(n+'.cs')
 s=p.read_text(encoding='utf8').replace('5.3.3','5.3.4')
 if n=='Dubbing53':s=s.replace('public string PrepareKey="";','public string PrepareKey="",Region="";public int MaskStyle=0;')
 if n=='DubbingUi53':
  s=s.replace(' ComboBox band533=new ComboBox();',''' ComboBox band533=new ComboBox(),style534=new ComboBox();
 bool loading534;
 void ShowRegion534(){
  loading534=true;
  try{
   bool saved=dubEditing53!=null&&!Preview534.Decode(dubEditing53.Region).IsEmpty;
   if(saved){band533.SelectedIndex=5;mask533.Checked=true;style534.SelectedIndex=dubEditing53.MaskStyle;}
   else if(band533.SelectedIndex==5){band533.SelectedIndex=0;mask533.Checked=false;style534.SelectedIndex=0;}
  }finally{loading534=false;}
 }
 void Pick534(){
  if(busy)return;
  var j=dubEditing53;
  if(j==null){MessageBox.Show(this,"Chọn một video trước.");return;}
  if(!Dubbing53.Ready(dubHome53)){MessageBox.Show(this,"Cài bộ lồng tiếng để xem trước.");return;}
  using(var f=new Preview534(Dubbing53.Python(dubHome53),DubScript53("preview534.py"),j.Input,j.Region,style534.SelectedIndex)){
   if(f.ShowDialog(this)!=DialogResult.OK)return;
   j.Region=f.Value;j.MaskStyle=f.StyleIndex;
   if(j.State=="Xong")j.State="Chờ";
   ShowRegion534();SaveDub53();dubStatus53.Text="Đã lưu vùng che cho "+Path.GetFileName(j.Input);
  }
 }
 void Reset534(){
  if(loading534||dubEditing53==null||busy)return;
  if(!mask533.Checked||band533.SelectedIndex!=5){
   dubEditing53.Region="";
   if(band533.SelectedIndex==5)band533.SelectedIndex=0;
  }
  dubEditing53.MaskStyle=style534.SelectedIndex;SaveDub53();
 }''')
  s=s.replace('"Trên · 3–18%"}','"Trên · 3–18%","Vùng đã kéo"}')
  s=s.replace('dubOptions53.Controls.Add(band533);','''dubOptions53.Controls.Add(band533);
  style534.Width=148;style534.DropDownStyle=ComboBoxStyle.DropDownList;style534.Items.AddRange(Preview534.Styles);style534.SelectedIndex=0;
  dubOptions53.Controls.Add(style534);
  mask533.CheckedChanged+=(s,e)=>Reset534();
  style534.SelectionChangeCommitted+=(s,e)=>Reset534();
  band533.SelectionChangeCommitted+=(s,e)=>{if(band533.SelectedIndex==5){Pick534();if(dubEditing53==null||String.IsNullOrEmpty(dubEditing53.Region))band533.SelectedIndex=0;}else Reset534();};
  title.Controls.Add(Btn("Xem trước và chọn vùng",(s,e)=>Pick534(),true));''')
  s=s.replace('dubEditing53=row>=0&&row<dubQueue53.Count?dubQueue53[row]:null;','dubEditing53=row>=0&&row<dubQueue53.Count?dubQueue53[row]:null;ShowRegion534();')
  s=s.replace('new XAttribute("key",j.PrepareKey)','new XAttribute("region534",j.Region),new XAttribute("style534",j.MaskStyle),new XAttribute("key",j.PrepareKey)')
  s=s.replace('if(j.State=="Đang chạy")','''j.Region=StateFiles.S(row,"region534")??"";int sty;if(Int32.TryParse(StateFiles.S(row,"style534"),out sty)&&sty>=0&&sty<4)j.MaskStyle=sty;if(Preview534.Decode(j.Region).IsEmpty)j.Region="";if(j.State=="Đang chạy")''')
  s=s.replace('  string visual=(burn533.Checked?" --burn":"")+(mask533.Checked?" --mask "+new[]{"auto","bottom","lower","middle","top"}[band533.SelectedIndex]:"");','''  string burnFlag=burn533.Checked?" --burn":"";
  string normalMask=mask533.Checked&&band533.SelectedIndex<5?" --mask "+new[]{"auto","bottom","lower","middle","top"}[band533.SelectedIndex]+" --style "+style534.SelectedIndex:"";''')
  s=s.replace('     await DubWorker53("dubbing_worker.py","mux"', '''     string visual=burnFlag+(Preview534.Decode(j.Region).IsEmpty?normalMask:" --mask custom --rect "+Preview534.Decode(j.Region).X.ToString("0.0000",CultureInfo.InvariantCulture)+" --style "+j.MaskStyle);
     await DubWorker53("dubbing_worker.py","mux"''').replace('Preview534.Decode(j.Region).X.ToString("0.0000",CultureInfo.InvariantCulture)','KokoroEngine.Q(j.Region)')
  assert 'string visual=burnFlag' in s and 'j.Region=StateFiles' in s
  s+='\n'+Path('Preview534.cs').read_text(encoding='utf8')
 p.write_text(s,encoding='utf8')
