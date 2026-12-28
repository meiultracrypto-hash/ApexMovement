// ApexMovement, 2026-12-27: full-session reviews, personal profiles and optional statistics.
const rec=all,total=Math.max(1,data.duration),base=Math.min(total,480000);
const clamp=(x,l,r)=>Math.max(l,Math.min(r,x)),pct=x=>100*x+'%';
let cur=0,len=base,start=clamp((all[0]?.at||0)-base/2,0,total-base),drag=null,lock=null,scheduled=0;
const win=()=>rec.filter(a=>a.at>=start&&a.at<=start+len);
rec.forEach((a,i)=>{a.i=i;a.group=series[membership.get(a)];a.fire=data.showFire&&a.fired&&(a.matched||a.hop)});
$('fireLegend').hidden=!data.showFire;
function center(a){
 cur=a.i;
 if(a.at<start||a.at>start+len)start=clamp(a.at-len/2,0,total-len)
}
function range(s,l){
 clearFilters();
 len=clamp(l,Math.min(1200,total),total);
 start=clamp(s,0,total-len);
 if(!scheduled)scheduled=requestAnimationFrame(()=>{scheduled=0;load(rec[cur])});
}
function tick(t,low){let x=t/total;return '<span class="lab" style="left:'+pct(x)+';transform:translateX('+(x===0?'0%':x===1?'-100%':'-50%')+')">'+clock(t)+'</span>'}
function paint(){
 const full=$('over'),w=full.clientWidth;if(!w)return;
 let bars='',labels=tick(0)+tick(total);
 for(let i=w<800?1200000:600000;i<total-280000;i+=w<800?1200000:600000){
 labels+=tick(i);bars+='<span class="tick" style="left:'+pct(i/total)+'"></span>'}

 full.innerHTML='<div class="axis">'+bars+rec.map(a=>'<i style="left:'+pct(a.at/total)+';background:'+(a.fire?'#ffad71':a.hop?'#56d5ca':a.group?'#b99afc':'#86aee0')+';height:'+(a.fire?38:a.group?33:23)+'px"></i>').join('')+'</div>'+labels+'<div class="win" style="left:'+pct(start/total)+';width:'+pct(len/total)+'"><b data-h="l"></b><b data-h="r"></b></div>';
 $('scale').textContent=(len>=60000?+(len/60000).toFixed(1)+'⟦ min| 分钟⟧':+(len/1000).toFixed(2)+'⟦ s| 秒⟧');
 $('span').textContent=clock(start,len<10000)+'  —  '+clock(start+len,len<10000);
 let actions=win();$('note').textContent='⟦In view |窗口内 ⟧'+actions.length;
 let svg='<div class="line"></div>';
 let step=[100,200,500,1000,2000,5000,10000,15000,30000,60000,120000,300000,600000,1200000,1800000].find(t=>t*w/len>=92)||1800000;
 for(let t=Math.ceil(start*5/step)*step/5;t<=start+len;t+=step/5){
  let x=(t-start)/len;svg+='<i class="minor '+(t%step?'':'major')+'" style="left:'+pct(x)+'"></i>';
  if(t%step===0 && w>0)svg+='<span class="lab lab2" style="left:'+pct(x)+';transform:translateX('+(x<.025?'0':x>.975?'-100%':'-50%')+')">'+clock(t,step<1000)+'</span>'
 }
 let groups=[];
 actions.forEach(a=>{let last=groups.at(-1);if(last&&(a.at-last[0].at)/len*w<72)last.push(a);else groups.push([a])});
 let edges=[-5,-5];
 groups.forEach((g,j)=>{
  let a=g.find(a=>a.i===cur)||g.find(a=>a.fire)||g[0],x=(a.at-start)*w/len,active=a.i===cur,fire=g.some(a=>a.fire),isSeq=g.some(a=>a.group),hasHop=g.some(a=>a.hop),n=g.length;
  let label=clock(a.at,true)+(a.hop&&n===1?' · '+a.kind:'')+(a.fire?' · ⟦Fire|开火⟧':'')+(n>1?' · '+n+(isSeq&&g.every(b=>b.group===a.group)?'⟦ linked| 连⟧':'⟦ jumps| 次⟧'):'');
  let width=Math.min(w,Math.max(98,label.length*8.3+22)),left=clamp(x-width/2,0,w-width),r=j%2;
  if(left<edges[r]+4)r=1-r;
  const hide=left<edges[r]+4&&!active;
  if(!hide)edges[r]=left+width;
  const info='data-idx="'+a.i+'" data-n="'+g.length+'" title="'+g.map(a=>clock(a.at,true)+' '+a.kind).join(' ｜ ')+'"';
  svg+='<i class="pin '+(hasHop?'hopPin ':'')+(active?'current':'')+'" style="left:'+x+'px;background:'+(fire?'#ffad71':hasHop?'#56d5ca':isSeq?'#c5a5ff':'#a3c7ee')+'" '+info+'></i>';
  if(!hide)svg+='<i class="needle '+(r?'down':'')+'" style="left:'+x+'px"></i><button class="stamp '+(r?'below ':'')+(hasHop?'hopStamp ':'')+(fire?'fire ':'')+(active?'active':isSeq?'purple':'')+'" style="left:'+left+'px;width:'+width+'px" '+info+'>'+label+'</button>'
 });
 $('detail').innerHTML=svg
}
function zoomWindow(f,t=.5){let n=clamp(len*f,1200,total);range(start+(len-n)*t,n)}
for(let id of ['over','detail']){
 let bar=$(id);
 bar.onwheel=e=>{e.preventDefault();let t=(e.clientX-bar.getBoundingClientRect().left)/bar.clientWidth;
 if(e.shiftKey||Math.abs(e.deltaX)>Math.abs(e.deltaY))range(start+len*.15*Math.sign(e.deltaX||e.deltaY),len);
 else zoomWindow(e.deltaY>0?1.3:1/1.3,id==='detail'?t:clamp((t*total-start)/len,0,1))};
 bar.onpointerdown=e=>{
 if(e.target.dataset.idx!=null||e.button)return;
 let side=e.target.dataset.h;
 if(id==='over'&&!e.target.closest('.win'))range((e.clientX-bar.getBoundingClientRect().left)*total/bar.clientWidth-len/2,len);
 drag={id,side,x:e.clientX,s:start,l:len};bar.setPointerCapture(e.pointerId)};
 bar.onpointermove=e=>{if(!drag||drag.id!==id)return;
 const {s,l,side,x}=drag,d=(e.clientX-x)/bar.clientWidth*(id==='over'?total:-l);
 if(side==='l'){let left=clamp(s+d,0,s+l-Math.min(1200,total));range(left,s+l-left)}
 else if(side==='r')range(s,clamp(l+d,1200,total-s));else range(s+d,l)};
 bar.onpointerup=bar.onpointercancel=()=>{drag=null};
}

$('detail').onclick=e=>{
 const id=e.target.dataset.idx;if(id==null)return;
 const a=rec[+id];
 if(lock&&lock.i===+id&&Date.now()-lock.at<480){
  const g=a.group||[a];range(g[0].at-540,g.at(-1).at-g[0].at+1080);
 }else{clearFilters();center(a);load(a)}
 lock={i:+id,at:Date.now()}
};
function screen(profile){
 $('home').hidden=profile;$('strength').hidden=!profile;
 $('goHome').classList.toggle('selected',!profile);$('goStrength').classList.toggle('selected',profile);
 if(!profile){paint();if(list[ai]){plot();focusEvent(selected)}}
 window.scrollTo(0,0)
}
$('goStrength').onclick=()=>screen(true);$('goHome').onclick=()=>screen(false);
function locate(a,idx=-1,last=-1){
 if(!a)return;
 screen(false);openJump(a);
 if(idx>=0){$('type').value='keys';rows();focusEvent(idx)}
 if(last>=idx&&idx>=0){
  const box=$('rail').querySelector('.plot'),first=a.events[idx].t,end=a.events[last].t;
  const p=t=>84+(t+260)/(260+Math.max(600,420+a.last,a.end+20))*(box.clientWidth-112);
  const band=document.createElement('div');band.className='practiceSpan';
  band.style.left=p(first)+'px';band.style.width=Math.max(3,p(end)-p(first))+'px';box.appendChild(band)
 }
 $('view').scrollIntoView({block:'start'})
}

