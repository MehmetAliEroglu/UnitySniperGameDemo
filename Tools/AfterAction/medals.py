from pathlib import Path
import subprocess
paths=[
'M31 69V46C31 21 65 21 65 46V69L57 63L48 69L39 63Z M39 45L44 48M57 45L52 48',
'M48 29A19 19 0 1 0 48.1 29M48 23V40M48 56V73M23 48H40M56 48H73M46 48H50',
'M64 34A20 20 0 1 0 68 48M35 46L46 57L70 28',
'M48 24L67 32V45Q67 62 48 71Q29 62 29 45V32ZM42 47L48 53L58 40',
'M24 63L42 36L50 48L57 38L73 63ZM31 32H63L57 26M63 32L57 36',
'M26 48L44 31L61 48L44 65ZM44 48L57 35L70 48L57 61ZM24 48H73',
'M30 57H39L52 68V28L39 39H30ZM59 41L72 54M59 54L72 41',
'M26 40H40M21 48H36M25 56H37M48 29A19 19 0 1 1 40 65M50 24H59M53 44V50L62 41',
'M48 24L54 40L71 41L58 52L62 69L48 60L34 69L38 52L25 41L42 40Z',
'M26 49H38L43 37L50 61L56 45L60 49H70M33 37V31H63V37M33 58V65H63V58',
'M23 48Q48 18 73 48Q48 78 23 48ZM48 39A9 9 0 1 1 47.9 39M48 45V50',
'M23 35L36 44L48 26L60 44L73 35L66 56H30ZM32 64H64M48 43V51']
base=Path(__file__).parent
for i,p in enumerate(paths):
 f=base/'Icons'/f'{i}.svg'
 f.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" viewBox="0 0 96 96"><g fill="none" stroke="#fff" stroke-linejoin="round" stroke-linecap="round"><path stroke-width="3" d="M48 3L86 25V70L48 93L10 70V25Z"/><path stroke-width="1.4" d="M17 35V29L48 11L79 29V35M17 61V67L48 85L79 67V61"/><path stroke-width="3.6" d="{p}"/></g></svg>')
 dest=base.parents[1]/'Assets'/'_Game'/'AfterAction'/'Resources'/'AAR'/f'Medal{i}.png'
 subprocess.run(['inkscape',str(f),'-w','192','-o',str(dest)],check=True)
