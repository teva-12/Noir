const Finish=(()=>{
 const reduce=matchMedia('(prefers-reduced-motion: reduce)')
 const ease='cubic-bezier(.2,.8,.25,1)'
 function play(node,frames,duration,delay=0){
   if(!node?.animate||reduce.matches)return
   node.animate(frames,{duration,delay,easing:ease,fill:'backwards'})
 }
 const reveal='IntersectionObserver' in window?new IntersectionObserver(entries=>{
   let count=0
   for(const {target,isIntersecting} of entries){
     if(!isIntersecting)continue
     reveal.unobserve(target)
     play(target,[{opacity:0,translate:'0 16px'},{opacity:1,translate:'0 0'}],440,Math.min(count++,3)*58)
   }
 },{threshold:0}):null
 function products(grid){
   reveal?.disconnect()
   if(reduce.matches)return
   grid.querySelectorAll('.item').forEach(node=>reveal?.observe(node))
 }
 function photo(img,src){
   img.dataset.target=src
   const frame=img.closest('.plate,.stage,.zoomBox')
   const ready=new Image()
   let timer
   const finish=ok=>{
     clearTimeout(timer)
     if(img.dataset.target!==src||!img.isConnected)return
     if(ok)img.src=src
     frame?.classList.remove('waiting')
   }
   ready.decoding="async";ready.fetchPriority=img.fetchPriority||"auto"
   ready.onerror=()=>finish(false)
   ready.onload=async()=>{
     try{await ready.decode()}catch{}
     finish(true)
   }
   ready.src=src
   if(frame&&!ready.complete){
     frame.classList.add('waiting')
     // Keep the embedded preview usable even on a stalled connection.
     timer=setTimeout(()=>finish(false),2200)
   }
 }
 function gallery(rail){
   let queued=false
   rail.addEventListener('scroll',()=>{
     if(queued)return
     queued=true
     requestAnimationFrame(()=>{
       queued=false
       if(!rail.isConnected||!rail.clientWidth)return
       const pos=rail.scrollLeft/rail.clientWidth
       const next=Math.round(pos)
       if(next!==slide)markSlide(next)
       Array.from(rail.children).forEach((card,i)=>{
         card.style.opacity=reduce.matches?1:1-.4*Math.min(1,Math.abs(pos-i))
       })
     })
   },{passive:true})
 }
 function added(ids,button){
   play(document.getElementById('bagCount'),[{scale:1},{scale:1.35,offset:.38},{scale:1}],390)
   if(button){
     play(button,[{backgroundColor:'#59271e',color:'#fff6e5',scale:.97},{backgroundColor:'#59271e',color:'#fff6e5',scale:1,offset:.55},{}],580)
     play(button.querySelector('svg'),[{translate:'0 0'},{translate:'0 -4px'},{translate:'0 0'}],360)
   }
   for(const id of ids)play(document.querySelector('#bagBox [data-piece="'+id+'"] img'),[{scale:.92},{scale:1.035},{scale:1}],500,160)
 }
 return {products,photo,gallery,added}
})()
