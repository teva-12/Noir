;(()=>{
 if(catalog)return
 const row=document.getElementById('grid')
 row.setAttribute('role','region')
 row.setAttribute('aria-label','Featured designs')
 row.tabIndex=0
 // Touch and trackpad use native horizontal scrolling.
 let press=null,block=false
 row.ondragstart=e=>e.preventDefault()
 row.addEventListener('pointerdown',e=>{
   block=false
   if(e.pointerType!=='mouse'||e.button!==0)return
   press={x:e.clientX,y:e.clientY,left:row.scrollLeft,id:e.pointerId}
 })
 row.addEventListener('pointermove',e=>{
   if(!press||press.id!==e.pointerId)return
   const dx=e.clientX-press.x
   if(!block){
     if(Math.abs(dx)<6||Math.abs(dx)<Math.abs(e.clientY-press.y))return
     row.setPointerCapture(e.pointerId)
     row.classList.add('dragging')
     block=true
   }
   row.scrollLeft=press.left-dx
 })
 function finish(e){
   if(!press||(e.pointerId!=null&&e.pointerId!==press.id))return
   const delta=row.scrollLeft-press.left
   press=null
   if(!block)return
   const end=row.scrollWidth-row.clientWidth
   const right=Math.abs(delta)>32?delta>0:row.scrollLeft>end/2
   row.classList.remove('dragging')
   row.scrollTo({left:right?end:0,behavior:matchMedia('(prefers-reduced-motion: reduce)').matches?'instant':'smooth'})
 }
 for(const key of ['pointerup','pointercancel','blur'])window.addEventListener(key,finish)
 row.addEventListener('lostpointercapture',finish)
 row.addEventListener('click',e=>{if(block&&e.detail){e.preventDefault();e.stopImmediatePropagation()}},true)
})()
