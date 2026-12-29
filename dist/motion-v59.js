// Small shared motion helpers. Keep native links synchronous for mobile app handoff.
const NoirMotion = (() => {
 const reduced=()=>window.matchMedia('(prefers-reduced-motion: reduce)').matches
 const ease='cubic-bezier(.2,.8,.2,1)'
 function stagger(container,selector,axis='Y',offset=9,delay=0){
   if(reduced())return
   container.querySelectorAll(selector).forEach((node,i)=>{
     node.animate?.([{opacity:0,transform:'translate'+axis+'('+offset+'px)'},{opacity:1,transform:'none'}],
       {duration:280,delay:delay+Math.min(i,5)*33,easing:ease,fill:'backwards'})
   })
 }
 function dismiss(box,then){
   if(!box.open){then?.();return}
   if(box.classList.contains('leaving'))return
   box.classList.add('leaving')
   let done=false
   function finish(){
     if(done)return
     done=true
     box.removeEventListener('animationend',ended)
     box.close()
     box.classList.remove('leaving')
     then?.()
   }
   function ended(e){if(e.target===box&&e.animationName==='enter')finish()}
   if(reduced()){finish();return}
   box.addEventListener('animationend',ended)
   setTimeout(finish,300)
 }
 let pending=null
 function reset(){
   if(!pending)return
   const {link,original,timer}=pending
   clearTimeout(timer)
   if(link.textContent==='Opening WhatsApp…')link.textContent=original
   link.removeAttribute('data-opening')
   link.removeAttribute('aria-busy')
   pending=null
 }
 document.addEventListener('click',e=>{
   const link=e.target.closest('a.order[href^="https://wa.me/"],a.direct[href^="https://wa.me/"]')
   if(!link||e.defaultPrevented||e.ctrlKey||e.metaKey||e.shiftKey||e.altKey)return
   if(pending?.link===link){e.preventDefault();return}
   reset()
   pending={link,original:link.textContent,timer:setTimeout(reset,1800)}
   link.setAttribute('aria-busy','true')
   link.setAttribute('data-opening','')
   link.textContent='Opening WhatsApp…'
 })
 document.addEventListener('visibilitychange',()=>{if(!document.hidden)reset()})
 window.addEventListener('pageshow',reset)
 window.addEventListener('focus',reset)
 document.addEventListener('close',reset,true)
 return {stagger,dismiss}
})()
