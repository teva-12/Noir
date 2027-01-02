// render() replaces the whole page, so this is mounted again after every render. The intro plays only the first time.
let arrivalPlayed=false,arrivalAbort=null
function mountArrival(){
 arrivalAbort?.abort()
 arrivalAbort=new AbortController()
 const {signal}=arrivalAbort
 const scene=document.querySelector('.arrival')
 if(catalog||!scene||!window.PointerEvent||!CSS.supports('width','1cqh')||!CSS.supports('clip-path','polygon(0 0,100% 0,100% 100%)'))return
 const reduced=matchMedia('(prefers-reduced-motion: reduce)')
 const mobile=matchMedia('(max-width:760px)')
 const flight=scene.querySelector('.flight')
 const wallets=[...flight.querySelectorAll('.case')]
 let active=null, opened=null
 function warm(wallet){
   const file=wallet===wallets[0]?'essentials-v38.webp':'moon-interior76.webp'
   if(wallet.classList.contains('readyInside'))return
   wallet.classList.add('readyInside')
   for(const src of ['filled-case.webp',file]){
     const img=new Image()
     img.decoding='async';img.fetchPriority='low';img.src=src
     img.decode?.().catch(()=>{})
   }
 }
 function queueInteriors(){
   if(navigator.connection?.saveData||document.hidden||scene.getBoundingClientRect().bottom<0)return
   wallets.forEach(warm)
 }
 scene.removeAttribute('aria-hidden')
 // Short, damped metal impacts. Create the audio context only after a gesture.
 const Engine=window.AudioContext||window.webkitAudioContext
 const sound=document.createElement('button')
 let muted=false, audio, pending
 try{muted=localStorage.getItem('noirMute')==='1'}catch{}
 function soundIcon(){
   sound.title=muted?'Enable wallet sounds':'Mute wallet sounds'
   sound.setAttribute('aria-label',sound.title)
   sound.innerHTML='<svg viewBox="0 0 24 24" width="19" height="19" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.6" aria-hidden="true"><path d="M3 9h4l5-4v14l-5-4H3Z"/><path d="'+(muted?'M16 10l5 5m0-5-5 5':'M16 9q3 3 0 6m3-9q5 6 0 12')+'"/></svg>'
 }
 sound.className='soundToggle'
 soundIcon()
// The sound toggle is not shown; the impact sounds only play after the visitor drags a wallet.
 function unlock(){
   if(!Engine||muted)return
   try{
     audio??=new Engine()
     if(audio.state!=='running')audio.resume().catch(()=>{})
   }catch{}
 }
 function strike(opening){
   clearTimeout(pending)
   if(!Engine||muted)return
   unlock()
   const play=()=>{
     if(!audio||muted||document.hidden||audio.state!=='running')return
     const rate=audio.sampleRate
     const buf=audio.createBuffer(1,Math.ceil(rate*.14),rate)
     const samples=buf.getChannelData(0)
     function impact(start,level,pitch){
       let prev=0
       for(let i=Math.round(rate*start);i<samples.length;i++){
         const t=i/rate-start,phase=Math.PI*2*pitch*t
         const noise=Math.random()*2-1
         const tap=(noise-prev)*Math.exp(-t*620)
         prev=noise
         samples[i]+=level*(tap*.43+Math.sin(phase*1170)*Math.exp(-t*126)*.6+
           Math.sin(phase*2647)*Math.exp(-t*65)*.32+Math.sin(phase*4331)*Math.exp(-t*102)*.16)
       }
     }
     impact(0,opening ? 0.066:.038,opening?1.05:1.18)
     impact(opening ? 0.024:.014,opening ? 0.039:.092,opening?1.22:.83)
     const source=audio.createBufferSource()
     source.buffer=buf
     source.connect(audio.destination)
     source.start()
   }
   pending=setTimeout(play,reduced.matches?0:opening?105:465)
 }
 sound.onclick=()=>{
   muted=!muted
   clearTimeout(pending)
   try{localStorage.setItem('noirMute',muted?'1':'0')}catch{}
   soundIcon()
   if(!muted)unlock()
 }
 const close=document.createElement('button')
 close.className='foldBack'
 close.setAttribute('aria-label','Close wallet')
 close.hidden=true
 flight.append(close)
 const hint=document.createElement('span')
 hint.className='walletHint'
 hint.textContent='Tap to open · Drag to explore'
 const offer=document.createElement('div')
 offer.className='heroPurchase'
 offer.hidden=true
 offer.innerHTML='<div aria-live="polite"><strong></strong><span></span></div><button type="button">Shop this design</button>'
 scene.append(hint,offer)
 const shop=offer.querySelector('button')
 const designId=wallet=>wallet===wallets[0]?15:5
 shop.onclick=()=>{
   if(!opened)return
   const id=designId(opened)
   opened.querySelector('.grip').focus({preventScroll:true})
   toggle(opened)
   openWallet(id)
 }
 function toggle(wallet){
   const opening=opened!==wallet
   if(!wallet)return
   if(opened){
     opened.classList.remove('unfold')
     const last=opened
     if(!reduced.matches){
       last.classList.add('folding')
       clearTimeout(last.foldTimer)
       last.foldTimer=setTimeout(()=>last.classList.remove('folding'),790)
     }
     opened.querySelector('.grip').setAttribute('aria-expanded','false')
   }
   opened=opening?wallet:null
   flight.classList.toggle('viewing',opening)
   close.hidden=!opening
   hint.hidden=true
   offer.hidden=!opening
   wallets.forEach(item=>item.querySelector('.grip').tabIndex=opening&&item!==wallet?-1:0)
   if(opening){
     warm(wallet)
     wallet.classList.remove("folding")
     wallet.classList.add("unfold")
     wallet.querySelector(".grip").setAttribute("aria-expanded","true")
     const id=designId(wallet)
     offer.querySelector('strong').textContent=byId(id)[3]
     offer.querySelector('span').textContent=money(unitPrice(id))
   }
   strike(opening)
 }
 let closePress=false
 close.onpointerdown=()=>{closePress=true}
 close.onpointercancel=()=>{closePress=false}
 close.onclick=e=>{
   if(opened&&(closePress||e.detail===0))toggle(opened)
   closePress=false
 }
 document.addEventListener('keydown',e=>{if(e.key==='Escape'&&opened)toggle(opened)},{signal})
 document.addEventListener('pointerdown',e=>{if(opened&&!scene.contains(e.target))toggle(opened)},{signal})

 function release(e){
   if(!active||(e?.pointerId!=null&&e.pointerId!==active.id))return
   const {id,grip,layers,x,y,moved}=active
   const tap=e?.type==='pointerup'&&!moved&&Math.hypot(e.clientX-x,e.clientY-y)<12
   active=null
   if(grip.hasPointerCapture(id))grip.releasePointerCapture(id)
   for(const layer of layers){
     layer.classList.remove('held')
     layer.style.removeProperty('transform')
   }
   if(tap){closePress=false;toggle(layers[0])}
   grip.cleanup=setTimeout(()=>layers.forEach(layer=>layer.classList.remove('raised')),410)
 }
 for(const wallet of wallets){
   const shadow=wallet.cloneNode(false)
   shadow.classList.add('cast')
   flight.insertBefore(shadow,wallets[0])
   const layers=[wallet,shadow]
   wallet.innerHTML='<div class="book"><div class="cashPanel"></div><div class="lid"><div class="painting"></div></div><div class="cardPanel"></div></div>'
   const grip=document.createElement('button')
   grip.setAttribute('aria-label',wallet===wallets[0]?'Nine Lives wallet with wired earbuds':'Moon Maiden wallet with a gold ring and pearl earrings')
   grip.setAttribute('aria-expanded','false')
   grip.onclick=e=>{if(e.detail===0&&!active)toggle(wallet)}

   grip.className='grip'
   wallet.append(grip)
   grip.oncontextmenu=e=>e.preventDefault()
   grip.onpointerdown=e=>{
     if(opened||active||e.button!==0||!e.isPrimary||!scene.classList.contains('landed'))return
     e.preventDefault()
     clearTimeout(grip.cleanup)
     warm(wallet)
     unlock()
     const box=flight.getBoundingClientRect()
     const matrix=new DOMMatrixReadOnly(getComputedStyle(wallet).transform==='none'?undefined:getComputedStyle(wallet).transform)
     const cat=wallet.classList.contains('catCase')
     const limits=mobile.matches?(cat?[.12,.27,.16,.09]:[.27,.10,.08,.19]):(cat?[.09,.16,.16,.09]:[.16,.053,.08,.19])
     active={id:e.pointerId,x:e.clientX,y:e.clientY,dx:matrix.m41,dy:matrix.m42,grip,layers,box,limits}
     grip.setPointerCapture(e.pointerId)
     flight.querySelectorAll('.raised').forEach(n=>n.classList.remove('raised'))
     for(const layer of layers){
       layer.style.transform=matrix.toString()
       layer.classList.add('held','raised')
     }
   }
   grip.onpointermove=e=>{
     const p=active
     if(!p||p.id!==e.pointerId||p.grip!==grip)return
     if(!p.moved&&Math.hypot(e.clientX-p.x,e.clientY-p.y)<10)return
     if(!p.moved)hint.hidden=true
     p.moved=true
     p.cx=e.clientX;p.cy=e.clientY
     if(p.frame)return
     p.frame=requestAnimationFrame(()=>{
     p.frame=0
     if(active!==p)return
     const [left,right,up,down]=p.limits
     const w=p.box.width,h=p.box.height
     // Follow the finger directly through the middle, easing only near an edge.
     function offset(start,delta,min,max){
       const limit=start<0?min:max
       const t=Math.abs(start)/limit
       const initial=t<=.5?start:Math.sign(start)*limit*(.5+.5*Math.atanh(Math.min(.99999,2*t-1)))
       const d=initial+delta*.94
       const bound=d<0?min:max
       const u=Math.abs(d)/bound
       return u<=.5?d:Math.sign(d)*bound*(.5+.5*Math.tanh(2*u-1))
     }
     const x=offset(p.dx,p.cx-p.x,left*w,right*w)
     const y=offset(p.dy,p.cy-p.y,up*h,down*h)
     const tilt=reduced.matches?0:Math.max(-6,Math.min(6,x/h*28))
     const scale=reduced.matches?1:1+Math.min(.024,Math.hypot(x,y)/h*.28)
     const pose='translate3d('+x+'px,'+y+'px,0) rotate('+tilt+'deg) scale('+scale+')'
     for(const layer of layers)layer.style.transform=pose
     })
   }
   grip.onpointerup=grip.onpointercancel=grip.onlostpointercapture=release
 }
 window.addEventListener('blur',release,{signal})
 window.addEventListener('resize',release,{signal})
 document.addEventListener('visibilitychange',()=>{if(document.hidden)release()},{signal})
 function settle(){
   scene.classList.remove('preparing','playing')
   if(scene.classList.contains('landed'))return
   scene.classList.add('landed')
   if(window.requestIdleCallback)requestIdleCallback(queueInteriors,{timeout:1200});else setTimeout(queueInteriors,100)
 }
 const animate=!arrivalPlayed&&!reduced.matches&&(!location.hash||location.hash==='#top')
 arrivalPlayed=true
 if(animate)scene.classList.add('preparing')
 else settle()
 const fallback=setTimeout(settle,1600)
 const files=mobile.matches?['hero-mobile-v41.webp','leather-small67.webp']:['hero-wide-v41.webp','leather67.webp']
 Promise.all(files.map(src=>{
   const img=new Image()
   img.src=src
   return img.decode()
 })).then(()=>{
   clearTimeout(fallback)
   if(!scene.classList.contains('preparing')||reduced.matches||document.hidden||scene.getBoundingClientRect().bottom<0)return settle()
   wallets[1].addEventListener('animationend',e=>{if(e.animationName==='land')settle()})
   scene.classList.replace('preparing','playing')
   setTimeout(settle,1600)
 }).catch(settle)
 reduced.addEventListener('change',()=>{release();if(scene.classList.contains('playing'))settle()},{signal})
}
mountArrival()
