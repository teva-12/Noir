const topBar=document.querySelector('header')
let lastY=0,scrollPending=false
if(!catalog&&window.IntersectionObserver){
 const ribbon=document.querySelector('.ribbon')
 new IntersectionObserver(([entry])=>ribbon.classList.toggle('offscreen',!entry.isIntersecting),{rootMargin:'90px'}).observe(ribbon)
}
window.addEventListener('scroll',()=>{
 if(scrollPending)return
 scrollPending=true
 requestAnimationFrame(()=>{
 scrollPending=false
 const y=Math.max(0,Math.min(scrollY,document.documentElement.scrollHeight-innerHeight))
 if(document.querySelector('dialog[open]')){lastY=y;return}
 if(y>topBar.offsetHeight&&Math.abs(y-lastY)<8)return
 topBar.classList.toggle('away',y>topBar.offsetHeight&&y>lastY)
 lastY=y
 })
},{passive:true})
topBar.addEventListener('focusin',()=>topBar.classList.remove('away'))

const notice=document.createElement('div')
notice.className='added'
notice.innerHTML='<span role="status"></span><button>View bag →</button>'
document.body.append(notice)
let timeout
function hideNotice(){notice.classList.remove('visible')}
notice.querySelector('button').onclick=()=>{hideNotice();showBag()}
function quickAdd(n,button){
 if(!inStock(n))return
 bag[n]=(bag[n]||0)+1
 Finish.added([n],button)
 syncBag()
 const hint=groups.wallets.includes(n)?promptSaving(complements(bag)):''
 notice.firstChild.textContent='✓ '+byId(n)[3]+' added'+(hint?'\n'+hint:' · '+bag[n]+' in bag')
 notice.classList.add('visible')
 clearTimeout(timeout)
 timeout=setTimeout(hideNotice,hint?5000:3100)
}
document.addEventListener('click',e=>{if(!e.target.closest('.quick,.added'))hideNotice()},true)

const historyShelf=document.createElement('section')
historyShelf.className='history'
historyShelf.setAttribute('aria-label','Recently Viewed')
el('collection').after(historyShelf)
let recent=[]
try{const ids=JSON.parse(localStorage.noirViewed);if(Array.isArray(ids))recent=[...new Set(ids.filter(byId))].slice(0,6)}catch{}
function remember(n){
 recent=n?[n,...recent.filter(id=>id!==n)].slice(0,6):[]
 try{localStorage.noirViewed=JSON.stringify(recent)}catch{}
 drawRecent()
}
function drawRecent(){
 if(!catalog){historyShelf.hidden=true;return}
 const shown=el("available95").checked?recent.filter(inStock):recent
 historyShelf.hidden=!shown.length
 historyShelf.innerHTML=shown.length?`<div class="row"><h2>Recently Viewed</h2><button onclick="remember()">Clear</button></div>
 <div class="past">${shown.map(id=>`<article><button class="view" onclick="openWallet(${id})">${plate(byId(id))}<h3>${byId(id)[3]}</h3>${price(id)}</button>${inStock(id)?`<button class="quick" aria-label="Quick add ${byId(id)[3]}" onclick="quickAdd(${id},this)">${bagIcon} Quick Add</button>`:'<div class="sold">Out of stock</div>'}</article>`).join('')}</div>`:''
 enhance(historyShelf)
}
drawRecent()

for(const panel of [drawer,bagBox]){
 const sign=panel===drawer?-1:1
 let start,drag=0
 function finish(commit){
   const close=commit&&drag>Math.min(85,panel.clientWidth*.22)
   const distance=drag;start=null;drag=0
   panel.classList.remove("dragging")
   panel.style.translate=''
   if(close){panel.classList.add("dragging");panel.style.setProperty("--drag",sign*distance+"px");dismiss(panel)}
 }
 panel.addEventListener('touchstart',e=>{
   finish(false)
   if(e.touches.length===1&&panel.contains(e.target))start=e.touches[0]
 },{passive:true})
 panel.addEventListener('touchmove',e=>{
   if(!start)return
   const t=e.touches[0],dx=sign*(t.clientX-start.clientX),dy=Math.abs(t.clientY-start.clientY)
   if(!drag&&(dy>9&&dy>dx||dx< -9))return finish(false)
   if(dx<9&&!drag)return
   if(e.cancelable)e.preventDefault()
   drag=Math.max(0,dx)
   panel.classList.add("dragging")
   panel.style.translate=sign*drag+'px'
 },{passive:false})
 panel.addEventListener('touchend',()=>finish(true))
 panel.addEventListener('touchcancel',()=>finish(false))
 panel.addEventListener("close",()=>{panel.style.removeProperty("--drag");finish(false)})
}

function pinch(box,full=false){
 const img=box.querySelector('img'),rail=box.closest('.slides')
 let scale=1,x=0,y=0,origin,ignore=0
 const clamp=(v,m)=>Math.max(-m,Math.min(m,v))
 function draw(){
   x=clamp(x,box.clientWidth*(scale-1)/2)
   y=clamp(y,box.clientHeight*(scale-1)/2)
   img.style.transform='translate('+x+'px,'+y+'px) scale('+scale+')'
   box.classList.toggle('magnified',scale>1)
   if(rail)rail.style.overflowX=scale>1?'hidden':''
 }
 box.resetPhoto=()=>{scale=1;x=y=0;draw()}
 function point(list){
   const a=list[0],b=list[1]||a,r=box.getBoundingClientRect()
   return {x:(a.clientX+b.clientX)/2-r.left-r.width/2,y:(a.clientY+b.clientY)/2-r.top-r.height/2,d:Math.hypot(a.clientX-b.clientX,a.clientY-b.clientY)||1}
 }
 function begin(e){
   origin=e.touches.length>=2||scale>1?{...point(e.touches),scale,x0:x,y0:y}:null
   if(e.touches.length>=2&&e.cancelable)e.preventDefault()
 }
 box.addEventListener('touchstart',begin,{passive:false})
 box.addEventListener('touchmove',e=>{
   if(!origin)return
   if(e.cancelable)e.preventDefault()
   const p=point(e.touches)
   scale=Math.min(4,Math.max(1,origin.scale*p.d/origin.d))
   x=p.x-(origin.x-origin.x0)*scale/origin.scale
   y=p.y-(origin.y-origin.y0)*scale/origin.scale
   ignore=Date.now()+350
   draw()
 },{passive:false})
 box.addEventListener('touchend',e=>{
   if(e.touches.length)begin(e)
   else{origin=null;if(scale<1.06)box.resetPhoto()}
 })
 box.addEventListener('touchcancel',()=>{origin=null;box.resetPhoto()})
 box.addEventListener('click',e=>{
   if(Date.now()<ignore){e.stopImmediatePropagation();return}
   if(scale>1){e.stopImmediatePropagation();box.resetPhoto();return}
   if(full){
     const p=point([e]);scale=2.5;x=p.x*(1-scale);y=p.y*(1-scale);draw()
   }
 },true)
 if(full)box.onkeydown=e=>{if(['Enter',' '].includes(e.key)){e.preventDefault();box.dispatchEvent(new MouseEvent('click',{clientX:innerWidth/2,clientY:innerHeight/2}))}}
}