const rate=percentage;
const risks=[[65,85],[140,160],[205,230],[275,300]],hist=(data.sgCounts||[]).map((n,i)=>[i-33,n]).filter(p=>p[1]>0),numSg=hist.reduce((s,a)=>s+a[1],0);
let fps=data.sgFps||144;
const peakCount=Math.max(0,...hist.map(row=>row[1])),modes=hist.filter(row=>row[1]===peakCount).map(row=>row[0]),peakMs=modes.length===1?modes[0]:null;
const quantile=p=>{let n=Math.ceil(numSg*p);return hist.find(([,count])=>(n-=count)<=0)?.[0]};
const captionSg=!numSg?'⟦No samples|无样本⟧':peakMs===null?'⟦Tied peaks|多峰并列⟧':'⟦Peak |峰值 ⟧'+peakMs+' ms';
function band(x){return risks.find(([a,b])=>x>=a&&x<=b)}
function recommend(x){
 if(x==null)return {reason:'⟦Multiple intervals are tied. Collect more samples before choosing a peak.|多个间隔出现次数相同，继续采样后再确定峰值。⟧'};
 if(!(x>0))return {reason:'⟦Jump before crouching. Check the input order and try again.|跳跃应先于蹲下。先检查两键的触发顺序，再采集样本。⟧'};
 const raw=1000/x,common=[60,75,90,100,120,144,165,180,200,240,280,300];
 const distance=f=>Math.abs(1000/f-x)/x;
 const nearest=common.slice().sort((a,b)=>distance(a)-distance(b))[0];
 const matched=distance(nearest)<=.05+1e-10;
 const target=matched?nearest:Math.round(raw);
 if(band(raw)||band(target))return {reason:'⟦The calculated or nearest common frame rate risks a Slidehop issue. No FPS change recommended.|换算帧率或邻近档位落在 Slidehop 风险区间，暂不推荐改帧率。⟧'};
 if(target<30||target>300)return {reason:'⟦Outside the 30–300 FPS recommendation range.|换算结果超出30–300 FPS 建议范围。⟧'};
 return {target,matched}
}
function sgAdvice(x,hz){
 const current=band(hz),suggestion=recommend(x);
 let text=current?'<div class="warn">⟦Current |当前 ⟧'+hz+' FPS ⟦in |位于 ⟧'+current.join('–')+' FPS ⟦ Slidehop risk range. Hops may stick on landing. Avoid this range.|的 Slidehop 风险区间，落地连跳可能黏地。优先避开该区间。⟧</div>':'';
 const err=x-1000/hz;
 const keyboard='⟦If your keyboard supports adjustable actuation, slightly |若键盘支持独立触发行程，可小幅⟧'+(err<0?'⟦deepen|加深⟧':'⟦raise|调浅⟧')+'⟦ crouch actuation to trigger |蹲键触发点，让蹲键⟧'+(err<0?'⟦later|稍晚⟧':'⟦earlier|稍早⟧')+'⟦, then retest the same bindings.|触发，再用同一组键复测。⟧';
 if(!numSg)return text;if(x==null)return text+'<p>'+suggestion.reason+'</p>';if(suggestion.reason)text+='<div class="warn">'+suggestion.reason+' '+(Math.abs(err)<.05?'⟦Choose a cap outside the risk ranges before tuning crouch actuation to one frame.|先固定在风险区间外的帧率，再按一帧时长调整蹲键触发点。⟧':keyboard)+'</div>';
 else text+='<p>'+(suggestion.matched?'⟦Suggested cap |建议锁帧⟧':'⟦Try |可尝试锁帧⟧')+' <b class="match">'+suggestion.target+' FPS</b> · ⟦Frame |一帧 ⟧'+(1000/suggestion.target).toFixed(2)+' ms。'+(suggestion.target===hz?'⟦Your current cap matches.|当前设置已匹配。⟧':suggestion.matched?'⟦Common refresh rate within 5% of the peak interval.|优先匹配常用刷新率，帧时偏差在 5% 内。⟧':'⟦Calculated from the peak interval.|附近无常用刷新率，按峰值换算。⟧')+'</p>';
 return text
}
function estimate(hz){return rate(hist.reduce((s,[x,n])=>s+n*Math.max(0,Math.min(.99,1-Math.abs(x*hz/1000-1))),0),numSg)}
function sgDetail(){
 return '<p>Superglide ⟦requires jumping one frame before crouching. Compare your key timing with the selected frame duration.|要求先跳，再隔一帧蹲下。用跳蹲间隔的分布判断这组键位与你的锁帧设置是否匹配。⟧</p>'+
 '<div class="row"><span>'+keyText(data.sgJump)+' → '+keyText(data.sgCrouch)+'　·　'+numSg+' ⟦pairs|次候选⟧</span><label>⟦Fixed FPS|固定 FPS⟧　<input type="number" id="fixedHz" value="'+fps+'" min="30" max="1000" step="1"></label></div>'+
 (!numSg?'<p>⟦No jump and crouch pairs for these bindings.|没有符合键位的跳蹲输入。⟧</p>':'<div class="bins">'+Array.from({length:hist.at(-1)[0]-hist[0][0]+3},(_,i)=>hist[0][0]-1+i).map(t=>{let n=hist.find(p=>p[0]===t)?.[1]||0;return '<div class="'+(t===peakMs?'peak':'')+'">'+n+'<i style="height:'+Math.max(1,61*n/peakCount)+'px"></i>'+t+' ms</div>'}).join('')+'</div>'+
 '<div class="sgval"><span>⟦Peak |峰值 ⟧<b class="mint">'+(peakMs==null?'⟦Tie|并列⟧':peakMs+' ms')+'</b> · '+peakCount+'/'+numSg+'</span><span>P10–P90　'+quantile(.1)+'–'+quantile(.9)+' ms</span></div>')+'<span id="frame"></span><a class="drillLink" href="apexmovement://train/sg/2/ccw" style="margin-left:10px">SG ⟦training ↗|训练 ↗⟧</a>'+
 '<div id="advice" aria-live="polite"></div>'
}
function redrawSG(){
 const n=$('fixedHz').valueAsNumber;
 if(!Number.isInteger(n)||n<30||n>1000){$('advice').textContent='⟦Enter a whole number from 30 to 1000 FPS.|请输入 30 至 1000 之间的整数 FPS。⟧';$('frame').textContent='';$('sgScore').innerText='—';$('sgSub').innerText='⟦Enter valid FPS|等待有效帧率⟧';return}
 fps=n;$('sgScore').innerText=estimate(n);
 $('sgSub').innerText=n+' FPS · '+(band(n)?'⚠ Slidehop ⟦risk|风险⟧':captionSg);
 $('sgSub').style.color=band(n)?'#ffc063':'';
 $('frame').innerText='⟦Frame |一帧 ⟧'+(1000/n).toFixed(2)+' ms';
 $('advice').innerHTML=sgAdvice(peakMs,n)
}
function ring(n,d,mini=false){
 return '<div class="metricRing" style="--part:'+(d?100*n/d:0)+'%">'+(mini?'':'<strong>'+rate(n,d)+'</strong>')+'</div>'
}
function ratioPlot(n,d,on,off){
 return '<div class="metricPlot">'+ring(n,d)+'<div style="flex:1">'+[on,off].map((label,i)=>'<div class="row"><span><i class="keydot '+(i?'rest':'')+'"></i>'+label+'</span><b>'+(i?d-n:n)+' ⟦ jumps|次⟧</b></div>').join('')+'</div></div>'
}
function metric(id,title,caption,value,micro,content,color){
 return '<div class="metric" id="metric'+id+'" style="--accent:'+color+'"><button class="face" aria-controls="pop'+id+'" aria-expanded="false"><span><strong>'+title+'</strong><small '+(id==='Sg'?'id="sgSub"':'')+'>'+caption+'</small></span><span class="micro"><b '+(id==='Sg'?'id="sgScore"':'')+'>'+value+'</b>'+micro+'</span></button>'+
 '<div class="pop" id="pop'+id+'" role="region" aria-label="'+title+'⟦ details|详情⟧"><div class="sheet"><h3>'+title+'</h3>'+content+'</div></div></div>'
}

