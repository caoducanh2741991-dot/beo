import subprocess as sp
for file in ['csrc/offline-tts-kokoro-impl.h','c-api/c-api.h','csrc/offline-tts-kokoro-model-config.cc','csrc/offline-tts-kokoro-model.cc']:
 s=sp.check_output(['curl.exe','-fsSL','https://raw.githubusercontent.com/k2-fsa/sherpa-onnx/v1.13.8/sherpa-onnx/'+file]).decode()
 if file=='c-api/c-api.h':
  i=s.index('typedef struct SherpaOnnxOfflineTtsKokoroModelConfig')
  print(s[i:i+900])
 else:
  for i,x in enumerate(s.splitlines()):
   if any(k in x.lower() for k in ['lang','lexicon','espeak','phonem','frontend']):print(i,ascii(x))
