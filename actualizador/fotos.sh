#!/bin/bash
# Fotos de la ventana en tres situaciones. Uso: fotos.sh <carpeta con p30 y v31>
cd "$(dirname "$0")"; L="$1"; rm -f "$L"/foto*.png; cp sale/MegaWorld.exe sale/web/MegaWorld.exe; (cd sale/web && exec python -m http.server 8765 --bind localhost >/dev/null 2>&1) & H=$!; sleep 1
for k in p30 v31 nada; do timeout 20 sale/MegaWorld.exe --lista http://localhost:8765/lista.json --carpeta "$L/$k" --foto "$L/foto-$k.png"; echo "$k $?"; done; kill $H
python -X utf8 -c "
from PIL import Image; import sys; L=sys.argv[1]; im=[Image.open(f'{L}/foto-{k}.png') for k in('p30','v31','nada')]; w,h=im[0].size; o=Image.new('RGB',(w*3+20,h),'white'); [o.paste(i,(k*(w+10),0)) for k,i in enumerate(im)]; o.save(L+'/fotos.png'); print(o.size)" "$L"