function mountMetrics(){
 const parts=[], fired=all.filter(a=>a.matched&&a.fired),shots=fired.length,total=data.lurchCount;
 if(data.showFire){
  parts.push(metric('Fire','Lurch ⟦fire share|开火参与度⟧','⟦Firing |开火动作 ⟧'+shots+' / '+total,rate(shots,total),ring(shots,total,true),
   '<p>⟦Share of Lurches with fire held or pressed within 400 ms of takeoff. Each jump counts at most once.|统计换向期间同时开火的 Lurch。起跳后 400 ms 内开火或延续起跳前的开火，每跳最多计一次。⟧</p>'+
   ratioPlot(shots,total,'⟦Firing|换向期间开火⟧','⟦No fire|未开火⟧')+
   (shots?'<button id="fireJump">⟦Find firing jumps ↗|查看开火动作 ↗⟧</button>':''),'#ffb079'))
 }
 if(data.primaryFirePresses!=null){
  const alt=data.secondaryFirePresses,bound=alt!=null,presses=bound?data.primaryFirePresses+alt:0;
  const used=fired.filter(a=>a.secondaryFire).length;
  parts.push(metric('Alt','⟦Secondary fire|副开火键占比⟧',bound?'⟦Presses |全场按下 ⟧'+alt+' / '+presses:'⟦Unbound|未绑定副键⟧',rate(alt,presses),ring(alt,presses,true),
   '<p>⟦If you scroll with your index finger, another finger can fire without a 1–3–1 grip. Compare secondary presses with secondary use during firing Lurches.|不用 1–3–1 握法时，可让另一根手指负责开火，食指专注滚轮。对比全场按键占比与开火 Lurch 中的副键使用率。⟧</p>'+
   (bound?'<div class="duo"><div>⟦Fire presses|全场开火按次⟧'+ring(alt,presses)+alt+' / '+presses+'</div><div>⟦Firing Lurches|开火 Lurch 按跳⟧'+ring(used,shots)+used+' / '+shots+'</div></div>':'<p>⟦Set a secondary fire key in Recording keybinds.|请在录制键位设置中绑定开火副键。⟧</p>'),'#9dbdff'))
 }
 if(data.hasTapStats){
  const n=data.tapConflicts,d=data.tapAttempts;
  parts.push(metric('Tap','Tap Strafe','W ⟦ conflicts · |冲突率 · ⟧'+n+' / '+d,rate(n,d),ring(n,d,true),
   '<p>⟦Release W before scrolling up to trigger forward again. Two or more valid forward pulses after overlap clear the conflict.|上滚前及时松开键盘 W，才能重新触发前进。重叠后仍有至少两次有效滚轮 W 时不计冲突。⟧</p>'+
   ratioPlot(n,d,'W ⟦conflict|冲突⟧','⟦No conflict|未判为冲突⟧')+
   '<div class="tell">⟦Adaptive W release · |动态优化 · W 释放阈值 ⟧'+data.tapReleaseMs+' ms　·　⟦Wheel returns excluded |已排除疑似回正 ⟧'+data.tapExcluded+'</div>','#efc36d'))
 }
 if(data.sgCounts)parts.push(metric('Sg','Superglide ⟦estimate|预期成功率⟧',fps+' FPS · '+captionSg,estimate(fps),'<span class="spark">'+hist.slice(0,6).map(([,n])=>'<i style="height:'+30*n/peakCount+'px"></i>').join('')+'</span>',sgDetail(),'#62e2b8'));
 $('basics').hidden=!parts.length;$('basics').innerHTML=parts.join('');
 let fireCursor=0;
 if($('fireJump'))$('fireJump').onclick=()=>{locate(fired[fireCursor++%shots]);$('metricFire').closePanel()};
 if($('fixedHz')){$('fixedHz').oninput=redrawSG;redrawSG()}
 attachCards()
}

function attachCards(){
 const all=[...document.querySelectorAll('.metric')];
 for(const el of all){
  const pop=el.querySelector('.pop'),face=el.querySelector('.face');
  let timer;
  function close(){clearTimeout(timer);el.classList.remove('open');face.setAttribute('aria-expanded','false')}
  function showCard(){
   clearTimeout(timer);all.forEach(e=>{if(e!==el)e.closePanel()});
   el.classList.add('open');face.setAttribute('aria-expanded','true');
   let r=el.getBoundingClientRect(),w=pop.offsetWidth;
   pop.style.left=clamp((r.width-w)/2,14-r.left,window.innerWidth-r.left-w-14)+'px';
   let down=innerHeight-r.bottom-16,up=r.top-16,sheet=pop.querySelector('.sheet');
   let above=down<Math.min(sheet.scrollHeight,460)&&up>down;
   pop.style.top=above?'auto':'100%';pop.style.bottom=above?'100%':'auto';
   pop.style.padding=above?'0 0 7px':'7px 0 0';
   sheet.style.maxHeight=Math.max(140,above?up:down)+'px';
  }
  el.closePanel=close;
  el.onpointerenter=e=>{clearTimeout(timer);if(e.pointerType==='mouse')timer=setTimeout(showCard,130)};
  el.onpointerleave=()=>{clearTimeout(timer);timer=setTimeout(()=>{if(!el.contains(document.activeElement)||document.activeElement===face)close()},160)};
  el.onfocusin=showCard;
  el.onfocusout=()=>setTimeout(()=>{if(!el.contains(document.activeElement)&&!el.matches(':hover'))close()},0);
  face.onclick=showCard;
  el.onkeydown=e=>{if(e.key==='Escape'){face.focus();close()}};
 }
}
document.addEventListener('click',e=>document.querySelectorAll('.metric.open').forEach(el=>{if(!el.contains(e.target)||e.target.closest('[data-at]'))el.closePanel()}));
window.addEventListener('resize',()=>document.querySelectorAll('.metric.open').forEach(el=>el.closePanel()));

mountMetrics();


