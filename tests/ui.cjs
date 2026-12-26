const {chromium}=require('playwright');
const assert=require('node:assert'), path=require('node:path'),{pathToFileURL}=require('node:url');
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.CHROME_PATH || undefined,headless:true,args:['--disable-gpu','--disable-background-networking']});
 try{
 const p=await browser.newPage({viewport:{width:1380,height:910}});
 p.setDefaultTimeout(3500);
 const errors=[];p.on('pageerror',e=>errors.push(String(e)));
 await p.goto(pathToFileURL(path.join(process.cwd(),'demo-en.html')).href);
 assert.equal(await p.getAttribute('html','lang'),'en');
 assert.equal(await p.innerText('.legend .effective'),'Active direction');
 assert.match(await p.innerText('#tapAdaptive'),/Adaptive rate.*40 ms/);
 await p.click('.rtHelp summary');
 assert.match(await p.innerText('.rtHelp'),/Rapid Trigger.*release travel.*reactivation distance.*shared setting/s);
 await p.click('.rtHelp summary');
 assert.equal(await p.innerText('[data-cause="null"] span'),'Direction cancellation');
 assert.equal(await p.innerText('#fireKeyPct'),'—');
 assert.match(await p.innerText('#fireKeyNote'),/No fire key presses/);
 assert.doesNotMatch(await p.content(),/[一-龥⟦⟧]|deadslide|slide boost|estimated slide gap/i);
 assert.equal(await p.innerText('#sgPeak'),'6 ms');
 await p.selectOption('#filter','front');
 assert.match(await p.innerText('#rotation'),/Front Rotation/);
 await p.selectOption('#filter','back');
 assert.match(await p.innerText('#rotation'),/Back Rotation/);
 await p.screenshot({path:path.join(process.cwd(),'english.png'),fullPage:true});
 console.log('PASS English default, localized rotations and English report data');
 await p.goto(pathToFileURL(path.join(process.cwd(),'demo.html')).href);
 assert.equal(await p.getAttribute('html','lang'),'zh-CN');
 assert.equal(await p.innerText('.legend .effective'),'生效方向');
 const frames=await p.evaluate(()=>{
   const sample=(rows,end)=>activeSpans({events:rows.map(([t,key,action,combo])=>({t,key,action,combo})),end},t=>t);
   return [
     sample([[-260,'A','held'],[0,'↓','wheel'],[30,'W','down'],[50,'W','up'],[55,'D','down'],
             [75,'D','up'],[90,'A','up'],[90,'A','down'],[103,'A','up']],200),
     sample([[10,'W','down'],[20,'↑','wheel'],[30,'S','down'],[50,'W','up'],
             [60,'↑','wheel'],[62,'↑','wheel'],[80,'S','up'],[100,'↑','wheel']],150),
     sample([[22,'↑','wheel','SW'],[22,'S','down'],[400,'A','down']],440)
   ];
 });
 assert.deepEqual(frames[0],{A:[[-260,55],[75,103]],D:[],W:[[30,50]],S:[],'↑':[]});
 assert.deepEqual(frames[1],{A:[],D:[],W:[[10,30]],S:[[50,55.5],[66.5,80]],'↑':[[92,108]]});
 assert.deepEqual(frames[2],{A:[[400,440]],D:[],W:[],S:[[26.5,440]],'↑':[]});
 for(const scale of [1,2,4,1]){
   await p.click('[data-z="'+scale+'"]');
   const outlines=await p.locator('#rail .activeSpan').evaluateAll(nodes=>nodes.map(node=>{
     const style=getComputedStyle(node);
     return [style.borderColor,style.pointerEvents,node.offsetWidth,node.parentElement.querySelector('.label').innerText];
   }));
   assert(outlines.length>0 && outlines.every(([c,events,w,k])=>c==='rgb(148, 244, 93)' && events==='none' && w>0 && ['W','A','S','D','滚轮↑'].includes(k)));
 }
 console.log('PASS active input outlines, independent axes, interrupted holds, wheel ticks and zoom');
 assert(await p.isHidden('#fireKeys'));
 assert.equal(await p.innerText('#tapPct'),'8.3%');
 assert.equal(await p.innerText('#sgCount'),'20 次');
 assert.equal(await p.innerText('#sgPeak'),'6 ms');
 assert.equal(await p.innerText('#sgRange'),'0 至 8 ms');
 await p.click('#sgReview summary');
 assert.equal(await p.innerText('#sgError'),'-6.94 至 +1.06 ms');
 await p.locator('#sgReview').screenshot({path:path.join(process.cwd(),'sg-review.png')});
 await p.fill('#sgHz','250');
 assert.equal(await p.innerText('#sgError'),'-4.00 至 +4.00 ms');
 assert.equal(await p.innerText('#sgChance'),'44.9%');
 assert.equal(await p.locator('#sgTools a').getAttribute('href'),'apexmovement://train/sg/2/ccw');
 await p.click('#sgReview summary');
 assert.match(await p.getAttribute('#tapStats','title'),/至少 2 次/);
 assert.match(await p.evaluate(()=>causes.blocked[1]),/至少 2 次/);
 assert.equal(await p.innerText('#tapCounts'),'1 次冲突 / 12 次尝试');
 assert.match(await p.innerText('#tapAdaptive'),/动态优化.*40 ms/);
 assert.match(await p.innerText('#tapHistory'),/学习中.*已排除疑似回正 0 次/);
 assert(await p.evaluate(()=>!('releaseBins' in data)&&document.querySelector('.rtHelp').previousElementSibling.querySelector('[data-cause="blocked"]')));
 await p.click('.rtHelp summary');
 assert.match(await p.innerText('.rtHelp'),/快速触发.*抬起复位.*共用.*再次触发/s);
 assert.equal(await p.locator('.rtHelp a').count(),0);
 await p.locator('#ranks').screenshot({path:path.join(process.cwd(),'rt-help.png')});
 await p.click('.rtHelp summary');
 await p.locator('#tapStats').screenshot({path:path.join(process.cwd(),'tap.png')});
 await p.selectOption('#scope','slice');
 assert.equal(await p.innerText('#tapPct'),'8.3%');
 await p.selectOption('#scope','all');
 assert.equal(await p.locator('header .trainMain').getAttribute('href'),'apexmovement://train/turn/2/ccw');
 assert(await p.evaluate(()=>{
   const before=ai;
   for(let j=0;j<list.length;j++){
     choose(j);
     const a=list[j],url=document.getElementById('followDrill').href;
     const target={D:{前旋:'2/ccw',后旋:'2/cw'},A:{前旋:'6/cw',后旋:'6/ccw'}}[a.origin]?.[a.spin];
     if(url!=='apexmovement://train/'+(target?'turn/'+target:'free/2/ccw'))return false;
   }
   choose(before);return true;
 }));
 assert.equal(await p.locator('header .drillLink').getAttribute('href'),'apexmovement://train/free/2/ccw');
 assert(await p.evaluate(()=>Array.from(document.querySelectorAll('[data-cause]')).every(b=>{
   const link=b.parentElement.querySelector('.drillLink');
   return link.href.startsWith('apexmovement://train/'+(b.dataset.cause.startsWith('angle')?'turn':'free')+'/');
 })));
 assert(await p.evaluate(()=>data.hasCombat && data.lurchCount===11 && data.firingLurchCount===2 && !('togetherMs' in data)));
 assert.equal(await p.locator('.ring').count(),1);
 assert(!((await p.innerText('body')).includes('开火时的 Lurch 参与度')));
 assert.deepEqual(await p.locator('#fireShare .ratio b').allTextContents(),['2','11']);
 await p.locator('#fireShare').screenshot({path:path.join(process.cwd(),'fire-ratio.png')});
 assert.deepEqual(await p.locator('.ring').allTextContents(),['18.2%']);
 assert(await p.evaluate(()=>motionTypes.every(k=>moveRows.some(q=>q.m.name===k))));
 assert(await p.evaluate(()=>rankData.every((r,i)=>{
  const pool=all,actionCount=all.length+moveRows.filter(q=>!q.a).length;
  const bad=pool.filter(a=>a.events.some(e=>e.issue in causes)),cnt=bad.filter(a=>a.events.some(e=>e.issue===r.key)).length;
  const labels=[...document.querySelectorAll('.cause')[i].querySelectorAll('em')].map(x=>x.innerText);
  return cnt===r.n && labels[0]===percentage(cnt,bad.length)&&labels[1]===percentage(cnt,actionCount);
 })));
 assert.equal(await p.locator('.prop').count(),2*await p.locator('.cause').count());
 assert.match(await p.innerText('#combat'),/开镜开火/);
 assert(!/水平鼠标|混合旋/.test(await p.innerText('body')));
 const chainColors=()=>p.locator('.attempt').evaluateAll(nodes=>nodes.map(n=>getComputedStyle(n).backgroundColor));
 const initial=await chainColors();
 assert(initial[0]===initial[1]&&initial[1]===initial[2]&&initial[2]!==initial[3]);
 await p.click('[data-a="1"]');assert.deepEqual(await chainColors(),initial);
 await p.selectOption('#filter','series');assert.deepEqual(await chainColors(),initial.slice(0,3));
 await p.selectOption('#filter','all');
 const badges=await p.evaluate(()=>{
   const sample={matched:true,priorKey:'↓',priorGap:400,events:[{key:'↓',action:'wheel'},{key:'A',state:'warn'}]};
   return [349,350,375,400,422,450,451].map(priorGap=>attemptBadge({...sample,priorGap})[1]).concat(
     attemptBadge({...sample,priorKey:'Space'})[1],
     attemptBadge({...sample,events:[{key:'Space',action:'down'},...sample.events]})[1],
     attemptBadge({...sample,events:[...sample.events,{state:'bad'}]})[1],
     attemptBadge({...sample,matched:false})[1]);
 });
 assert.deepEqual(badges,['满强度','连跳','连跳','连跳','连跳','连跳','满强度','满强度','满强度','冲突','连跳']);
 console.log('PASS wheel jump cadence boundaries, space, conflict and uncounted attempts');
 await p.locator('.layout').screenshot({path:path.join(process.cwd(),'review.png')});
 assert.equal(await p.locator('.slice').count(),4);assert.equal(await p.locator('.attempt').count(),4);
 assert.equal(await p.locator('#focus,#sub,#hint,#timing,#vectorReadout,details:not(#sgReview):not(.rtHelp)').count(),0);
 assert.match(await p.innerText('#title'),/右 → 左 · 前旋/);
 assert.equal(await p.locator('#angleList button').count(),0);
 assert.equal(await p.locator('#vectorSteps button').filter({hasText:'45°'}).count(),4);
 assert.equal(await p.innerText('.airTail'),'Air Strafe');
 await p.evaluate(()=>document.querySelector('#title').scrollIntoView({block:'start'}));
 await p.screenshot({path:path.join(process.cwd(),'combat.png')});
 assert.doesNotMatch(await p.content(),/deadslide|加速冷却|预计起滑间隔/i);
 assert.equal(await p.locator('[data-move]').count(),5);
 await p.click('[data-move="Slidejump"]');
 assert.match(await p.innerText('#moveItems'),/蹲后 250 ms 起跳/);
 await p.click('[data-move="Slidejump"]');
 console.log('PASS five movement categories without slide penalties');
 await p.click('[data-s="0"]');
 await p.click('#next');
 assert(await p.locator('#angleList .bad').count());
 await p.click('#angleList .bad');
 assert(await p.evaluate(()=>list[ai].events[selected].degrees>90));
 await p.click('[data-z="4"]');await p.selectOption('#type','issues');
 await p.locator('#entries tr').first().click();
 await p.selectOption('#filter','angleHigh');assert.equal(await p.locator('.attempt').count(),2);
 await p.selectOption('#filter','back');assert.equal(await p.locator('.attempt').count(),1);
 assert.equal(await p.locator('#angleList .warn').count(),1);
 assert(await p.evaluate(()=>list[0].path.every(q=>Math.cos(q.angle*Math.PI/180)<=1e-8)));
 const labels=await p.locator('#rail .label').allTextContents();
 assert(labels.includes('空格')&&labels.includes('滚轮↓')&&labels.includes('滚轮↑')&&labels.includes('W')&&!labels.includes('鼠标 5'));
 await p.selectOption('#type','keys');
 assert.match(await p.innerText('#entries'),/空格 按下/);
 assert.match(await p.innerText('#entries'),/空格 松开/);
 assert.equal(await p.locator('.track').filter({hasText:'空格'}).locator('button:not(.wheel)').count(),1);
 assert.equal(await p.locator('.track').filter({hasText:'滚轮↓'}).locator('button').count(),0);
 await p.selectOption('#filter','front');assert.equal(await p.locator('.attempt').count(),1);
 assert(await p.evaluate(()=>list[0].path.every(q=>Math.cos(q.angle*Math.PI/180)>=-1e-8)));
 await p.click('[data-s="1"]');assert.match(await p.innerText('#title'),/右 → 左 · 前旋/);
 assert(await p.evaluate(()=>list[ai].path.some(q=>Math.cos(q.angle*Math.PI/180)<-0.6)));
 assert.equal(await p.locator('#angleList button').count(),0);
 await p.evaluate(()=>document.querySelector('#title').scrollIntoView({block:'start'}));
 await p.screenshot({path:path.join(process.cwd(),'cross.png')});
 await p.click('[data-s="3"]');await p.selectOption('#filter','series');assert(await p.locator('#empty').isVisible());
 await p.setViewportSize({width:850,height:790});await p.click('[data-s="0"]');
 await p.selectOption('#filter','all');await p.selectOption('#type','keys');
 await p.keyboard.press('ArrowRight');
 await p.selectOption('#scope','slice');await p.click('[data-s="3"]');
 assert.match(await p.innerText('#rankNote'),/1 次尝试/);
 assert(!/NaN|Infinity/.test(await p.innerText('#windows')));
 await p.selectOption('#scope','all');
 await p.click('[data-s="0"]');await p.selectOption('#fromDir','D');await p.selectOption('#toDir','A');
 assert(await p.evaluate(()=>list.length>0&&list.every(a=>a.origin==='D'&&a.finish==='A')));
 await p.click('[data-series="0"]');assert.equal(await p.locator('[data-step]').count(),3);
 await p.click('[data-step="2"]');assert.match(await p.innerText('#sequence'),/3 \/ 3/);
 await p.selectOption('#filter','series');assert.equal(await p.locator('.attempt').count(),3);
 await p.click('#vectorSteps button:last-child');assert(await p.evaluate(()=>selected===list[ai].path.at(-1).index));
 assert.equal(await p.innerText('[data-cause="null"] span'),'方向抵消');
 await p.click('[data-cause="null"]');
 assert.match(await p.innerText('#entries .hot'),/方向抵消 · S \+ 上滚 W/);
 await p.selectOption('#filter','null');
 assert(await p.evaluate(()=>list.length>0 && list.every(a=>a.events.some(e=>e.issue==='null'))));
 console.log('PASS direction cancellation ranking, event navigation and filter');
 for(const key of ['angle90','angleHigh','blocked']){
  await p.click('[data-cause='+key+']');assert.equal(await p.evaluate(()=>list[ai].events[selected].issue),key);
 }
 await p.click('[data-time=outside]');assert(await p.evaluate(()=>list[ai].events[selected].t>=400));
 await p.click('[data-time=double]');assert(await p.evaluate(()=>selected===list[ai].forwardRuns[1]));
 for(const mode of ['pulse','wheel','valid','turn']){await p.selectOption('#basis',mode);assert(!/NaN|Infinity/.test(await p.innerText('#windows')))}
 const recent=require('fs').readdirSync(path.join(process.cwd(),'Recordings')).filter(f=>f.endsWith('html')).sort().reverse().find(f=>{
   const doc=require('fs').readFileSync(path.join(process.cwd(),'Recordings',f),'utf8');
   if(!doc.includes('<script id="data" type="application/json">'))return false;
   const data=JSON.parse(doc.split('<script id="data" type="application/json">')[1].split('</script>')[0]);
   return data.hasCombat && data.hasTapStats && data.lurchCount===0 && data.sgCounts && !data.sgCounts.some(Boolean) && !data.slices.some(s=>s.attempts.length);
 });
 assert(recent,'run tests/run.ps1 -Desktop to generate an empty recording');
 await p.goto(pathToFileURL(path.join(process.cwd(),'Recordings',recent)).href);
 assert(await p.locator('#empty').isVisible());
 assert.equal(await p.innerText('#tapPct'),'—');
 assert.equal(await p.innerText('#sgChance'),'—');
 const sgFile=require('fs').readdirSync(path.join(process.cwd(),'Recordings')).sort().reverse().find(f=>{
    const doc=require('fs').readFileSync(path.join(process.cwd(),'Recordings',f),'utf8');
    return doc.includes('"sgFps":240') && doc.includes('"sgJump":"J"');
 });
 assert(sgFile);
 await p.goto(pathToFileURL(path.join(process.cwd(),'Recordings',sgFile)).href);
 assert.match(await p.textContent('#sgNote'),/每格 1 ms/);
 assert.equal(await p.innerText('#sgCount'),'6 次');
 assert.equal(await p.innerText('#sgPeak'),'4 ms');
 assert.equal(await p.innerText('#sgChance'),'32.0%');
 console.log('PASS SG recording, same-ms and inverted order, empty sets, FPS recalculation');
 assert.deepEqual(await p.locator('.ring').allTextContents(),['—']);
 assert.equal(await p.innerText('#fireKeyPct'),'—');
 assert.match(await p.innerText('#fireKeyNote'),/绑定开火副键/);
 const dir=path.join(process.cwd(),'Recordings');
 const fireFile=require('fs').readdirSync(dir).find(f=>f.endsWith('.html') &&
    require('fs').readFileSync(path.join(dir,f),'utf8').includes('"secondaryFirePresses":3'));
 assert(fireFile);
 await p.goto(pathToFileURL(path.join(dir,fireFile)).href);
 assert.equal(await p.innerText('#fireKeyPct'),'75.0%');
 assert.equal(await p.evaluate(()=>$('fireKeyFill').style.width),'75%');
 assert.equal(await p.innerText('#fireShare .ring'),'—');
 console.log('PASS optional secondary fire share, no Lurch, unbound, disabled and no input');
 assert.equal(errors.length,0);console.log('PASS report navigation, zoom, filtering, empty recording');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
