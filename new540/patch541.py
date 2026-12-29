from pathlib import Path
import shutil
for name in ['App.cs','Updater.cs','BeoBrand.cs','DubbingUi53.cs','Dubbing53.cs','BUILD_APP_530.cmd']:
 p=Path('source')/name
 s=p.read_text(encoding='utf-8').replace('5.3.9.1','5.4.1.0').replace('5.3.9','5.4.1').replace('BuildAuto536();BuildBeoNavigation();','BuildAuto536();Build540();BuildBeoNavigation();')
 if name.endswith('.cmd'):s=s.replace(' DubbingUi53.cs',' DubbingUi53.cs Auto540.cs Live541.cs')
 p.write_text(s,encoding='utf-8')
shutil.copy('new540/Auto540.cs','source/Auto540.cs')

shutil.copy('new540/Live541.cs','source/Live541.cs')