const dirs=compass,cn=dirs.map(k=>names[k]);
const dirN=k=>cn[(k+80)%8], dirOf=(v,i)=>dirN(v.start+i*v.sign);
const skillTitle=v=>Array.from({length:v.span+1},(_,idx)=>dirOf(v,idx)).join(' → ');
const eligible=all.filter(a=>a.complete),samples=Array.from({length:16},()=>[]),runs=new Map();
const keysOf=e=>e.key==='↑'?'↑W':e.key+(e.action==='up'?'↑':'↓');
function unpack(x){
 const val=k=>x?.[k]||0, counts=(k,i)=>x?.[k]?.[i]||0;
 const s={start:{},end:{},sectors:{},scores:[val('actions')],sweep:{upper:[val('upper')],lower:[val('lower')]},
 motion:{all:val('turns'),pass:val('passed'),late:val('late'),right:val('right'),steep:val('steep'),opposite:val('opposite'),cw:val('cw'),ccw:val('ccw')},issues:{}};
 dirs.forEach((d,i)=>{s.start[d]=[counts('start',i)];s.end[d]=[counts('end',i)]});
 ['blocked','null','angle90','angleHigh'].forEach((key,i)=>s.issues[key]=counts('problems',i));
 for(let i=0;i<16;i++){
  const total=counts('total',i);
  if(total)s.sectors[(i<8?'cw:':'ccw:')+dirs[i%8]]={passed:counts('one',i),total,ops:{}}
 }
 return s
}
const lifetime=!!data.profileOnly;
const now=unpack(data.performance),prev=unpack(data.history);
const shortKeys=['W','WD','D','SD','S','SA','A','WA'];
for(const a of eligible){
 const edges=a.path.slice(1).map(p=>p.index).filter(i=>a.events[i].degrees>0).map(i=>{
  const e=a.events[i],from=dirs.indexOf(e.fromDir),to='↑↗→↘↓↙←↖'.indexOf(e.dir);
  const diff=(to-from+8)%8,sign=diff===4?0:diff<4?1:-1;
  return {a,e,i,from,to,sign,ok:e.degrees===45&&e.t<=200,slot:from+(sign<0?8:0)}
 });
 edges.forEach((first,i)=>{
  const {sign,from,e,slot}=first;if(!sign||from<0)return;
  samples[slot].push(first);
  if(!first.ok)return;
  const info=now.sectors[(sign>0?'cw:':'ccw:')+dirs[from]];
  if(info){const key=keysOf(e);info.ops[key]=(info.ops[key]||0)+1}
  const inputs=[e.fromDir,keysOf(e)];
  for(let j=i+1;j<edges.length&&j<=i+3;j++){
   const tail=edges[j];if(!tail.ok||tail.sign!==sign)break;
   if(a.events.some(t=>t.t>=e.t&&t.t<=tail.e.t&&['blocked','null'].includes(t.issue))||
      a.cancellations?.some(c=>c.start<=tail.e.t&&c.end>e.t))break;
   const span=j-i+1,key=slot+':'+span;
   inputs.push(keysOf(tail.e));a.featured=true;
   if(!runs.has(key)){
    const field=['','','two','three','four'][span];
    const values=[data.history,data.performance].map(p=>[p?.[field]?.[slot]||0,p?.total[slot]||0]);
    runs.set(key,{span,sign,start:from,values,a,first:first.i,last:tail.i,inputs:inputs.slice()})
   }
  }
 })
}
// Aggregated runs contain directions, never a physical key sequence.
if(lifetime){
 const p=data.performance;
 for(let slot=0;slot<16;slot++)for(let span=2;span<=4;span++){
  const hits=p[['','','two','three','four'][span]][slot];
  if(!hits||!p.total[slot])continue;
  const sign=slot<8?1:-1,start=slot%8;
  const inputs=Array.from({length:span+1},(_,i)=>'↑↗→↘↓↙←↖'[(start+i*sign+8)%8]);
  runs.set(slot+':'+span,{span,sign,start,inputs,values:[[0,0],[hits,p.total[slot]]]})
 }
}
const score=v=>v.values[1][0]/v.values[1][1];
const skills=[...runs.values()].sort((a,b)=>a.span-b.span||score(b)-score(a)||b.values[1][1]-a.values[1][1]);
const longest=skills.findIndex(v=>v.span===skills.at(-1).span);
let chosenSkill=0;
function trend(fn,positive=true){
 const [h,n]=fn(prev),[a,b]=fn(now);
 if(!n||!b||rate(a,b)===rate(h,n))return pc.now;
 return (a/b>h/n)===positive?pc.good:pc.bad
}
function high(k){
 const values=dirs.map((d,i)=>[directionP(k,i)(now)[0],i]).sort((a,b)=>b[0]-a[0]);
 return values[0][0]&&values[0][0]>values[1][0]?cn[values[0][1]]:'—'
}


const pc={old:'#a4b7cf',now:'#76bdff',good:'#5de1ba',bad:'#ff9299',warn:'#f4c16d',purple:'#bbadff'};
const points=(i,r)=>[125+Math.sin(i*Math.PI/4)*r,125-Math.cos(i*Math.PI/4)*r].map(v=>+v.toFixed(2)),pos=(i,r)=>points(i,r).join(' ');
function pathP(d,stroke,sw=1,fill='none',opt=''){return '<path d="'+d+'" fill="'+fill+'" stroke="'+stroke+'" stroke-width="'+sw+'" stroke-linecap="round" stroke-linejoin="round" '+opt+'/>'}
function arcP(i,j,r){return 'M'+pos(i,r)+'A'+r+' '+r+' 0 '+(Math.abs(j-i)>4?1:0)+' '+(j>i?1:0)+' '+pos(j,r)}
function labelP(x,y,txt,color='#bacce0',size=13){return '<text x="'+x+'" y="'+y+'" font-size="'+size+'" font-weight="500" text-anchor="middle" dominant-baseline="central" fill="'+color+'">'+txt+'</text>'}
function dotP(i,r,c,a=4){let [x,y]=points(i,r);return '<circle cx="'+x+'" cy="'+y+'" r="'+a+'" stroke="#0f1824" stroke-width="1.5" fill="'+c+'"/>'}
function gridP(inner,mini=false,title='⟦Directions|方向图⟧'){
 let svg='<svg viewBox="'+(mini?'20 20 210 210':'0 0 250 250')+'" role="img" aria-label="'+title+'"><rect x="1" y="1" width="248" height="248" rx="10" fill="#0f1824"/>';
 for(let r of [45,89])svg+='<circle cx="125" cy="125" r="'+r+'" fill="none" stroke="#364861" stroke-dasharray="3 4"/>';
 for(let i=0;i<8;i++)svg+=pathP('M125 125L'+pos(i,i%2?119:96),'#405775',mini?2.6:1.1)+(mini?'':labelP(...points(i,i%2?139:110),cn[i]));
 return svg+inner+'</svg>'
}
function arrowP(i,j,r,color,w=5){
 let sign=Math.sign(j-i),[x,y]=points(j,r);
 return pathP(arcP(i,j-.08*sign,r),color,w)+'<path fill="'+color+'" d="M-10 -7L5 0L-10 7Z" transform="translate('+x+' '+y+') rotate('+(j*45+(sign<0?180:0))+')"/>'+dotP(i,r,color,4.7)
}
function cornerP(i,j,c,mini=false,angle=true){
 const fan=pathP(arcP(i,j,82)+'L125 125Z','none',0,c,'fill-opacity=".13"');
 return gridP(fan+pathP('M'+pos(i,93)+'L125 125L'+pos(j,93),c,mini?5:2.3)+arrowP(i,j,82,c,mini?8:5)+dotP(0,0,c,4)+(angle?labelP(...points((i+j)/2,51),Math.round(Math.abs(j-i)*45)+'°',c,mini?27:17):''),mini,'⟦Turn angle|换向角度⟧')
}
function halfP(mini=false){
 let s=pathP(arcP(-2,2,87)+'Z','none',0,pc.now,'fill-opacity=".14"')+pathP(arcP(2,6,87)+'Z','none',0,pc.purple,'fill-opacity=".08"');
 if(mini)return gridP(s+arrowP(2,-2,82,pc.now,8),true);
 for(let i of [0,4]){
  let k=i?'lower':'upper',f=now.sweep[k][0]/(now.scores[0]||1),h=prev.sweep[k][0]/(prev.scores[0]||1),col=i?pc.purple:pc.now;
  s+=pathP(arcP(i-2,i+2,86),'#2a3a4e',9)+pathP(arcP(i-2*f,i+2*f,86),col,8)+pathP(arcP(i-2*h,i+2*h,75),pc.old,3)+labelP(...points(i,46),rate(now.sweep[k][0],now.scores[0]),col,17)
 }
 return gridP(s+dotP(0,0,'#aec7df'),false,'⟦Upper and lower sweep preference|上半区与下半区的轨迹偏好⟧')
}
const actP=fn=>s=>[fn(s),s.scores[0]],sweepP=key=>actP(s=>s.sweep[key][0]),stepP=key=>s=>[s.sectors[key]?.passed||0,s.sectors[key]?.total||0],issueP=key=>actP(s=>s.issues[key]),directionP=(key,i)=>actP(s=>s[key][dirs[i]]?.[0]||0);
function barP(h,n){
 const w=v=>v[1]?v[0]/v[1]*100+'%':'0%';
 return '<div class="comparison" style="--prev:'+w(h)+';--now:'+w(n)+'"><i class="past"></i><i class="fresh"></i>'+(h[0]?'<i class="notch"></i>':'')+'</div>'
}
function featureP(cat,label,fn,color,graph){
 const h=fn(prev),n=fn(now);
 return '<section style="--ink:'+color+'">'+graph+'<div><h3><span class="cat">'+cat+'</span>'+label+'</h3><div class="scorePair"><span>⟦History|历史⟧<b>'+rate(...h)+'</b></span><span>'+(lifetime?'⟦Overall|累计⟧':'⟦Current|本次⟧')+'<b>'+rate(...n)+'</b></span></div>'+barP(h,n)+'</div></section>'
}
const headP='<div class="heading"><span></span><span>⟦History|历史⟧</span><span>'+(lifetime?'⟦Overall|累计⟧':'⟦Current|本次⟧')+'</span></div>';
function rowP(label,fn,col=pc.now,index=null,selected=-1,compact=false){
 const h=fn(prev),n=fn(now),tag=index===null?'div':'button',bar=barP(h,n);
 return '<'+tag+(tag==='button'?' data-line="'+index+'"':'')+' style="--ink:'+col+'" class="rbtn '+(index===selected?'active ':'')+(compact?'compact':'')+'"><span>'+label+'</span>'+(compact?bar:'')+'<em>'+rate(...h)+'</em><b>'+rate(...n)+'</b>'+(compact?'':bar)+'</'+tag+'>'
}
function switches(opts,sel){return '<div class="switcher">'+opts.map((t,i)=>'<button data-switch="'+i+'" class="'+(sel===i?'on':'')+'">'+t+'</button>').join('')+'</div>'}
function radarP(key){
 const top=Math.max(.01,...[prev,now].flatMap(s=>dirs.map((d,i)=>s[key][d][0]/(s.scores[0]||1))));
 const radarScale=90/top;
 let svg='';
 for(let s of [prev,now]){
  const radii=dirs.map((_,i)=>{let [a,n]=directionP(key,i)(s);return n?Math.min(91,a/n*radarScale):0});
  const col=s===now?pc.now:pc.old;
  svg+=pathP(radii.map((r,i)=>(i?'L':'M')+pos(i,r)).join('')+'Z',col,2.3,col,s===now?'fill-opacity=".2"':'fill-opacity=".08" stroke-dasharray="5 4"');
  if(s===now)for(let i=0;i<8;i++)if(radii[i]>0)svg+=dotP(i,radii[i],col,4.6)
 }
 return gridP(svg,false,key==='start'?'⟦Start distribution|起步方向分布⟧':'⟦Finish distribution|收尾方向分布⟧')
}

