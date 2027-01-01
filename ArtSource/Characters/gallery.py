"""Single-file mobile contact book. No external assets, telemetry or scripts."""
from config import *
from base64 import b64encode
from subprocess import check_output
import sys
base=D/'Previews'
def src(file):
 p=base/file
 kind='video/mp4' if file.endswith('.mp4') else 'image/jpeg'
 data=check_output(['convert',str(p),'-resize','1050x1300>','-quality','86','jpg:-']) if p.suffix=='.png' else p.read_bytes()
 return 'data:'+kind+';base64,'+b64encode(data).decode()
def still(label,file):
 return '<figure><img loading="lazy" alt="'+label+'" src="'+src(file)+'"><figcaption>'+label+'</figcaption></figure>'
html="""<!doctype html><html lang="tr"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Kuzgun • Karakter arşivi</title>
<style>body{margin:auto;max-width:920px;background:#0c141b;color:#f4f1eb;font:16px/1.5 system-ui;padding:18px}h1{letter-spacing:.14em;margin:0;font-size:clamp(40px,8vw,75px)}p,figcaption{color:#b8c6ca}h2{font-size:23px;margin:2em 0 10px}small{color:#ddb776;letter-spacing:.2em}img,video{display:block;width:100%;height:auto}figure{margin:0 0 18px}figcaption{padding:8px 0;font-size:14px}.pair{display:grid;grid-template-columns:1fr 1fr;gap:8px}summary{padding:14px 0;color:#e5c287;cursor:pointer}details{border-top:1px solid #344046}a{color:#e5c287}header{margin:2em 0}footer{padding:40px 0}</style>
<header id="top"><small>UNITY SNIPER GAME DEMO</small><h1>KUZGUN</h1>7 sınıf &nbsp; / &nbsp; 3 nişancı &nbsp; / &nbsp; 8 çevre
<p>Blender 4.3.2 ve Cycles ile alınan model renderları. Karşılaştırmalarda aynı kamera, dünya ölçeği ve ışık kullanıldı. Unity içi görüntü ve performans ölçümü içermez.</p>
<a href="#rifles">Nişancılar</a> · <a href="#reels">Hareket</a> · <a href="#portraits">Yakın planlar</a> · <a href="#test">FBX testi</a></header>"""
html+=still('Ortak iskelet üzerindeki dokuz donanım','Division.jpg')
html+=still('Soldier_Male (Quaternius, CC0) ve Kuzgun. İkisi de yaklaşık 1,80 m boyunda.','Evolution.jpg')
html+='<h2 id="rifles">Nişancı birliği</h2>'
for file,title in [('Patrol','Standart piyade ve nişancı'),('Vanguard','Elit piyade ve nişancı'),('Marksmen','Üç farklı kapüşon ve kamuflaj yoğunluğu'),('Hood','Yüz boyası, maske ve yıpranmış kumaş uçları'),('Fibres','Omuz örgüsü ve sırt donanımı'),('Biomes','Haritaya özgü renk atlasları ve ağ, yaprak, halka, şerit geometrileri')]:
 html+=still(title,file+'.jpg')
html+='<h2 id="reels">Hareket çalışmaları</h2>'
for k,n in [('Rifleman','Yürüme, koşu, çömelme ve kalkış'),('Sniper','Yürüme, nişan ve şarjör hareketi')]:
 html+='<figure><video controls playsinline muted loop preload="metadata" src="'+src(k+'.mp4')+'"></video><figcaption>'+n+' · Blender, 12 kare/sn</figcaption></figure>'
html+='<h2 id="portraits">Donanımları aç</h2>'
for k in NAMES:
 html+='<details><summary>'+k+'</summary>'+still('Perspektif',k+'_Perspective.png')+'<div class="pair">'
 for f,l in [('Face','Portre'),('Gear','Donanım'),('Front','Ön'),('Rear','Arka'),('Side','Yan'),('Wire','Tel kafes'),('T','T pozu'),('Prone','Yüzüstü'),('Walk','Yürüme'),('Run','Koşu'),('Crouch','Çömelme')]:
  if (base/(k+'_'+f+'.png')).is_file():html+=still(l,k+'_'+f+'.png')
 html+='</div></details>'
html+='<h2 id="test">FBX geri okuma testi</h2>'
html+=still('Master Sniper ve SniperAim klibi. Blender kamerası 100 m uzakta, dürbün çizgileri sahne geometrisi.','MasterSniper_Scope.png')
html+=still('LOD0–3 üçgen sayıları. Bölgesel ek parçalar hariç.','Levels.jpg')
html+='<footer><a href="#top">Başa dön</a></footer></html>'
Path(sys.argv[1]).write_text(html)
