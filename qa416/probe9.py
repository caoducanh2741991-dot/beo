import subprocess as sp,json,sys
sys.stdout.reconfigure(encoding='utf8')
def get(url):return json.loads(sp.check_output(['curl.exe','-fsSL',url]))
for url in ['https://api.github.com/repos/k2-fsa/sherpa-onnx/releases/tags/tts-models','https://api.github.com/repos/VOICEVOX/voicevox_engine/releases/latest']:
 for x in get(url)['assets']:
  if 'fr_FR' in x['name'] or 'windows' in x['name'].lower() and 'cpu' in x['name'].lower():print('ASSET',x['browser_download_url'],x['size'],x.get('digest'))
for u in ['https://huggingface.co/rhasspy/piper-voices/resolve/main/fr/fr_FR/mls/medium/fr_FR-mls-medium.onnx.json','https://raw.githubusercontent.com/VOICEVOX/voicevox_engine/master/resources/character_info/README.md']:
 try:print('CONFIG',str(get(u).get('speaker_id_map'))[:2500])
 except:pass