function highlights(){
 if(lifetime){
  return featureP('Lurch','⟦Flawless|全程达标⟧',s=>[s===now?data.performance.perfect:0,s.scores[0]],pc.good,cornerP(2,1,pc.good,true,false))+
    featureP('45°','⟦Full strength|满强度⟧',s=>[s.motion.pass,s.motion.all],pc.now,cornerP(6,7,pc.now,true,false))+
    featureP('⟦Trajectory|轨迹⟧','⟦Upper half|上半区⟧',sweepP('upper'),pc.purple,halfP(true))
 }
 if(!now.scores[0])return '<section>⟦No complete Lurches in this session.|本场暂无完整 Lurch。⟧</section>';
 const upper=now.sweep.upper[0]>=now.sweep.lower[0];
 const result=featureP('⟦Preference|偏好⟧',upper?'⟦Upper|上半区⟧':'⟦Lower|下半区⟧',sweepP(upper?'upper':'lower'),pc.now,upper?halfP(true):cornerP(2,6,pc.purple,true,false));
 const lines=[];
 for(let i=0;i<16;i++){
  const d=i>=8?-1:1,j=i%8,fn=stepP((d===1?'cw:':'ccw:')+dirs[j]),[x,h]=fn(prev),[y,n]=fn(now);
  if(n)lines.push({d,j,fn,change:h?y/n-x/h:0,n,score:y/n})
 }
 const candidates=lines.filter(a=>a.n>=3);
 const sorted=(candidates.length>=2?candidates:lines).sort((a,b)=>b.score-a.score||b.n-a.n);
 function tile(row,label,c){if(!row)return '<section>⟦No comparable data|暂无可比较数据⟧</section>';
  return featureP(label,cn[row.j]+' → '+dirN(row.j+row.d),row.fn,c,cornerP(row.j,row.j+row.d,c,true,false))}
 const gain=sorted.filter(a=>a.change>0).sort((a,b)=>b.change-a.change)[0],loss=sorted.filter(a=>a.change<0).sort((a,b)=>a.change-b.change)[0];
 return result+tile(gain||sorted[0],gain?'⟦Improved|进步⟧':'⟦Current|本次⟧',gain?pc.good:pc.now)+tile(loss||sorted.findLast(x=>x!==(gain||sorted[0])),loss?'⟦Declined|退步⟧':'⟦Current|本次⟧',loss?pc.bad:pc.now)
}

$('strength').innerHTML='<div class="row graphTop"><nav><h1>⟦Performance Comparison|表现对比⟧</h1><button id="jumpDeck" class="blue">⟦Strong sectors & routes ↓|擅长扇区与路线 ↓⟧</button></nav><div class="legend"><span style="--c:#8296ae">⟦History|历史 · 底条⟧</span><span style="--c:#76bdff">⟦Current|本次 · 叠加⟧</span><span style="--c:#5de1ba">⟦Improved|进步⟧</span><span style="--c:#ff9299">⟦Declined|退步⟧</span></div></div>'+
 '<div class="changeDeck">'+highlights()+'</div>'+
 '<div class="atlas"><section id="prefs"></section><section id="quality"></section><section id="stance"></section><section id="problems"></section></div><p class="panelFoot">⟦History covers prior saved sessions. This session contributes from the next review. The vertical tick marks the historical rate.|历史仅包含本次之前的留存记录。下次复盘时，本次数据将归入历史。灰色竖线标记历史比例的终点。⟧</p>';
