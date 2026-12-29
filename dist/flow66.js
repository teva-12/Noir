(()=>{
 const motion=matchMedia('(prefers-reduced-motion: no-preference)')
 const easing='cubic-bezier(.2,.75,.25,1)'
 if ('IntersectionObserver' in window && motion.matches){
   const once=new IntersectionObserver(entries=>{
     for(const {target,isIntersecting} of entries){
       if(!isIntersecting)continue
       once.unobserve(target)
       if(!motion.matches||target.matches(':focus-within'))continue
       target.animate?.([{opacity:.12,translate:'0 13px'},{opacity:1,translate:'0 0'}],
         {duration:430,delay:target.matches('.manifesto')?50:target.matches('.storyLine')?95:0,easing,fill:'backwards'})
     }
   },{threshold:0})
   document.querySelectorAll('.duoIntro,.inside .copy,.storyText>*,.care>div').forEach(node=>once.observe(node))
 }

 // Animate only the answer. Keep the native summary control and its keyboard behaviour.
 const running=new WeakMap()
 document.addEventListener('click',event=>{
   const summary=event.target.closest('.folds summary')
   if(!summary||!motion.matches||event.defaultPrevented)return
   const details=summary.parentElement,body=summary.nextElementSibling
   if(!body?.animate)return
   event.preventDefault()
   const prev=running.get(details)
   const opening=prev?!prev.opening:!details.open
   const height=details.open?body.getBoundingClientRect().height:0
   const opacity=details.open?getComputedStyle(body).opacity:0
   if(prev)prev.animation.cancel()
   details.open=true
   const end=opening?body.getBoundingClientRect().height:0
   const animation=body.animate([
     {height:height+'px',opacity,overflow:'hidden',minHeight:'0',paddingBottom:'0px'},
     {height:end+'px',opacity:opening?1:0,overflow:'hidden',minHeight:'0',paddingBottom:'0px'}
   ],{duration:opening?245:185,easing})
   running.set(details,{animation,opening})
   animation.onfinish=()=>{
     if(running.get(details)?.animation!==animation)return
     running.delete(details)
     details.open=opening
   }
 })
})()
