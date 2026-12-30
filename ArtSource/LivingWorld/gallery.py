"""Offline inspection sheet. Provide the output directory containing Views/."""
import base64,sys
from pathlib import Path
folder=Path(sys.argv[1])
views=sorted((folder/'Views').glob('*.jpg'))
assert len(views)==10
titles=['Havza planı','Orman tabanı','Kasaba meydanı','Taş köprü','Dağ geçidi','Çiftlik evi','Yağmur cephesi','Gün batımı','Gece nöbeti','Dürbünden görünüm']
images=''.join(f'<figure><img alt="{t}" src="data:image/jpeg;base64,{base64.b64encode(p.read_bytes()).decode()}"><figcaption>{i+1:02} &nbsp; / &nbsp; {t}</figcaption></figure>' for i,(p,t) in enumerate(zip(views,titles)))
page='''<!doctype html><html lang=tr><meta charset=utf-8><meta name=viewport content="width=device-width,initial-scale=1"><title>Living World • 482951</title>
<style>
*{box-sizing:border-box}body{margin:auto;background:#141916;color:#faf0d9;font:16px/1.52 system-ui;max-width:1140px;padding:4vw}
header{display:flex;align-items:center;justify-content:space-between;border-bottom:1px solid #485045;padding-bottom:16px;letter-spacing:.14em;font:bold 12px monospace;color:#eab374}
h1{font:normal clamp(2.4rem,6vw,5rem) Georgia;margin:.6em 0 .24em}p{color:#bec7ba;margin:0 0 20px}code{overflow-wrap:anywhere;color:#eab374;font-size:.87em}figure{margin:0;display:none}img{display:block;width:100%}figcaption{padding-top:16px;font-weight:600}section{display:flex;gap:8px;flex-wrap:wrap;margin:20px 0}
button{cursor:pointer;border:1px solid #61695e;background:#232d25;color:inherit;font-weight:bold;min-height:42px;padding:0 14px}
button:hover,button[aria-current=true]{color:#141916;background:#eab374}
footer{border-top:1px solid #485045;padding-top:15px;color:#b8bfb6;font-size:14px}a{color:inherit} @media(max-width:650px){header{font-size:10px}button{flex:1}main{margin-inline:-4vw}figcaption{padding-left:4vw}}
</style><header><span>PROCEDURAL OPERATIONS</span><span>V2 / 01 KM²</span></header>
<h1>Sonbahar vadisi</h1><p>Blender 4.3.2 · Cycles &nbsp; / &nbsp; 10 kare<br><code>OP-V2-482951-AQEFBAYFBQUAAQEIBQIA-B9123B5D</code></p>
<main>'''+images+'''</main><section></section>
<footer>Soldan sağa kaydırabilir veya ok tuşlarını kullanabilirsin. Geometri ve yerleşimler C# referans dünyasından alındı. Blender ışığı, hava efektleri ve yüzey gölgelendirmesi Unity URP'den farklıdır. Bunlar oyun içi ekran görüntüleri değildir.</footer>
<script>
let idx=0,start=0;const frames=[...document.querySelectorAll('figure')],m=document.querySelector('main'),bar=document.querySelector('section');
function show(n){idx=(10+n)%10;frames.forEach((f,i)=>{f.style.display=i===idx?'block':'none';bar.children[i].setAttribute('aria-current',i===idx)})}
frames.forEach((f,i)=>{let b=document.createElement('button');b.textContent=String(i+1).padStart(2,'0');b.title=f.innerText;b.onclick=()=>show(i);bar.append(b)});show(0);
onkeydown=e=>{if(e.key==='ArrowRight')show(idx+1);if(e.key==='ArrowLeft')show(idx-1)};
m.ontouchstart=e=>start=e.touches[0].clientX;
m.ontouchend=e=>{let d=e.changedTouches[0].clientX-start;if(Math.abs(d)>44)show(idx-Math.sign(d))}
</script></html>'''
(folder/'Galeri.html').write_text(page)