function layoutP(title,tools,graph,rows,note,cap=''){
 return '<div class="row"><h2>'+title+'</h2>'+tools+'</div><div class="chartLayout"><div class="viewChart">'+graph+(cap?'<div class="desc">'+cap+'</div>':'')+'</div><div>'+headP+rows+'</div></div><p class="noteP">'+note+'</p>'
}
let pref=0,quality=0,selQ=0,stance=1,problem=1;
function drawPrefs(){
 let rows=rowP('⟦Upper|上半区⟧',sweepP('upper'))+rowP('⟦Lower|下半区⟧',sweepP('lower'),pc.purple)+rowP('⟦CCW|逆时针⟧',actP(s=>s.motion.ccw))+rowP('⟦CW|顺时针⟧',actP(s=>s.motion.cw),pc.purple);
 let g=halfP();
 if(pref){
  g=gridP(arrowP(2,-2,77,pc.now)+arrowP(2,6,77,pc.purple)+labelP(125,87,'⟦CCW|逆时针⟧',pc.now,15)+labelP(125,162,'⟦CW|顺时针⟧',pc.purple,15));
 }
 if(lifetime){
  const p=data.performance;
  rows=pref?rowP('⟦CCW|逆时针⟧',actP(s=>s.motion.ccw))+rowP('⟦CW|顺时针⟧',actP(s=>s.motion.cw),pc.purple):
    rowP('⟦Upper|上半区⟧',sweepP('upper'))+rowP('⟦Lower|下半区⟧',sweepP('lower'),pc.purple);
  rows+=rowP(pref?'⟦No net rotation|无净旋转⟧':'⟦Balanced|上下均衡⟧',s=>[s===now?p.actions-(pref?p.cw+p.ccw:p.upper+p.lower):0,s.scores[0]],'#a6b9ce');
 }
 $('prefs').innerHTML=layoutP('⟦Direction preference|方向偏好⟧',switches(['⟦Half|上下半区⟧','⟦Rotation|旋向⟧'],pref),g,rows,pref?'⟦Each jump uses the net rotation from takeoff to finish.|按每跳从起点到终点的净旋向归类，短暂折返不会重复计入。⟧':'⟦Jumps are classified by the greater angle swept above or below the axis, allowing small overshoots.|比较每跳在横轴上下两侧经过的角度，轻微越过横轴仍按占比更高的一侧归类。⟧',pref?'⟦Arrows show rotation|箭头表示旋转方向⟧':lifetime?'':'⟦Outer = current, inner = history|外弧为本次，内弧为历史⟧')
}
function drawQuality(){
 const opts=switches(['⟦Angle|角度⟧','⟦CW|顺时针⟧','⟦CCW|逆时针⟧'],quality);
 let rows='',diagram,note,cap;
 if(!quality){
  const types=[['45° ⟦Full|满强度⟧','pass',pc.good],['45° ⟦Decay|衰减⟧','late',pc.warn],['90°','right',pc.warn],['135°','steep',pc.bad],['180°','opposite',pc.bad]];
  const read=(s,key)=>[s.motion[key],s.motion.all];
  types.forEach(([label,key,col],i)=>rows+=rowP(label,s=>read(s,key),trend(s=>read(s,key),i===0),i,selQ));
  const [from,to]=[[2,1],[1,0],[-1,-3],[-1,2],[2,6]][selQ];
  diagram=cornerP(from,to,types[selQ][2]);cap=cn[(8+from)%8]+' → '+cn[(8+to)%8];
  note=['⟦Turn 45° during the full-strength window. Select an angle for an example.|起跳后满强度窗口内转过 45° 即达标。点选角度可查看对应的方向示例。⟧','<b>⟦Correct angle, late input.|角度正确，时机偏晚。⟧</b> ⟦Your adjacent turn landed in decay.|已按相邻方向换向，但输入落在衰减窗口。⟧','<b>⟦One direction skipped.|跳过一个方向。⟧</b> ⟦Check the timing of S and wheel up when turning from front-left to back-left.|从左前直接转到左后时，检查点按 S 与滚轮 W 的配合。⟧','<b>⟦Two directions skipped.|跳过两个方向。⟧</b> ⟦Front-left to right skips forward and front-right.|左前直接转右，缺少正前和右前两个过渡方向。⟧','<b>⟦Reversal.|直接反向。⟧</b> ⟦Use a diagonal to transition from right to left.|正右直接切到正左，尝试用前方或后方的斜向输入过渡。⟧'][selQ]
 }else{
  const inc=quality===1?1:-1,prefix=inc>0?'cw:':'ccw:';
  for(let i=0;i<8;i++){
   const fn=stepP(prefix+dirs[i]),[x,h]=fn(prev),[y,n]=fn(now);
   const delta=y/n-x/h;
   rows+=rowP(cn[i],fn,!n||!h||!delta?pc.now:delta>0?pc.good:pc.bad,i,selQ,true)
  }
  diagram=cornerP(selQ,selQ+inc,pc.now);
  const key=prefix+dirs[selQ],ops=Object.entries(now.sectors[key]?.ops||{}).sort((a,b)=>b[1]-a[1]);
  cap=cn[selQ]+' → '+cn[(selQ+inc+8)%8];
  note='<b>'+cap+'</b>　'+(lifetime?'':ops.length?'⟦Typical input |常见达标操作为 ⟧'+ops[0][0]+'。':now.sectors[key]?'⟦No successful turn here this session.|本次该方向未达标。⟧':'⟦No attempts here.|本次无对应输入。⟧')+' ⟦Rates are grouped by starting direction for full-strength 45° turns in the selected rotation.|按出发方向查看沿所选旋向转过 45° 且满强度的比例。⟧'
 }
 $('quality').innerHTML=layoutP('⟦Turn quality|换向质量⟧',opts,diagram,rows,note,cap)
}
function drawStance(){
 const key=stance?'end':'start';let rows='';
 for(let i=0;i<8;i++)rows+=rowP(cn[i],directionP(key,i),pc.now,null,-1,true);
 $('stance').innerHTML=layoutP('⟦Starts and finishes|起步与收尾⟧',switches(['⟦Start|起步⟧','⟦Finish|收尾⟧'],stance),radarP(key),rows,(lifetime?'⟦Most common|最常见方向⟧　':'⟦Most common|本次最常见方向⟧　')+high(key),lifetime?'':'⟦Dashed = history, solid = current|虚线为历史，实线为本次⟧')
}
function drawProblems(){
 const items=[['angle90','⟦90° turns|转角 90°⟧',-1,-3,'⟦Without a forward pulse, S can take you from front-left straight to back-left. Hold A and scroll up as you tap S.|例如点按 S 时没有滚轮 W 抵消，左前可能直接变为左后。尝试保持 A，在点按 S 时同步上滚。⟧'],['angleHigh','⟦Turns over 90°|转角超过 90°⟧',-1,2,'⟦For a front-left to right turn, check for early A and W releases. Press D before releasing A to pass through forward.|例如从左前直接转右时，检查 A 和 W 是否过早松开。按下 D 时先保留 A 和 W，经过正前再松 A。⟧'],['null','⟦Cancellation|方向抵消⟧',-2,2,'⟦Opposing inputs can leave no net direction. Keep a forward or backward component during the A/D transition.|相反方向同时生效且没有其他净方向时，合方向归零。交接 A、D 时保留前向或后向输入。⟧'],['blocked','W ⟦held|未松开⟧',0,0,'⟦W overlapped the wheel. Release W before scrolling up to allow new forward pulses.|键盘 W 与滚轮 W 重叠。上滚前先松 W，确保后续滚轮能重新触发前进。⟧']];
 let rows=items.map(([key,name],i)=>rowP(name,issueP(key),trend(issueP(key),false),i,problem)).join('');
 const [key,title,a,b,desc]=items[problem];const found=eligible.find(a=>a.events.some(e=>hasIssue(e,key)));
 const diagram=problem<2?cornerP(a,b,problem===0?pc.warn:pc.bad,true):gridP(problem===2?pathP('M40 125H210',pc.warn,6)+labelP(125,85,'A + D',pc.warn,26):pathP('M125 125V40',pc.good,5)+labelP(125,161,'W + ↑',pc.good,26),true);
 $('problems').innerHTML='<div class="row"><h2>⟦Input issues|输入问题⟧</h2><span class="hint">⟦Share of actions|占全部动作的比例⟧</span></div>'+headP+rows+
 '<div class="issueBox">'+diagram+'<div><p>'+desc+'</p>'+(found?'<button data-locate="'+key+'">⟦View action ↗|查看对应动作 ↗⟧</button>':'')+'</div></div>'
}
$('strength').addEventListener('click',e=>{
 const el=e.target,s=el.closest('section')?.id;
 if(el.dataset.switch!==undefined){
  const j=+el.dataset.switch;
  if(s==='prefs'){pref=j;drawPrefs()}
  if(s==='quality'){quality=j;selQ=[0,6,2][j];drawQuality()}
  if(s==='stance'){stance=j;drawStance()}
 }
 if(el.closest('[data-line]')){const index=+el.closest('[data-line]').dataset.line;if(s==='quality'){selQ=index;drawQuality()}else if(s==='problems'){problem=index;drawProblems()}}
});
drawPrefs();drawQuality();drawStance();drawProblems();

$('strength').addEventListener('click',e=>{
 const k=e.target.dataset.locate;if(!k)return;
 const a=eligible.find(a=>a.events.some(t=>hasIssue(t,k)));
 if(a)locate(a,a.events.findIndex(t=>hasIssue(t,k)))
});


