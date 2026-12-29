// Misafir ana sayfası: top servisle girer, başlığın noktası olur ve sayfa kaydırıldıkça
// ".spot" duraklarının üstünde sekerek kayıt düğmesine iner. Duraklar HTML sırasıyla gezilir.
// GuestHome.razor tarafından çağrılır; dönen nesnenin dispose() metodu her şeyi durdurur.
export function start(page,dotnet){
const $=s=>page.querySelector(s),$$=s=>[...page.querySelectorAll(s)];
const still=matchMedia('(prefers-reduced-motion:reduce)').matches;

const shake=()=>{const L=$$('h1 i');L.reverse().forEach((l,k)=>l.animate([{transform:'none'},{transform:`translateY(${10-k*.4}px) rotate(${k%2?3:-3}deg)`},{transform:'translateY(-4px)'},{transform:'none'}],{duration:420,delay:k*22,easing:'ease-out'}))};

// file
let sag=0,sv=0;
const tape=()=>{const w=innerWidth;$('.gh-tape').setAttribute('d',`M0 8Q${w/4} 8 ${w/2} ${8+sag}T${w} 8`)};

// topun yolu
let spots=[];const ball=$('.gh-ball'),sh=$('.gh-shadow'),seam=$('.gh-seam');
let K=[],vh=innerHeight,p=scrollY,at=-1,lx=0,ly=0,sq=0,hop=0,hv=0,spin=0,intro=null,dirty=true;
function measure(){
  vh=innerHeight;spots=$$('.spot');
  const top=page.getBoundingClientRect().top+scrollY,max=Math.max(1,document.documentElement.scrollHeight-vh);
  K=spots.map(e=>{let x=e.offsetWidth/2,y=e.offsetHeight/2,n=e;while(n&&n!==page){x+=n.offsetLeft;y+=n.offsetTop;n=n.offsetParent}
    return{e,x,y,r:e.offsetWidth}});
  const g=vh*.17;K.forEach((k,i)=>k.s=i?Math.max(k.y+top-vh*.56,K[i-1].s+g):0);
  const z=K.length-1;K[z].s=Math.min(max,Math.max(K[z].y+top-vh*.6,0));
  for(let i=z-1;i>0;i--)K[i].s=Math.min(K[i].s,K[i+1].s-g*.8);
  const a=K[z],f=$('.gh-flood'),e=$('.gh-end');f.style.left=a.x-10+'px';f.style.top=a.y-e.offsetTop-10+'px';
  f.dataset.k=Math.hypot(Math.max(a.x,innerWidth-a.x),e.offsetHeight)/10;
  tape();dirty=false;
}
const ease=t=>t*t*(3-2*t),mix=(a,b,t)=>a+(b-a)*t;
function where(s){
  let i=0;while(i<K.length-2&&s>=K[i+1].s)i++;
  const a=K[i],b=K[i+1],t=Math.min(1,Math.max(0,((s-a.s)/(b.s-a.s)-.14)/.72));
  const up=4*t*(1-t),H=Math.min(vh*.3,70+Math.hypot(b.x-a.x,b.y-a.y)*.22);
  return{x:mix(a.x,b.x,t),g:mix(a.y,b.y,ease(t)),h:H*up,r:mix(a.r,b.r,t),k:t<=0?i:t>=1?i+1:-1};
}
function dust(x,y,c){for(let i=0;i<11;i++){const d=document.createElement('span');d.className='d';d.style.cssText=`left:${x}px;top:${y}px;background:${c}`;page.append(d);
  const a=Math.PI*(1+i/10),v=26+Math.random()*44;d.animate([{transform:'none',opacity:.95},{transform:`translate(${Math.cos(a)*v}px,${Math.sin(a)*v*.7}px) scale(.3)`,opacity:0}],{duration:480+Math.random()*260,easing:'cubic-bezier(.1,.7,.4,1)'}).onfinish=()=>d.remove()}}
function kick(el,c){if(!el)return;el.classList.remove(c);void el.offsetWidth;el.classList.add(c)}
function land(i){
  const k=K[i],e=k.e;sq=1;e.classList.add('on');
  if(e.classList.contains('gh-dot'))return shake();
  if(e.closest('.gh-steps')){dust(k.x,k.y+k.r*.4,'#f0a47c');kick(e.nextElementSibling,'hop')}
  else if(e.closest('.gh-net'))sv=9;
  else if(e.closest('.racket'))kick(e.closest('.racket'),'swing');
  else if(e.closest('.gh-types')){const a=e.closest('.pic');a.classList.add('hit');setTimeout(()=>a.classList.remove('hit'),380);dust(k.x,k.y+k.r*.4,'#ffffffbb')}
}
function won(v){$('.gh-end').classList.toggle('won',v);$('.gh-flood').style.transform=v?`scale(${$('.gh-flood').dataset.k})`:'scale(0)'}
function draw(x,g,h,r){
  const vx=x-lx,vy=g-h-ly;lx=x;ly=g-h;spin+=vx*.9+vy*.25;
  const v=Math.min(.34,Math.hypot(vx,vy)/150),a=Math.atan2(vy,vx),lift=1+h/vh*.9,s=r/100*lift;
  ball.style.transform=`translate(${x}px,${g-h+sq*r*.14}px) rotate(${a}rad) scale(${s*(1+v)},${s*(1-v*.6)}) rotate(${-a}rad) scale(${1+sq*.26},${1-sq*.28})`;
  seam.setAttribute('transform',`rotate(${spin} 50 50)`);
  sh.style.transform=`translate(${x+h*.18}px,${g+r*.44}px) scale(${r/100*(1+h/260)},${r/420})`;sh.style.opacity=Math.max(.12,.85-h/330);
}
const S=()=>{const c=$('.gh-hero').offsetHeight,d=K[0];return[[innerWidth*1.06,c*.16,20],[innerWidth*(innerWidth<760?.62:.6),c*.8,30],[d.x,d.y,d.r]]};
let raf=0,dead=false,bounced=false;
function frame(now){
  if(dead)return;
  if(dirty)measure();
  if(intro!==null){
    if(!intro)intro=now;const t=(now-intro)/1000,[A,B,C]=S();
    if(scrollY>60||t>1.35){intro=null;p=scrollY;if(scrollY<=60){at=0;land(0)}}
    else if(t<.5){const u=t/.5;draw(mix(A[0],B[0],u),B[1],(B[1]-A[1])*(1-u*u),mix(A[2],B[2],u))}
    else{if(!bounced){bounced=true;sq=1;dust(B[0],B[1]+12,'#f0a47c')}
      const u=(t-.5)/.85,H=Math.min(vh*.36,B[1]*.5),y=mix(B[1],C[1],u)-H*4*u*(1-u)*(1-u*.55);draw(mix(B[0],C[0],u),mix(B[1],C[1],u),mix(B[1],C[1],u)-y,mix(B[2],C[2],u))}
  }else{
    const d=scrollY-p;p=Math.abs(d)<.3?scrollY:p+d*.16;
    const o=where(p);
    if(hop||hv){hv-=1.1;hop=hop+hv;if(hop<=0){hop=0;if(Math.abs(hv)>5){hv=-hv*.6;sq=.7}else hv=0}}
    draw(o.x,o.g,o.h+hop,o.r);
    if(o.k>=0&&o.k!==at){at=o.k;land(at);won(at===K.length-1)}else if(o.k<0&&at===K.length-1){at=-1;won(false)}else if(o.k<0)at=-1;
  }
  sq*=.84;if(sq<.01)sq=0;
  if(sv||Math.abs(sag)>.2){sv+=-sag*.12;sv*=.92;sag+=sv;if(Math.abs(sag)+Math.abs(sv)<.3)sag=sv=0;tape()}
  raf=requestAnimationFrame(frame);
}
function rest(){measure();const k=K[0];lx=k.x;ly=k.y;draw(k.x,k.y,0,k.r);spots.forEach(e=>e.classList.add('on'))}

// Topa (yakınına) dokununca zıplar; bağlantı ve düğmelerin tıklamasını engellemez.
const onClick=e=>{
  if(still||intro!==null||hop||e.target.closest('a,button'))return;
  const r=ball.getBoundingClientRect();
  if(Math.hypot(e.clientX-r.x-r.width/2,e.clientY-r.y-r.height/2)<Math.max(32,r.width*.7))hv=17;
};
page.addEventListener('click',onClick);
// Eğitmenler sonradan yüklenince ya da pencere boyutu değişince duraklar yeniden ölçülür.
const ro=new ResizeObserver(()=>{dirty=true;if(still)rest()});
ro.observe(page);
Promise.race([document.fonts.ready,new Promise(r=>setTimeout(r,1200))]).then(()=>{
  if(dead)return;
  measure();ball.style.visibility=sh.style.visibility='visible';
  if(still)return rest();
  if(scrollY<60){intro=0;const a=S()[0];lx=a[0];ly=a[1]}
  raf=requestAnimationFrame(frame);
});

// Eğitmenler bölümüne, topun duraklarda sektiği görülecek hızda kayar. Ziyaretçi dokununca bırakır.
let gliding=0;
function toTeam(){
  const el=$('.gh-team');if(!el)return;
  const bar=parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--appbar-h'))||64;
  const from=scrollY,to=from+el.getBoundingClientRect().top-bar,h=el.querySelector('h2');
  const done=()=>{gliding=0;h.focus({preventScroll:true})};
  cancelAnimationFrame(gliding);
  if(still){scrollTo(0,to);return done()}
  const stop=()=>{cancelAnimationFrame(gliding);gliding=0;off()};
  const ev=['wheel','touchstart','keydown'],off=()=>ev.forEach(n=>removeEventListener(n,stop));
  ev.forEach(n=>addEventListener(n,stop,{passive:true}));
  let t0;const step=now=>{t0??=now;const t=Math.min(1,(now-t0)/1900);scrollTo({top:mix(from,to,ease(t)),behavior:'instant'});
    if(t<1)gliding=requestAnimationFrame(step);else{off();done()}};
  gliding=requestAnimationFrame(step);
}

// Kayıt / giriş paneli: top büyüyüp ekranı kaplar, form kartı arkasından gelir.
let panel=null,back=null,closing=false;
const q=s=>panel.querySelector(s);
const play=(el,k,o)=>still?Promise.resolve():el.animate(k,{fill:'both',...o}).finished.catch(()=>{});
function lock(on){document.documentElement.style.overflow=on?'hidden':'';page.inert=on;ball.style.visibility=sh.style.visibility=on?'hidden':'visible'}
// Topun panel içindeki yeri; ekranda değilse alt ortadan çıkar.
function origin(){
  const b=ball.getBoundingClientRect(),o=panel.getBoundingClientRect(),x=b.x+b.width/2-o.x,y=b.y+b.height/2-o.y;
  const on=y>0&&y<o.height&&x>0&&x<o.width;
  return{x:on?x:o.width/2,y:on?y:o.height+30,r:on?b.width/2:20,w:o.width,h:o.height};
}
function flood(o,open){
  const R=Math.hypot(o.w,o.h)/2+20,cx=o.w/2,cy=o.h/2;
  const small={clipPath:`circle(${o.r}px at ${o.x}px ${o.y}px)`},big={clipPath:`circle(${R}px at ${cx}px ${cy}px)`};
  const s1={transform:`translate(${o.x}px,${o.y}px) scale(${o.r/50}) rotate(0deg)`},s2={transform:`translate(${cx}px,${cy}px) scale(${R/50}) rotate(140deg)`};
  const t={duration:open?620:480,easing:open?'cubic-bezier(.6,0,.75,.35)':'cubic-bezier(.2,.65,.3,1)'};
  return Promise.all([play(q('.ga-bg'),open?[small,big]:[big,small],t),play(q('.ga-fly'),open?[s1,s2]:[s2,s1],t),
    play(q('.ga-fly'),open?[{opacity:1},{opacity:1,offset:.8},{opacity:0}]:[{opacity:0},{opacity:1,offset:.2},{opacity:1}],{duration:t.duration})]);
}
async function openPanel(el){
  panel=el;closing=false;back=document.activeElement;
  const o=origin();lock(true);
  history.pushState({...history.state,ghPanel:true},'',location.href);
  const card=q('.ga-card'),b=q('.ga-ball');card.style.opacity=b.style.opacity=still?1:0;
  el.style.visibility='visible';
  await flood(o,true);if(panel!==el||closing)return;
  play(card,[{opacity:0,transform:'translateY(70px)'},{opacity:1,transform:'none'}],{duration:420,easing:'cubic-bezier(.2,.9,.3,1)'});
  play(b,[{opacity:1,transform:'translateY(-60vh)',easing:'cubic-bezier(.5,0,.9,.6)'},{transform:'none',offset:.45,easing:'cubic-bezier(.1,.5,.5,1)'},{transform:'translateY(-46px)',offset:.68,easing:'cubic-bezier(.5,0,.9,.5)'},{transform:'none',offset:.86,easing:'ease-out'},{transform:'translateY(-9px)',offset:.93,easing:'ease-in'},{opacity:1,transform:'none'}],{duration:900,delay:180});
  focusForm();
}
// Alan değil kart odaklanır: telefonda klavye açılmaz, boş alandan çıkınca hemen uyarı görünmez.
function focusForm(){q('.ga-card').focus({preventScroll:true})}
async function flip(out){
  if(!panel)return;
  const t={duration:out?190:340,easing:out?'ease-in':'cubic-bezier(.2,1.3,.4,1)'},P='perspective(1400px) ';
  if(out){
    play(q('.ga-ball'),[{opacity:1,transform:'none',easing:'cubic-bezier(.1,.6,.5,1)'},{opacity:1,transform:'translateY(-64px) rotate(180deg)',easing:'cubic-bezier(.5,0,.9,.4)'},{opacity:1,transform:'rotate(360deg)'}],{duration:620});
    await play(q('.ga-card'),[{opacity:1,transform:P+'rotateY(0)'},{opacity:1,transform:P+'rotateY(90deg)'}],t);
  }else{
    q('.ga-scroll').scrollTop=0;
    await play(q('.ga-card'),[{opacity:1,transform:P+'rotateY(-90deg)'},{opacity:1,transform:P+'rotateY(0)'}],t);
    // Dönüşüm bırakılırsa tarih seçici gibi açılır kutular yanlış konumlanabilir.
    q('.ga-card').getAnimations().forEach(a=>a.cancel());q('.ga-card').style.opacity=1;focusForm();
  }
}
// Kapatma her zaman geçmişten geçer; böylece telefonun geri tuşu da yalnızca paneli kapatır.
function requestClose(){if(panel&&!closing)history.back()}
async function closePanel(){
  if(!panel||closing)return;closing=true;const el=panel;
  play(q('.ga-ball'),[{opacity:1},{opacity:0}],{duration:120});
  await play(q('.ga-card'),[{opacity:1,transform:'none'},{opacity:0,transform:'translateY(50px)'}],{duration:170,easing:'ease-in'});
  if(panel!==el)return;
  await flood(origin(),false);
  if(panel!==el)return;
  el.style.visibility='hidden';panel=null;closing=false;lock(false);hv=still?0:12;
  back?.isConnected&&back.focus({preventScroll:true});
  dotnet.invokeMethodAsync('PanelClosed');
}
let ghost=false; // ileri tuşuyla, paneli kapanmış geçmiş kaydına dönüldü
const onPop=e=>{
  const mine=e.state?.ghPanel;
  if(panel){e.stopImmediatePropagation();closePanel()}
  else if(mine||(ghost&&location.pathname==='/'))e.stopImmediatePropagation();
  ghost=!!mine;
};
const onKey=e=>{if(e.key==='Escape'&&panel&&!document.querySelector('.mud-popover-open'))requestClose()};
window.guestPanelPop=onPop;addEventListener('keydown',onKey);

return{toTeam,openPanel,flip,requestClose,dispose(){
  dead=true;cancelAnimationFrame(raf);cancelAnimationFrame(gliding);ro.disconnect();page.removeEventListener('click',onClick);
  if(window.guestPanelPop===onPop)delete window.guestPanelPop;
  removeEventListener('keydown',onKey);
  panel=null;document.documentElement.style.overflow='';
}};
}
