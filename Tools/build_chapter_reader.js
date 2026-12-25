// node Tools/build_chapter_reader.js [club-sheet.png] [yuuka-sheet.png]
// Reuse the embedded sheet for script revisions. Write a portable, offline reading copy.
const fs = require('fs');
const path = require('path');
const assert = require('assert');
const root = path.resolve(__dirname, '..');
const out = path.join(root, 'Previews', 'Chapter01.html');
const script = fs.readFileSync(path.join(root, 'Docs', 'ALISGame', '04-第一章剧本.md'), 'utf8');
const cast = ['爱丽丝', '桃井', '绿', '柚子','优香'];
const faces = ['平','笑','惊','忧'];
const areas = ['游戏开发部','教学楼屋顶','晴空训练场','物资仓库','空中连廊','维修站','安保中枢','中央广场','挑战房'];
const scenes = [];
for (const line of script.split(/\r?\n/)) {
  if (line.startsWith('### ')) {
    const [id, area, title] = line.slice(4).split('｜');
    assert(id && areas.includes(area) && title && !scenes.some(s => s.id === id), line);
    scenes.push({id,area,title,areaIndex:areas.indexOf(area),lines:[]});
    continue;
  }
  if (!line.trim() || !scenes.length) continue;
  const s = scenes[scenes.length-1];
  if (line.startsWith('场记　')) { assert(!s.note); s.note=line.slice(3); continue; }
  if (line.startsWith('交还操作　')) { assert(!s.action); s.action=line.slice(5); continue; }
  const m = line.match(/^\*\*(.+?)·(.)\*\*　(.+)$/);
  const portraitName = m && (m[1] === '大魔王优香' ? '优香' : m[1]);
  assert(m && cast.includes(portraitName) && faces.includes(m[2]) && !s.action, line);
  s.lines.push({name:m[1],row:cast.indexOf(portraitName),col:faces.indexOf(m[2]),text:m[3]});
}
assert.deepStrictEqual(scenes.map(s => [s.id,s.area,s.lines.length]), [['01','游戏开发部',4],['02','安保中枢',4]]);
for (const s of scenes) assert(s.lines.length && s.note && s.action, s.title);
const file64 = file => fs.readFileSync(file).toString('base64');
const previous = fs.existsSync(out) ? fs.readFileSync(out,'utf8') : '';
function sheet(arg,key) {
  if (arg) return file64(arg);
  const saved = previous.split('--'+key+':url(data:image/png;base64,')[1];
  assert(saved,'Missing portrait sheet: '+key);
  return saved.split(')')[0];
}
const portrait = sheet(process.argv[2],'sheet');
const yuuka = sheet(process.argv[3],'yuuka');
const picture = name => file64(path.join(root,'Previews',name));
const markup = `<!doctype html>
<html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>勇者的第二种打法 · 第一章剧本试读</title>
<style>
*{box-sizing:border-box}
body{margin:0;color:#183856;background:linear-gradient(145deg,#ecf8ff,#d7ebfa 63%,#e9f8fb);min-height:100vh;font:16px/1.6 "Microsoft YaHei UI","PingFang SC",sans-serif}
main{max-width:1080px;padding:clamp(10px,3vw,34px);margin:auto}
header,nav,.tools,.by,.at,.spread{display:flex;align-items:center;gap:10px;flex-wrap:wrap}
header,nav,.spread{justify-content:space-between}
header{margin-bottom:16px}
small,.muted{color:#49657f;font-size:13px}
h1{font-size:clamp(21px,3.3vw,31px);margin:0;line-height:1.45;letter-spacing:.04em}
select,button{cursor:pointer;font:inherit;font-size:14px;color:inherit;min-height:40px;padding:7px 14px;background:#fff;border:1px solid #abc8db;border-radius:7px;max-width:100%}
select{min-width:min(100%,270px);text-overflow:ellipsis}
button:focus-visible,select:focus-visible{outline:3px solid #1496c0;outline-offset:2px}
button:hover{background:#eefaff}
button:disabled{cursor:default;opacity:.45}
#frame{position:relative;isolation:isolate;overflow:hidden;border-radius:14px;background:#164265;color:white;min-height:clamp(355px,51vw,556px);display:flex;flex-direction:column;box-shadow:0 13px 36px #093f6826}
#area{position:absolute;inset:0;z-index:-2;display:grid;place-items:center;overflow:hidden;background:#aadfff}
#scene{position:absolute;width:max(100%,calc(100cqh * 16/9));aspect-ratio:16/9;background-size:200.833333% 404.444444%;background-image:url(data:image/png;base64,${picture('Chapter-Areas.png')})}
#area{container-type:size}
#scene.side{background:url(data:image/png;base64,${picture('Trial-v0.3.png')}) center/cover}
#scene.boss{background:url(data:image/png;base64,${picture('Yuuka-Boss.png')}) center/cover;width:100%;top:0}
#frame.boss .space{min-height:clamp(180px,33vw,370px)}
#badge{position:absolute;left:6%;top:21%;width:42%;font-weight:bold;background:#13254d;color:white;line-height:1.45;text-align:center;padding:2% 1%;font-size:clamp(15px,3vw,32px);border:3px solid #fbda66;border-radius:8px;white-space:pre-line}
#frame.with-note #badge{display:none}
#frame.boss #note{position:relative;z-index:1}
#face.yuuka{--yuuka:url(data:image/png;base64,${yuuka});background-image:var(--yuuka);background-size:200% 200%}
#face.demon{box-shadow:0 0 0 4px #fbda66}
#frame:before{position:absolute;inset:0;z-index:-1;content:"";background:linear-gradient(180deg,#091f3da1,transparent 35%,#0a2b4950 65%,#071c34ed)}
.spread{padding:18px}
#location{background:#102e4beb;padding:6px 18px;border-left:5px solid #60e6ff;font-weight:600;border-radius:4px}
#state{background:#153959dc;border-radius:24px;padding:5px 13px;color:#dbfaff;font-size:13px}
#note{margin:0 18px;padding:11px 16px;max-width:620px;border-radius:7px;background:#0b263fe8;color:#f2faff;font-size:14px}
.space{flex:1;min-height:62px}
#dialogue{--sheet:url(data:image/png;base64,${portrait});display:flex;align-items:flex-start;gap:clamp(12px,2.2vw,23px);width:100%;background:linear-gradient(105deg,#0b2343f7,#143457f5);padding:clamp(16px,3.5vw,35px);border:0;border-top:2px solid #6adcfb;border-radius:0;min-height:190px;text-align:left;color:white}
#dialogue:focus-visible{outline-offset:-4px}
#face{width:clamp(95px,16vw,156px);flex-shrink:0;aspect-ratio:1;background:var(--sheet) no-repeat;background-size:400% 400%;border-radius:14px;box-shadow:0 0 0 3px #ecf9ff}
#details{flex:1;min-width:0}
#name{font-size:clamp(19px,2.65vw,25px);font-weight:bold}
#caption{font-size:13px;color:#b6d7ed}
#counter{font:13px system-ui;color:#caeaff;margin-left:auto;white-space:nowrap}
.by{border-bottom:1px solid #77c8e676;padding-bottom:6px;margin-bottom:10px}
#text{font-size:clamp(17px,2.15vw,22px);line-height:1.75;letter-spacing:.015em;overflow-wrap:anywhere}
#dialogue.interlude #text{font-size:16px;color:#e5f8ff}
#dialogue.interlude #name{color:#86efff}
#next{background:#123d66;color:white;border-color:#123d66;min-width:110px}
nav{margin:16px 0}
#log{width:min(620px,95%);max-height:80vh;border:0;padding:20px;color:inherit;border-radius:14px}
#log::backdrop{background:#081a31b8}
#log div{padding:9px 0;border-bottom:1px solid #daeaf4}
#log div:last-child{border:none}
#log b{color:#19618d;margin-right:12px}
#guide{font-size:13px;color:#48647a}
#marks{height:4px;background:#406583}
#progress{background:#64e4ed;height:100%}
[hidden]{display:none!important}
@media(max-width:610px){header>select{width:100%}.spread{padding:12px}#location{font-size:13px;padding:6px 8px}#face{width:77px}#caption{display:none}#dialogue{padding:16px 13px;min-height:220px}#note{margin:0 12px;font-size:13px}#state{font-size:11px}#frame{min-height:425px}nav{gap:8px}.tools{gap:6px}button{padding:7px 10px}#next{min-width:76px}}
</style>
<main>
<header><section><small>晴空之下的勇者　 /　第一章剧本试读</small><h1>勇者的第二种打法</h1></section><select id="jump" aria-label="选择场次"></select></header>
<article id="frame">
<div id="area"><div id="scene"></div></div>
<div class="spread"><span id="location"></span><span id="state"></span></div>
<div id="note" hidden></div><div id="badge" hidden></div><div class="space"></div>
<button type="button" id="dialogue" aria-label="继续阅读">
<span id="face" role="img"></span>
<span id="details" aria-live="polite"><span class="by"><span id="name"></span><span id="caption"></span><span id="counter"></span></span><span id="text"></span></span>
</button>
<div id="marks"><div id="progress"></div></div>
</article>
<nav><div class="tools"><button id="prev">上一句</button><button id="history">记录</button><button id="notes" aria-pressed="false">场记</button></div><div class="tools"><button id="skip">跳至操作</button><button id="next">下一句</button></div></nav>
<div id="guide">点击对话框、空格或回车翻页，方向键回看。第 17–19 场使用模型预渲染图，其余背景沿用场景截图。操作页说明关卡设计。</div>
<dialog id="log"><button id="close">关闭记录</button><section id="lines"></section></dialog>
</main>
<script>
const scenes=${JSON.stringify(scenes).replace(/</g,'\\u003c')};
const el=id=>document.getElementById(id);
const jump=el('jump');
scenes.forEach((s,i)=>jump.add(new Option(s.id+'  ·  '+s.title,i)));
let part=0,line=0,notes=false;
function draw(){
 const s=scenes[part],row=s.lines[line],task=!row;
 jump.selectedIndex=part;
 el('location').textContent=s.id+'　'+s.area;
 el('state').textContent=task?'交还操作':'Ⅱ　剧情暂停';
 const area=el('scene');
 const boss=s.areaIndex===6;
 area.className=boss?'boss':s.areaIndex===8?'side':'';
 el('frame').classList.toggle('boss',boss);
 el('frame').classList.toggle('with-note',notes);
 const badge=el('badge');
 badge.hidden=!boss||task;
 badge.textContent='大魔王　早濑优香';
 area.style.backgroundPosition=boss||s.areaIndex===8?'center':((s.areaIndex%2)*100)+'% '+(Math.floor(s.areaIndex/2)*100/3)+'%';
 el('note').hidden=!notes;
 el('note').textContent=s.note;
 el('notes').setAttribute('aria-pressed',String(notes));
 el('notes').textContent=notes?'隐藏场记':'场记';
 el('dialogue').classList.toggle('interlude',task);
 el('name').textContent=task?'交还操作':row.name;
 const local=s.id==='01';
 const demon=!task&&row.name==='大魔王优香';
 el('caption').textContent=task?'演出与引导':demon?'魔王城  /  预设台词':row.name==='优香'?(boss?'安保中枢  /  魔王':'研讨会  /  会计'):(local||row.row===0?'游戏开发部':'游戏开发部  /  通讯');
 el('face').hidden=task;
 if(row){
   el('face').setAttribute('aria-label',row.name+' · '+['平静','笑','惊讶','担忧'][row.col]);
   el('face').classList.toggle('yuuka',row.row===4);
   el('face').classList.toggle('demon',demon);
   el('face').style.backgroundPosition=row.row===4?((row.col%2)*100)+'% '+(Math.floor(row.col/2)*100)+'%':(row.col*100/3)+'% '+(row.row*100/3)+'%';
 }
 el('counter').textContent=task?'':(line+1)+' / '+s.lines.length;
 el('text').textContent=task?s.action:row.text;
 el('progress').style.width=((line+1)/(s.lines.length+1)*100)+'%';
 el('prev').disabled=part===0&&line===0;
 el('skip').hidden=task;
 el('next').textContent=task?(part===scenes.length-1?'返回开头':'下一场'):line+1===s.lines.length?'查看操作':'下一句　›';
}
function next(){if(line<scenes[part].lines.length)line++;else{part=(part+1)%scenes.length;line=0}draw()}
function prev(){if(line>0)line--;else if(part>0){part--;line=scenes[part].lines.length}draw()}
jump.onchange=()=>{part=jump.selectedIndex;line=0;draw();jump.blur()};
el('dialogue').onclick=el('next').onclick=next;
el('prev').onclick=prev;
el('skip').onclick=()=>{line=scenes[part].lines.length;draw()};
el('notes').onclick=()=>{notes=!notes;draw()};
el('history').onclick=()=>{
 const wrap=el('lines');wrap.replaceChildren();
 scenes[part].lines.slice(0,line+1).forEach(r=>{
  const div=document.createElement('div'),b=document.createElement('b');
  b.textContent=r.name;div.append(b,r.text);wrap.append(div);
 });
 el('log').showModal();
};
el('close').onclick=()=>el('log').close();
document.addEventListener('keydown',e=>{
 if(el('log').open||e.target===jump||e.altKey||e.metaKey||e.ctrlKey)return;
 if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();if(!e.repeat)(e.key==='ArrowLeft'?prev:next)();return}
 if(e.key==='Enter'||e.key===' '){
  if(e.repeat){e.preventDefault();return}
  if(e.target.tagName==='BUTTON')return;
  e.preventDefault();next();
 }
});
draw();
</script></html>`;
fs.writeFileSync(out,markup,'utf8');
// Unity reads the same dialogue and portrait atlases as the review copy.
const demo = path.join(root,'Assets','Demos','ALISGame');
const resources = path.join(demo,'Resources','ALISGame','Chapter');
const art = path.join(demo,'Art','Resources','ALISGame','Chapter');
fs.mkdirSync(art,{recursive:true});
fs.mkdirSync(resources,{recursive:true});
const episode = scenes.map(({id,area,title,lines}) => ({id,area,title,lines}));
fs.writeFileSync(path.join(resources,'Dialogue.json'), JSON.stringify({scenes:episode},null,2)+'\n');
if (process.argv[2] || !fs.existsSync(path.join(art,'Club.png'))) fs.writeFileSync(path.join(art,'Club.png'), Buffer.from(portrait,'base64'));
if (process.argv[3] || !fs.existsSync(path.join(art,'Council.png'))) fs.writeFileSync(path.join(art,'Council.png'), Buffer.from(yuuka,'base64'));
console.log(scenes.length+' scenes, '+scenes.reduce((sum,s)=>sum+s.lines.length,0)+' lines');
