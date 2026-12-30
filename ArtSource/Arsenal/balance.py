"""Deterministic, game-only comparison using the committed Armory schema."""
from pathlib import Path
import csv,re,math,json,itertools
D=Path(__file__).resolve().parent
game=D.parents[1]/'Assets/Scripts/Game'
src=(game/'Levels/Armory.cs').read_text()
weapons=[]
for block in re.findall(r'new ArmoryItem\s*\{([^}]+)',src):
 if 'ArmoryCategory.Weapon' not in block:continue
 raw=dict(re.findall(r'(\w+)\s*=\s*(?:"([^"]*)")',block))
 raw.update({k:float(v) for k,v in re.findall(r'(\w+)\s*=\s*([0-9.]+)f?',block)})
 weapons.append(dict(mobility=1,ads=.18,stability=1,windEffect=1,penetration=0)|raw)
assert len(weapons)==len(set(w['id'] for w in weapons))==11
assert max(weapons,key=lambda w:w['damage'])['damage']==310
assert 'SetMaxHealth(180f)' in (game/'World/SurvivalDirector.cs').read_text()
assert 'headshotMultiplier = 2f' in (game/'Weapon/Bullet.cs').read_text()
rows=[]
for w in weapons:
 for full in [False,True]:
  d=w['damage']*(1.1 if full else 1)
  mag=int(w['magazine'])+2*full; delay=w['fireCooldown'];speed=w['muzzleVelocity']
  reload=w['reloadTime']*(.675 if full else 1)
  gap=max(.8+reload,delay)
  cycle=(mag-1)*delay+gap
  def ttk(hp,mult):
   n=math.ceil(hp/(d*mult))-1
   return n//mag*cycle+n%mag*delay
  row=dict(name=w['name'],maxCareer=int(full),cost=w['cost'],damage=d,mag=mag,magDamage=d*mag,
   dps=d/delay,sustained=d*mag/cycle,adsMs=w['ads']*1000,move=w['mobility'],sway=(.7 if full else 1)/w['stability'],
   reload=reload,recoil=w['recoil']*(.85 if full else 1),noise=180*w['noise']*(.6 if full else 1),penetration=w['penetration']+.25*full,
   normal=ttk(100,1),armor=ttk(180,1),armoredHead=ttk(180,2),armorPostPen=ttk(180,.7) if w['penetration']+.25*full else None)
  for m in [50,300,800]:
   flight=m/speed
   row['armorADS'+str(m)]=w['ads']+flight+row['armor']
   row['drift'+str(m)]=.5*4*w['windEffect']*flight**2
  for k,v in row.items():
   if isinstance(v,float): row[k]=round(v,3)
  rows.append(row)
with (D/'Balance.csv').open('w',newline='',encoding='utf-8-sig') as f:
 writer=csv.DictWriter(f,fieldnames=rows[0]);writer.writeheader();writer.writerows(rows)
lines=['# Cephanelik denge testi','',
 'Otomatik doldurmada son atıştan sonra 0,8 sn beklenir. İlk isabet sıfırıncı saniyededir. DPS aralıksız tıklama üst sınırıdır. Sürdürülebilir DPS şarjör döngüsünü içerir. TTK gövdeye, 100 ve 180 can için hesaplandı. Bu hesap ıskalamayı, zamanı yavaşlatmayı ve mermi kamerasını içermez.','',
 '| Silah | DPS | Sürekli | Şarjör hasarı | TTK 100 / 180 sn | ADS ms | Hareket | Tam hasar | Örnek görev |',
 '|---|---:|---:|---:|---:|---:|---:|---:|---:|']
income=500+400+250+300+5*100+2*150+5*round(50*1.5)
for a,b in zip(rows[::2],rows[1::2]):
 lines.append(f"|{a['name']}|{a['dps']:.1f}|{a['sustained']:.1f}|{a['magDamage']:.0f}|{a['normal']} / {a['armor']}|{a['adsMs']:.0f}|{a['move']}|{b['damage']:.1f}|{math.ceil(a['cost']/income)}|")
lines+=['',f'Örnek kazanç {income} kredi. Başarılı, alarmsız, %80+ isabetli, tek bonuslu, 100 m mesafede beş normal düşman ve iki kafa isabetli görev varsayımıdır. Meydan okumalar ve önceki alışverişler hariçtir. ECLIPSE ayrıca 35.000 XP ve tüm hikâye yıldız kayıtlarında en az bir yıldız ister.',
'','## Yorum','',
 'VIPER kısa takip atışlarında güçlü. Her atış sapmayı 0,41 derece artırır ve saniyede 0,69 derece azalır. Eski DMR bu cezayı almaz ve 3.000 kredi daha ucuzdur. PHANTOM normal algı yarıçapını 29,7 metreye indirir. Arbalet 10,8 metreyle avantajını korur.',
 'RAVEN en hızlı ADS değerini ve en yüksek hareket hızını alır. GLACIER daha dengeli ama Kartal daha hızlı nişan alır, daha hızlı doldurur ve daha ucuzdur. GLACIER zırhlı hedefi tam ustalıkta tek vuruşla düşürür.',
 'ECLIPSE 800 m uçuşunu yaklaşık 0,84 saniyede tamamlar. BEHEMOTH tek vuruş ve delme gücünde, Titan ise BEHEMOTH karşısında şarjör ve sürekli hasarda öndedir. M40 başlangıçta ücretsizdir.',
 '','Balance.csv her silahı iki kez gösterir. maxCareer=1 tam ustalığı, ilgili yetenekleri ve geniş şarjörü içerir. Dürbün salınımı çarpandır. armorADS sütunları başlangıçtan vuruşa ADS ve doğrusal uçuş süresini ekler. drift sütunları 4 m/s çapraz oyun rüzgârında sapma tahminidir. Mesafeye bağlı doğrudan hasar kaybı yoktur. Oyuncu testi ve Play Mode ölçümü gereklidir.']
(D/'Balance.md').write_text('\n'.join(lines)+'\n')
print('\n'.join(lines[6:17]))
