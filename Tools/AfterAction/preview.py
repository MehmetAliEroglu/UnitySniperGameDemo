import json,base64,re,sys
from pathlib import Path
folder=Path(__file__).parent
out=Path(sys.argv[1])
code=(folder.parents[1]/'Assets/_Game/AfterAction/Core/Report.cs').read_text()
awards=re.findall('new Awards\\("([^"]+)", "([^"]+)"',code)
assert len(awards)==12
medals=[[a,d,'data:image/svg+xml;base64,'+base64.b64encode((folder/'Icons'/f'{i}.svg').read_bytes()).decode()]for i,(a,d)in enumerate(awards)]
pic='data:image/png;base64,'+base64.b64encode(Path(sys.argv[2]).read_bytes()).decode()
ground=(out/'Operations/Operasyonlar.html').read_text().split('"biomeImage":"')[1].split('"')[0]
(out/'AAR/Rapor.html').write_text((folder/'Demo.html').read_text().replace('/*MEDALS*/',json.dumps(medals)).replace('PANORAMA',pic).replace('GROUND',ground))