const phasePalette=['#587cf5','#469dff','#3ec7f1','#3cddce','#70efbd'];
function phaseColor(i,n){ return phasePalette[Math.round(i*4/n)] }
function fanDiagram(v,mini=false,highlight=-1){
 const n=v.span||2,d=v.sign,s=v.start,positions=Array.from({length:n+1},(_,i)=>s+i*d);
 const r=mini?112:96,center=mini?17:14;
 let svg='<svg class="phaseFan" viewBox="0 0 250 250" role="img" aria-label="'+skillTitle(v)+'"><title>'+skillTitle(v)+'</title>';
 const slice=k=>arcP(k-.5,k+.5,r)+' L'+pos(k+.5,center)+' A'+center+' '+center+' 0 0 0 '+pos(k-.5,center)+' Z';
 for(let i=0;i<8;i++)svg+=pathP(slice(i),'#111b29',mini?6:2.4,mini?'#35465a':'#243449');
 for(let i=0;i<=n;i++){
  const k=positions[i],c=phaseColor(i,n);
  svg+='<g '+(mini?'':'data-phase="'+i+'"')+'>'+pathP(slice(k),'#101a29',mini?5:2.5,c,'opacity="'+(highlight<0||highlight===i?1:.48)+'"');
  if(!mini)svg+=pathP(arcP(k-.462,k+.462,r-4),c,3);
  svg+='</g>';
 }
 if(!mini)for(let i=0;i<8;i++){
  const active=positions.findIndex(k=>(k+8)%8===i);
  svg+=labelP(...points(i,114),['W','WD','D','SD','S','SA','A','WA'][i],active<0?'#8499b1':phaseColor(active,n),14);
 }
 const track=mini?72:64, end=s+n*d,at=end-d*(mini?.27:.19);
 const [tx,ty]=points(at,track);
 svg+='<g pointer-events="none">'+pathP(arcP(s,at,track),'#0b1b33',mini?10:3.8)+
 '<path d="'+(mini?'M-13 -19L18 0L-13 19Z':'M-9 -7L5 0L-9 7Z')+'" transform="translate('+tx+' '+ty+') rotate('+(at*45+(d<0?180:0))+')" fill="#0b1b33"/>';
 let [sx,sy]=points(s,track);
 svg+='<circle cx="'+sx+'" cy="'+sy+'" r="'+(mini?13:6)+'" stroke="#0b1b33" stroke-width="'+(mini?8:3.6)+'" fill="#f2f9ff"/>';
 if(!mini){
  for(let i=1;i<n;i++){
   const [x,y]=points(positions[i],track);
   svg+='<circle cx="'+x+'" cy="'+y+'" r="3.8" fill="#0b1b33"/>';
  }
  for(let i=0;i<8;i++)svg+=pathP('M'+pos(i,center+2)+'L'+pos(i,92),'#a3bdda',.8,'none','opacity=".22"');
  if(highlight>=0)svg+=pathP(slice(positions[highlight]),'#ebfcff',2.3,'none');
 }
 return svg+'</g></svg>';
}
function chips6(v,mini=false){
 const n=v.span||2;
 return '<div class="phaseChips">'+v.inputs.map((k,i)=>'<span style="--phase:'+phaseColor(i,n)+'" '+(mini?'':'data-phase="'+i+'"')+'>'+k+'</span>').join('<i>›</i>')+'</div>'
}
function drawSkills(){
 if(!skills.length){
   $('bestMove').innerHTML='<h2>⟦Strong sectors|擅长扇区⟧</h2><p class="noteP">⟦No consecutive full-strength turns yet.|暂无连续满强度换向。⟧</p>';
   $('moveDiff').innerHTML='<h2>'+(lifetime?'⟦Sector ranking|扇区排行⟧':'⟦Strong sector trends|擅长扇区的变化⟧')+'</h2><p class="noteP">⟦Complete consecutive 45° turns to see the comparison.|连续两个 45° 换向达标后显示。⟧</p>';return
 }
 const v=skills[chosenSkill],long=chosenSkill===longest&&longest>0,n=v.span;
 const [h,a]=v.values,up=(a[0]/a[1])>=(h[0]/h[1]);
 $('bestMove').innerHTML='<div class="row"><h2>⟦Strong sectors|擅长扇区⟧</h2>'+switches(['⟦Highest rate|最高达标率⟧','⟦Longest run|最长连续换向⟧'],long?1:chosenSkill===0?0:-1)+'</div>'+
 '<div class="fanSpace"><div class="bigFan">'+fanDiagram(v)+'</div><div class="sequencePanel">'+
 '<div class="seqKey"><span class="phaseStart">⟦Start|起点⟧</span><div class="hueGuide"></div><span class="phaseEnd">⟦Finish|终点⟧</span></div>'+
 chips6(v)+
 '<div class="phaseRate" style="--ink:'+(!h[1]?pc.now:up?pc.good:pc.bad)+'"><div><small>⟦History|历史⟧</small><b>'+rate(...h)+'</b></div><div><small>'+(lifetime?'⟦Overall|累计⟧':'⟦Current|本次⟧')+'</small><b style="color:var(--ink)">'+rate(...a)+'</b></div>'+barP(h,a)+'</div>'+
 '<div class="row"><button class="cue play6">▷ ⟦Play steps|逐步演示⟧</button><button class="cue" data-success="'+chosenSkill+'">⟦View action ↗|查看动作 ↗⟧</button></div></div></div>'+
 '<p class="noteP">'+(lifetime?'⟦Follow the colored sectors from the hollow circle. Arrows show net direction.|从空心圆沿色块顺序查看连续换向，箭头表示合方向。⟧':'⟦Each sector spans 45°. Colors match the key sequence. The hollow circle marks the start.|每个色块代表一个 45° 扇区。按键与色块同色，空心圆标记起点。⟧')+'</p>';
 $('bestMove').querySelectorAll('[data-switch]').forEach(b=>b.onclick=()=>{chosenSkill=+b.dataset.switch?longest:0;drawSkills()});
 const board=$('bestMove'),chipEls=[...board.querySelectorAll('.phaseChips span')],fan=board.querySelector('.bigFan');
 function focusStep(i){
  board.querySelectorAll('.bigFan [data-phase]').forEach((el,j)=>{el.style.opacity=i===-1||i===j?'1':'.38';el.querySelector('path').setAttribute('stroke',i===j?'#eeffff':'#101a29')});
  chipEls.forEach((el,j)=>{el.classList.toggle('isLit',i===j);el.style.opacity=i===-1||i===j?'1':'.45'})
 }
 const play=board.querySelector('.play6');
 let stage=-1;function stop(){clearInterval(phaseTimer);phaseTimer=null;play.textContent='▷ ⟦Play steps|逐步演示⟧';focusStep(-1)}
 stop();
 play.onclick=()=>{
  if(phaseTimer){stop();return}
  stage=0;focusStep(0);play.textContent='Ⅱ ⟦Stop|暂停演示⟧';
  phaseTimer=setInterval(()=>{if(++stage>n)stop();else focusStep(stage)},600)
 };
 board.querySelectorAll('[data-phase]').forEach(el=>{
  el.onpointerenter=()=>{stop();focusStep(+el.dataset.phase)};
  el.onpointerleave=()=>{if(!phaseTimer)focusStep(-1)}
 });
 const scrollPos=$('moveDiff').querySelector('.fanRanks')?.scrollTop||0;
 $('moveDiff').innerHTML='<div class="row"><h2>'+(lifetime?'⟦Sector ranking|扇区排行⟧':'⟦Strong sector trends|擅长扇区的变化⟧')+'</h2><span class="hint">⟦Consecutive turn rate|连续换向达标率⟧</span></div>'+
 '<div class="fanRanks">'+skills.filter(v=>v.span===2).map((s,i)=>{
  const [old,cur]=s.values,c=!old[1]?pc.now:cur[0]/cur[1]>=old[0]/old[1]?pc.good:pc.bad;
  return '<button class="fanRow '+(i===chosenSkill?'picked':'')+'" aria-label="'+skillTitle(s)+'" aria-pressed="'+(i===chosenSkill)+'" style="--ink:'+c+'" data-line="'+i+'">'+fanDiagram(s,true)+chips6(s,true)+'<div class="srates"><div><span>'+rate(...old)+'</span><b>'+rate(...cur)+'</b></div>'+barP(old,cur)+'</div></button>'
 }).join('')+'</div><p class="noteP">⟦Both turns must be 45° at full strength, with no cancellation or W conflict between them.|连续两段均在满强度窗口内转过 45°，且中间无方向抵消或 W 冲突。⟧</p>';
 $('moveDiff').querySelector('.fanRanks').scrollTop=scrollPos;
 $('moveDiff').querySelectorAll('button').forEach(b=>b.onclick=()=>{chosenSkill=+b.dataset.line;drawSkills()})
}
let phaseTimer=null;


const deck=document.createElement('div');
deck.id='talents';deck.innerHTML='<div class="row"><h1>⟦Performance|实战表现⟧</h1><span class="hint">⟦Consecutive turns in complete Lurches|完整 Lurch 中的连续换向⟧</span></div>'+
 '<div class="atlas"><section id="bestMove"></section><section id="moveDiff"></section></div>'+
 '<div class="choicebar"><h1>⟦Strong routes|擅长路线⟧</h1><div class="legend"><span style="--c:#5de1ba">≥ 65%</span><span style="--c:#f4c16d">45% – &lt;65%</span><span style="--c:#ff9299">&lt; 45%</span></div></div>'+
 '<div class="atlas" id="routePair"></div>';
