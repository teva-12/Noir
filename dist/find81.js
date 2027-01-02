// Rebuilt after every full render, because render() replaces the whole page including this section.
function mountFind(){
 if(catalog)return
 const host=document.getElementById('find-noir')
 const questions=personaQuestions,colours=personaColours,paths=personaPaths
 const answers=[]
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
     const persona=personaFor(answers),title=persona.title,copy=persona.copy,id=personaPiece(persona)
     const name=byId(id)[3]
     panel.innerHTML=`<div class="findReveal"><div class="findEyebrow">Your match</div><h3 tabindex="-1">${title}</h3>
      <div class="findPiece"><button data-shop="${id}" aria-label="View ${name}"><img src="photos/${id}-square.webp" alt="${name}"></button>
      <div><strong>${name}</strong><span>${money(unitPrice(id))}</span><p>${copy}</p></div></div>
      <button class="findShop" data-shop="${id}">Shop this design &nbsp; →</button>
      <button class="findSave" data-persona="${persona.key}">${customer?'Save as my personality':'Create an account to keep it'}</button>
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
   if(btn.hasAttribute('data-persona'))return keepPersona99(btn.dataset.persona)
   if(btn.hasAttribute('data-back'))answers.pop()
   else if(btn.hasAttribute('data-reset'))answers.length=0
   else if(btn.hasAttribute('data-answer'))answers.push(+btn.dataset.answer)
   else return
   draw(true)
 }
 draw()
}
mountFind()
