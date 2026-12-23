# 仅读取模型头部元数据，把模型、动作和资源统计写入离线目录模板。
"""Read only the GLB JSON headers. Regenerate the offline inventory without copying any meshes."""
import csv
import json
import re
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT.parent / 'BlueArchiveModel'
OUT = ROOT / 'Previews'
# Search aliases, not authoritative translations. Exact filenames always remain visible.
ALIASES = dict(pair.split(':', 1) for pair in """
Airi:爱莉 Akane:朱音 Akari:明里 Arisu:爱丽丝 Aru:阿露 Asuna:明日奈 Atsuko:亚津子 Ayane:绫音
Azusa:梓 Cherino:切里诺 Chiaki:千秋 Chinatsu:千夏 Eimi:英美 Erika:绘里香 Fubuki:吹雪
Hare:晴 Haruka:遥香 Haruna:晴奈 Hasumi:莲见 Hibiki:响 Hifumi:日富美 Hina:日奈 Hinata:日向 Hiyori:日和
Hoshino:星野 Ichika:一花 Iori:伊织 Izumi:泉 Izuna:泉奈 Junko:淳子 Kaede:枫 Kaho:果穗 Kanna:康娜
Karin:花凛 Kayoko:佳代子 Kei:凯伊 Kirino:桐乃 Kisaki:妃咲 Koharu:小春 Kokona:心奈 Kotama:小玉
Kotori:小鸟 Koyuki:小雪 Kurumi:胡桃 Maki:真纪 Mari:玛丽 Mashiro:真白 Michiru:满 Midori:绿
Mika:未花 Mimori:三森 Mina:南 Mine:美祢 Misaki:美咲 Miyako:宫子 Miyu:美游 Moe:萌绘 Momiji:红叶
Momoi:桃井 Mutsuki:睦月 Nagisa:渚 Nagusa:名草 Natsu:夏 Neru:尼禄 Nonomi:野宫 Nozomi:望 Otogi:音葵
Pina:菲娜 Rabu:拉布 Reijo:丽情 Reisa:玲纱 Rio:莉音 Saki:咲 Sakurako:樱子 Saori:纱织 Satsuki:皋月
Saya:纱绫 Seia:圣娅 Sena:濑名 Serika:芹香 Serina:芹娜 Shiroko:白子 Shiroko＊Terror:白子＊恐怖
Shizuko:静子 Shun:瞬 Takane:高岭 Tsukuyo:月咏 Tsurugi:鹤城 Ui:忧 Utaha:咏叶 Wakamo:若藻
Yukari:紫 Yuuka:优香 Yuzu:柚子
""".split())
ALIASES.update({'Hatsune Miku':'初音未来','Shokuhou Misaki':'食蜂操祈','Saten Ruiko':'佐天泪子',
                'Material Development Club Member':'素材开发部成员'})
VARIANTS = {'Battle':'临战','Swimsuit':'泳装','Cut-in':'特写','Carrier':'载具','Carrier 2':'载具 2',
            'Dress':'礼服','Band':'乐队','Hot Spring':'温泉','Cheerleader':'应援团','Sportswear':'运动服',
            'New Year':'新年','School Uniform':'校服','Camping':'露营','Scenario 1':'剧情 1','Prototype':'原型',
            'Pajama':'睡衣','Idol':'偶像','Guide':'导游','Magical':'魔法','Special':'特殊','Cafe':'咖啡厅',
            'Casual':'便服','Christmas':'圣诞','Riding':'骑行','Kid':'幼年'}
CORE = ['Normal_Idle','Move_Ing','Normal_Attack_Ing']
PILOT = CORE + ['Normal_Attack_Start','Normal_Attack_End','Victory_Start','Victory_End','Vital_Death']

def inspect(path):
    with path.open('rb') as stream:
        magic, version, size, length, kind = struct.unpack('<4sIII4s', stream.read(20))
        if (magic,version,size,kind) != (b'glTF',2,path.stat().st_size,b'JSON'):
            raise ValueError(path)
        data = json.loads(stream.read(length))
    base = path.stem.partition(' (')[0]
    variants = re.findall(r'\(([^()]*)\)',path.stem)
    clips = [a['name'] for a in data.get('animations',[])]
    bones = set(b for skin in data.get('skins',[]) for b in skin['joints'])
    return dict(file=path.name, base=base, name=ALIASES.get(base,base),
                version=' · '.join(VARIANTS.get(v,v) for v in variants) or '默认',
                size=round(size/1048576,2), meshes=len(data.get('meshes',[])),
                bones=len(bones), images=len(data.get('images',[])), count=len(clips),
                core=all(x in clips for x in CORE), pilot=all(x in clips for x in PILOT),
                muzzle=any(n.get('name')=='fire_01' for n in data['nodes']), clips=clips)

rows = [inspect(p) for p in sorted(SOURCE.glob('*.glb'),key=lambda p:(p.stem.partition(' (')[0].lower(),p.stem))]
if not rows:
    raise SystemExit('No GLB files in '+str(SOURCE))
OUT.mkdir(exist_ok=True)
with (OUT/'BlueArchiveModel.csv').open('w',encoding='utf-8-sig',newline='') as stream:
    w=csv.writer(stream)
    w.writerow(['文件名','角色分组','检索名','版本','大小 MiB','网格','关节','图片','动画数','待机移动攻击','主角八段同名动作','fire_01','动画清单'])
    for r in rows:
        w.writerow([*list(r.values())[:9], *['有' if r[k] else '无' for k in ('core','pilot','muzzle')], ' | '.join(r['clips'])])
template = Path(__file__).with_name('model_catalog.html').read_text(encoding='utf-8')
(OUT/'BlueArchiveModel.html').write_text(template.replace('__DATA__',json.dumps(rows,ensure_ascii=False).replace('<',r'\u003c')),encoding='utf-8')
print('files',len(rows),'groups',len({r['base'] for r in rows}),'clips',sum(r['count'] for r in rows))
for key in ('core','pilot','muzzle','count'):
    print(key,sum(bool(r[key]) for r in rows))

