(()=>{
 if(catalog)return
 const host=document.getElementById('find-noir')
 const profiles=[
   [15,'The Rebel','A scarlet flash and a cat with attitude. Nine Lives puts a little mischief in your pocket.'],
   [9,'The Minimalist','You notice the finer details. Black Slate keeps the palette quiet and lets the texture do the talking.'],
   [5,'The Romantic','You have a soft spot for pieces with a story. Moon Maiden brings a golden crescent and Art Nouveau lines to your everyday carry.'],
   [16,'The Night Owl','The city feels like yours after midnight. After Hours pairs an inky silhouette with a glow of vermilion.']
 ]
 const questions=[
  ['Your perfect evening?',['A last-minute gig','A book and a coffee','Dinner by candlelight','A midnight drive'],[0,1,2,3]],
  ['What feels most like you?',['Vintage silk and gold','A biker jacket and boots','Dark denim and silver','Clean lines, no logos'],[2,0,3,1]],
  ['Pick your palette.',['Graphite & silver','Scarlet & black','Midnight & ember','Sage & gold'],[1,0,3,2]]
 ]
 const colours=[['#cf3431','#181516'],['#403f43','#d8d6d1'],['#96a17c','#edbc65'],['#171c30','#ec623a']]
 const paths=['M14 2 4 14h7l-1 8 10-13h-7z','M12 2 22 12 12 22 2 12z M12 7l5 5-5 5-5-5z','M12 21C8 18 2 14 2 8a5 5 0 0 1 10 0 5 5 0 0 1 10 0c0 6-6 10-10 13Z','M19 16A9 9 0 0 1 9 3a9.5 9.5 0 1 0 10 13ZM17 3v7m-3.5-3.5h7']
 const answers=[]
 function match(a){return a[0]===a[2]?a[0]:a[1]}
 const rays=Array.from({length:32},(_,i)=>`<path transform="rotate(${i*11.25} 80 106)" d="M80 68V${i%2?60:52}"/>`).join('')
 host.innerHTML=`<div class="findWrap"><div class="findIntro">
 <div class="noirDeck" aria-hidden="true"><i></i><i></i><svg viewBox="0 0 160 220">
 <rect x="7" y="7" width="146" height="206" rx="6"/><rect x="11" y="11" width="138" height="198" rx="4"/>
 ${rays}<circle cx="80" cy="106" r="34"/><circle cx="80" cy="106" r="30"/>
 <path fill="currentColor" d="M80 80Q82 104 101 106Q82 108 80 132Q78 108 59 106Q78 104 80 80"/>
 <path d="M62 32h36M62 181h36M80 25v14M80 174v14"/>
 </svg></div>
 <h2 id="findTitle">Find Your <em>RΛZZMN</em></h2>
 <p>Three questions. One wallet that feels like you.</p></div>
 <div class="findPanel"></div></div>`
 const panel=host.querySelector('.findPanel')
 function draw(focus=false){
   const step=answers.length
   host.dataset.step=step
   if(step===3){
     let [id,title,copy]=profiles[match(answers)]
     if(!byId(id)||!inStock(id))id=groups.wallets.find(x=>byId(x)&&inStock(x))||id
     const name=byId(id)[3]
     panel.innerHTML=`<div class="findReveal"><div class="findEyebrow">Your match</div><h3 tabindex="-1">${title}</h3>
      <div class="findPiece"><button data-shop="${id}" aria-label="View ${name}"><img src="photos/${id}-square.webp" alt="${name}"></button>
      <div><strong>${name}</strong><span>${money(unitPrice(id))}</span><p>${copy}</p></div></div>
      <button class="findShop" data-shop="${id}">Shop this design &nbsp; →</button>
      <button class="findAgain" data-reset>Retake quiz</button></div>`
   }else{
     const [title,options,keys]=questions[step]
     panel.innerHTML=`<div class="findStep"><div class="findEyebrow">Question 0${step+1} / 03<span aria-hidden="true">${[0,1,2].map(n=>'<i class="'+(n<=step?'lit':'')+'"></i>').join('')}</span></div>
     <h3 tabindex="-1">${title}</h3><div class="findChoices">${options.map((label,i)=>{
       const k=keys[i]
       const icon=step===2?`<span class="findSwatch" style="--a:${colours[k][0]};--b:${colours[k][1]}"></span>`:`<svg viewBox="0 0 24 24" aria-hidden="true"><path d="${paths[k]}"/></svg>`
       return `<button data-answer="${k}">${icon}${label}</button>`
     }).join('')}</div><button class="findBack" data-back ${step?'':'disabled'}>← Back</button></div>`
   }
   if(focus){
     const h=panel.querySelector('h3')
     h.focus({preventScroll:true})
     const box=panel.getBoundingClientRect()
     if(box.top<60||box.bottom>innerHeight)panel.scrollIntoView({block:'center',behavior:'instant'})
   }
 }
 panel.onclick=e=>{
   const btn=e.target.closest('button')
   if(!btn||!panel.contains(btn))return
   if(btn.hasAttribute('data-shop'))return openWallet(+btn.dataset.shop)
   if(btn.hasAttribute('data-back'))answers.pop()
   else if(btn.hasAttribute('data-reset'))answers.length=0
   else if(btn.hasAttribute('data-answer'))answers.push(+btn.dataset.answer)
   else return
   draw(true)
 }
 draw()
})()