$('strength').insertBefore(deck,$('strength').querySelector('.panelFoot'));
$('jumpDeck').onclick=()=>deck.scrollIntoView({block:'start'});
drawSkills();
function routeOptions(sign,front){
 const start=(front?-2:2)*sign;
 const steps=Array.from({length:4},(_,i)=>{
  const k=start+sign*i,slot=(k+8)%8+(sign===1?0:8);
  const fn=stepP((sign===1?'cw:':'ccw:')+dirs[slot%8]);
  const [h,p]=fn(prev),[a,n]=fn(now);
  return {k,slot,fn,rate:n?a/n:null,weight:(h+a+1)/(p+n+2),available:p+n>0}
 });
 // Smooth sparse observations before comparing front and back rotations.
 const coverage=steps.filter(s=>s.available).length;
 const score=steps.reduce((s,x)=>s+Math.log(x.weight),0);
 return {steps,coverage,score,start,front,sign}
}
function bestRoute(sign){
 return [routeOptions(sign,true),routeOptions(sign,false)].sort((a,b)=>b.coverage-a.coverage||b.score-a.score)[0]
}
function explain(slot){
 if(lifetime){
  const p=data.performance,all=p.total[slot],pass=p.one[slot];
  if(!all)return {text:'⟦No observations for this step yet.|该段暂无记录。⟧'};
  if(pass===all)return {text:'⟦Every observed turn here met the full-strength 45° criterion.|该段换向均为满强度 45°。⟧'};
  return {text:rate(all-pass,all)+' ⟦of turns missed the full-strength 45° target. Check individual reviews for key timing.|的换向未满足满强度 45° 条件。具体按键时机可在单场复盘中查看。⟧'}
 }
 const records=samples[slot],fail=records.filter(x=>!x.ok);
 const types=new Map();
 for(const x of fail){
  const id=x.e.degrees===45?'late':x.e.key;
  if(!types.has(id))types.set(id,[]);types.get(id).push(x)
 }
 const group=[...types.values()].sort((a,b)=>b.length-a.length)[0];
 if(!records.length)return {text:'⟦No current samples for this step. Gray indicates missing data.|本次未经过这一段。灰色表示缺少样本。⟧'};
 if(!group)return {hit:records[0],text:'⟦All observed turns here were at full strength.|本次该段均在满强度窗口内完成。⟧'};
 const hit=group[0],{e,from,to,sign}=hit;
 const skipped=dirN(from+sign);
 const reason=e.degrees===45?'⟦Correct angle, after the full-strength window.|换向角度正确，但输入晚于满强度窗口。⟧':keysOf(e)+' · '+cn[from]+' → '+cn[to]+' · '+e.degrees+'°。';
 let tip=e.degrees===45?'⟦Keep the order and turn sooner.|保持键序，提前换向。⟧':'⟦Pass through |先经过 ⟧'+skipped+'，⟦ before turning further.|再继续换向。⟧';
 if(e.degrees>45 && e.key==='S' && ['AS','DS','SA','SD'].includes(e.combo)&&[1,7].includes(from))
  tip='⟦S had no opposing forward input. Hold the side key, release W and scroll up as you tap S.|按 S 时没有前进输入抵消。保持侧键，松开键盘 W，点按 S 时同步上滚。⟧';
 else if(e.degrees>45 && skipped===cn[0]&&['A','D'].includes(e.key))
  tip='⟦Press the opposite side key before releasing the first one. Keep forward held.|按下另一侧方向键后再松开原侧键，保留前进输入。⟧';
 return {hit,text:reason+' '+tip}
}
function displayRoute(panel,r,part,compact){
 const {steps,sign,start,front}=r;
 const summary=panel.closest('#routes');
 if(!r.coverage){panel.innerHTML='<div class="emptyRoutes">'+(sign>0?'⟦CW|顺时针⟧':'⟦CCW|逆时针⟧')+' · ⟦No comparable data|暂无可比较数据⟧</div>';return}
 let art='',table='';
 const a=start<0?'A':'D',b=a==='A'?'D':'A',w=front?'W':'S';
 for(const [i,s] of steps.entries()){
  const {k,fn}=s,p=s.rate;
  const col=p==null?'#77869c':p>=.65?pc.good:p>=.45?pc.warn:pc.bad;
  const label=dirN(k)+' → '+dirN(k+sign),active=!compact&&i===part;
  art+='<g data-segment="'+i+'"><title>'+label+'</title>'+
   (active?pathP(arcP(k,k+sign,84),'#354860',16):'')+pathP(arcP(k,k+sign,84),'transparent',22)+
   arrowP(k+.012*sign,k+.915*sign,84,col,active?6:4.6)+labelP(...points(k+sign*.5,60),rate(...fn(now)),col,12)+'</g>';
  table+=rowP(label,fn,col,i,compact?-1:part)
 }
 art+=dotP(start,84,pc.now,5)+dotP(start,84,'#0f1824',2)+labelP(125,front?155:95,sign===1?'⟦CW|顺时针⟧':'⟦CCW|逆时针⟧','#e4efff',15);
 const keys=[['⟦Hold|预按⟧',a],[w+'↓ · ⟦Jump|起跳⟧',a+w],[b+'↓',a+w+b],[a+'↑',w+b],[front?'W↑ · ⟦Tap S|点按 S⟧':'⟦Wheel up|上滚⟧',b+'S + ↑W'],['⟦Hold|保持⟧',b]];
 const selected=steps[part],info=explain(selected.slot);
 panel.innerHTML='<div class="row"><h2>'+dirN(start)+' → '+dirN(-start)+' · '+(front?'⟦Front Rotation|前旋⟧':'⟦Back Rotation|后旋⟧')+'</h2></div>'+
 '<div class="chartLayout"><div class="portrait">'+gridP(art,false,'⟦Step rate|分段达标率⟧')+'</div><div>'+headP+table+'</div></div>'+
 (compact?'':'<div class="pattern">'+keys.map(([act,held])=>'<div><small>'+act+'</small><b>'+held+'</b></div>').join('<span>→</span>')+'</div>'+
 '<div class="coaching"><div class="row"><b>'+dirN(selected.k)+' → '+dirN(selected.k+sign)+'　'+rate(...selected.fn(now))+'</b>'+(info.hit?'<button class="cue">⟦View action ↗|查看动作 ↗⟧</button>':'')+'</div><p>'+info.text+'</p></div>');
 const c=panel.querySelector('.cue');
 if(c)c.onclick=()=>locate(info.hit.a,info.hit.i,info.hit.ok?info.hit.i:-1);
 panel.querySelectorAll('[data-segment],[data-line]').forEach(el=>el.onclick=()=>{
  const i=+(el.dataset.segment??el.dataset.line);
  if(compact){screen(true);const target=$(sign>0?'cwRoute':'ccwRoute');displayRoute(target,r,i,false);target.scrollIntoView({block:'center'})}
  else displayRoute(panel,r,i,false)
 })
}
for(const d of [1,-1]){
 const r=bestRoute(d);
 const worst=r.steps.map((s,i)=>({p:s.rate??2,i})).sort((a,b)=>a.p-b.p)[0].i;
 for(const compact of [false,true]){
  const pane=document.createElement('section');pane.className='routeSide';
  if(!compact)pane.id=d>0?'cwRoute':'ccwRoute';
  $(compact?'routes':'routePair').appendChild(pane);displayRoute(pane,r,worst,compact)
 }
}
deck.addEventListener('click',e=>{
 const b=e.target.closest('[data-success]');if(!b)return;
 const v=skills[+b.dataset.success];locate(v.a,v.first,v.last)
});

function showLifetime(){
 document.body.classList.add('lifetime');
 document.title='ApexMovement · ⟦Lurch Profile|Lurch 档案⟧';
 document.querySelector('header h1').textContent=document.title;
 $('session').textContent='⟦All saved sessions with complete Lurches|历次已保存复盘中的完整 Lurch⟧';
 screen(true);
 if(!data.performance.actions){
  $('strength').innerHTML='<section class="emptyRoutes blankProfile">'+gridP('',true)+'<h2>⟦No complete Lurches yet|还没有完整的 Lurch 记录⟧</h2><p>⟦Start recording from the overlay menu. Save a review with a complete Lurch to see your profile.|在叠层窗口右键选择「启动录制」。保存包含完整 Lurch 的复盘后，重新打开档案即可查看。⟧</p><div class="row"><span>⟦Direction preference|方向偏好⟧</span><span>⟦Turn quality|换向质量⟧</span><span>⟦Strong sectors|擅长扇区⟧</span><span>⟦Strong routes|擅长路线⟧</span></div></section>';
  return
 }
 document.querySelector('.graphTop h1').textContent='⟦Overview|长期表现⟧';
}
