const outArrow='<svg class="outArrow" viewBox="0 0 16 16" aria-hidden="true" focusable="false"><path d="M3 13 13 3M4 3h9v9" stroke-linecap="round" stroke-linejoin="round"/></svg>'
// Only publish buyer-approved feedback after checking it against a delivered order.
const buyerReviews=[]
let whatsappNumber='201067450800'
const contact=text=>'https://wa.me/'+whatsappNumber+'?text='+encodeURIComponent(text)
const safe=value=>String(value).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;')
function fold(title,body){
 return `<details><summary>${title}</summary><div>${body}</div></details>`
}
let deliveryFee=100
const deliveryText=()=>'Delivery costs EGP '+deliveryFee+' per order in Egypt. Expect your order 2–5 days after confirmation on WhatsApp. We’ll check the address with you before dispatch.'
const returns='<b>Changed your mind?</b> Within 14 days of delivery, you can return or exchange a piece in its original condition at no extra cost. No reason is needed. Include all parts and keep the original packaging if possible. Damage caused after delivery is excluded from change-of-mind returns.<br><br><b>Faulty, damaged on arrival or incorrect?</b> Contact us within 30 days of delivery. Choose a replacement or refund at no cost. We’ll arrange collection and resolve your request within a week of contact. Refunds go back through the original payment method.<br><br><b>How to start</b><br>Reply to your order chat with the design name and delivery date. A photo helps if there’s a problem. We’ll arrange pickup and confirm the amount paid for the returned items, including any applicable discounts. Your statutory rights remain unchanged.'
let instagramHandle='razzmn.eg',tiktokHandle='RAZZMN.eg',contactEmail='razzmn26@gmail.com'
const waysToPay=['Cash on delivery','InstaPay','Vodafone Cash']
let instaPayNumber='01067450800',vodafoneNumber='01067450800'
const transferFor=method=>method==='Vodafone Cash'?vodafoneNumber:instaPayNumber
const governorates=['Alexandria','Aswan','Asyut','Beheira','Beni Suef','Cairo','Dakahlia','Damietta','Faiyum','Gharbia','Giza','Ismailia','Kafr El Sheikh','Luxor','Matrouh','Minya','Monufia','New Valley','North Sinai','Port Said','Qalyubia','Qena','Red Sea','Sharqia','Sohag','South Sinai','Suez']
const payShort=waysToPay.join(' · ')
const payDetails='Pay in cash on delivery or choose InstaPay or Vodafone Cash. We’ll confirm transfer details on WhatsApp before you pay.'
const paymentChat=()=>contact('Hi RΛZZMN! Which payment methods can I use for my order?')
const reviewLink=()=>contact([
 'Hi RΛZZMN! I received my order and would like to share a review.',
 '', 'Design: ', 'My experience: ', '',
 'May RΛZZMN publish my review? Yes / No',
 'Public display name (optional): '
].join('\n'))
function footerHTML(){
 return `<footer class="siteFoot">
 <div class="footIdentity">${logo}<p>Art in your pocket.</p></div>
 <div><h3>Explore</h3><a href="?collection=all">The Collection</a><a href="#duo">Build Your Duo</a><a href="#find-noir">Find Your RΛZZMN</a><a href="#story">Our Story</a></div>
 <div><h3>Customer care</h3><a href="#shipping" onclick="showPolicy(0)">Shipping &amp; delivery</a><a href="#shipping" onclick="showPolicy(1)">Returns &amp; exchanges</a><a href="#faq">FAQ</a></div>
 <div><h3>Connect</h3><a target="_blank" rel="noopener" href="https://wa.me/${whatsappNumber}">WhatsApp${outArrow}</a>
 ${instagramHandle?`<a target="_blank" rel="noopener" href="https://www.instagram.com/${instagramHandle}/">Instagram${outArrow}</a>`:''}
 ${tiktokHandle?`<a target="_blank" rel="noopener" href="https://www.tiktok.com/@${tiktokHandle}">TikTok${outArrow}</a>`:''}
 ${contactEmail?`<a href="mailto:${contactEmail}">Email${outArrow}</a>`:''}
 <a target="_blank" rel="noopener" href="${reviewLink()}">Leave a review${outArrow}</a></div>
 <div class="footEnd"><span>© ${new Date().getFullYear()} RΛZZMN</span><a href="#" onclick="openAccount('track');return false">Track your order</a><a href="privacy.html">Privacy &amp; terms</a><a href="#top">Back to top ↑</a></div></footer>`
}
window.addEventListener('DOMContentLoaded',()=>{if(location.hash==='#returns'){showPolicy(1);document.getElementById('shipping').scrollIntoView()}})
function showPolicy(index){
 document.querySelectorAll('#shipping details').forEach((fold,i)=>fold.open=i===index)
}
function careHTML(){
 const reviews=buyerReviews.map(({quote,displayName,product})=>`<figure><blockquote>“${safe(quote)}”</blockquote><figcaption>${safe(displayName)} · ${safe(product)}</figcaption></figure>`).join('')
 return `<section class="care">
 <div id="shipping"><div><h2>Shipping &amp; Returns</h2><p class="timing">EGP ${deliveryFee} per order · 2–5 days</p></div><div class="folds">
 ${fold('Delivery &amp; fees',deliveryText())}
 ${fold('Returns &amp; exchanges',returns)}
 <a class="ask" href="${contact('Hi RΛZZMN, could you confirm delivery fees, timing and return terms for my area?')}" target="_blank" rel="noopener">Ask about delivery or returns${outArrow}</a></div></div>
 <div id="faq"><h2>FAQ</h2><div class="folds">
 ${fold('How do I place an order?', 'Choose Buy now for one design or add pieces to your bag and choose Checkout. Enter your delivery details, review the order, then tap Send in WhatsApp. We’ll reply to confirm stock, shipping and the final total.')}
 ${fold('How does Build Your Duo work?', 'Two different metal wallet designs cost EGP 1,099 together. Save EGP 199 on two EGP 649 wallets, or EGP 149 when one is After Hours. The bag applies the offer automatically. Card holders and jewellery cases are excluded.')}
 ${fold('What fits inside a metal wallet?', 'Use one clip for cards and the other for folded notes. If the clasp resists, remove a few items before closing.')}
 ${fold('How can I pay?',payDetails+`<br><a class="ask" href="${paymentChat()}" target="_blank" rel="noopener">Ask about payment${outArrow}</a>`)}
 ${fold('Can I change my order?', 'Reply in your original WhatsApp chat as soon as possible. We’ll check whether the order can still be changed.')}
 </div></div>
 ${reviews?`<div id="reviews"><h2>Customer Reviews</h2><div>${reviews}<a class="ask" target="_blank" rel="noopener" href="${reviewLink()}">Share your review on WhatsApp${outArrow}</a></div></div>`:''}</section>`
}
function infoHTML(n){
 const wallet=groups.wallets.includes(n)
 const use=wallet?'Lift the side clasp. Slide your cards under one clip and folded notes under the other. Press the edges together gently to close.':n===17?'Slide cards into the top. Use the bottom lever to fan them out, take the card you need and slide the rest back in.':'Lift the front clasp, place small pieces of jewellery inside, then close the lid gently.'
 const finish=wallet?'Metal case with a raised silver-tone rim and glossy epoxy artwork.':n===17?'Black finish with a red cassette design.':'Pink finish with a cassette print and front clasp.'
 const spec=wallet&&n!==16?'Approx. 6 × 10.3 × 2.1 cm (width × height × depth), based on the catalogue.':''
 const ask='Hi RΛZZMN, could you confirm the material and exact measurements of '+byId(n)[3]+'?'
 return `<div class="folds productCare">${fold('Materials &amp; dimensions',finish+(spec?'<br>'+spec:'')+`<br><a class="ask" target="_blank" rel="noopener" href="${contact(ask)}">Confirm material &amp; size${outArrow}</a>`)}
 ${fold('How to use &amp; care',use+' Wipe with a soft, dry cloth. Avoid abrasive cleaners.')}
 ${fold('Shipping &amp; returns',deliveryText()+'<br><br>'+returns)}</div>`
}
function checkoutDuo(){
 if(picks.length===2&&new Set(picks).size===2&&picks.every(n=>groups.wallets.includes(n)))startCheckout({[picks[0]]:1,[picks[1]]:1})
}
const digits=s=>s.replace(/[٠-٩۰-۹]/g,c=>String(c.charCodeAt(0)%16))
function deliveryWindow(now=new Date()){
 const parts=new Intl.DateTimeFormat('en-GB',{timeZone:'Africa/Cairo',year:'numeric',month:'numeric',day:'numeric'}).formatToParts(now)
 const {year,month,day}=Object.fromEntries(parts.map(x=>[x.type,+x.value]))
 const date=offset=>new Date(Date.UTC(year,month-1,day+offset))
 const a=date(2),b=date(5)
 const format=new Intl.DateTimeFormat('en-GB',{day:'numeric',month:'short',timeZone:'UTC',...(a.getUTCFullYear()!==b.getUTCFullYear()?{year:'numeric'}:{})})
 return format.format(a)+' – '+format.format(b)
}
function stockRequest(n){
 const text='Hi RΛZZMN! Please notify me on WhatsApp when '+byId(n)[3]+' ('+label(n)+') is back in stock.'
 return `<div class="sold" role="status">Out of stock</div><a class="direct notify84" target="_blank" rel="noopener noreferrer" href="${contact(text)}">Notify me on WhatsApp${outArrow}</a><small class="restock84">Send the message to request a restock alert.</small>`
}
const draftKey='noir.delivery.84'
let draftTimer
function expireDelivery(delay){
 clearTimeout(draftTimer)
 draftTimer=setTimeout(()=>{
  forgetDelivery()
  const notice=document.querySelector('#checkout .draft84')
  if(notice)notice.hidden=true
 },delay)
}
function forgetDelivery(){clearTimeout(draftTimer);try{sessionStorage.removeItem(draftKey)}catch{}}
function readDelivery(){
 try{
  const draft=JSON.parse(sessionStorage.getItem(draftKey))
  if(draft && draft.until>Date.now()){expireDelivery(draft.until-Date.now());return draft.fields}
 }catch{}
 forgetDelivery()
}
readDelivery()
function startCheckout(input){
 const lines={...input}
 const checkoutId=newCheckoutId()
 const ids=Object.keys(lines).map(Number)
 if(!ids.length||ids.some(n=>!byId(n)||!inStock(n)||!Number.isSafeInteger(lines[n])||lines[n]<1))return
 const t=totals(lines),dialog=document.getElementById('checkout')
 const products=ids.map(n=>`${lines[n]} × ${byId(n)[3]} (${label(n)}, ${colours[n]})`)
 const summary=products.map((name,i)=>`<div><span>${name}</span><b>${money(lines[ids[i]]*unitPrice(ids[i]))}</b></div>`).join('')
 const discounts=t.pairs?`<div><span>Duo savings × ${t.pairs}</span><b>−${money(t.saving)}</b></div>`:''
 dialog.innerHTML=`<div class="paneltop"><h2 id="checkoutTitle">Checkout</h2><button aria-label="Close checkout" onclick="this.closest('dialog').close()">${xIcon}</button></div>
 <div class="checkoutBody"><ol class="steps84" aria-label="Checkout progress" aria-live="polite"><li aria-current="step">Delivery</li><li>Review</li><li>WhatsApp</li></ol><section class="receipt">${summary}${discounts}<div><strong>Delivery</strong><b>${money(deliveryFee)}</b></div><div><strong>Order total</strong><b>${money(t.total+deliveryFee)}</b></div></section>
 <p><strong class="estimate84">Estimated arrival · ${deliveryWindow()}</strong> if confirmed today.<br>${payDetails}</p>
 <form id="shippingForm">
 <h3>Delivery details</h3>
 <div class="draft84" hidden>Details saved in this tab for 30 min.<button type="button" aria-label="Clear delivery details">Clear</button></div>
 <label>Full name<input name="customer" autocomplete="name" dir="auto" maxlength="90" required></label>
 <label>Mobile number<input name="phone" autocomplete="tel" dir="ltr" type="tel" placeholder="01X XXXX XXXX" maxlength="22" required></label>
 <div class="fields"><label>Governorate<select aria-label="Governorate" name="region" autocomplete="address-level1" required><option value="" disabled selected>Select governorate</option>${governorates.map(g=>`<option value="${g}">${g}</option>`).join('')}</select></label>
 <label>City / area<input name="area" autocomplete="address-level2" dir="auto" maxlength="90" required></label></div>
 <label>Delivery address<textarea rows="2" name="street" dir="auto" autocomplete="street-address" placeholder="Street, building, floor and apartment" maxlength="240" required></textarea></label>
 <label>Payment method<select aria-label="Payment method" name="payment" required><option value="" disabled selected>Choose a payment method</option>${waysToPay.map(method=>`<option value="${method}">${method}</option>`).join('')}</select></label>
 <aside class="transferInfo" hidden aria-live="polite"><strong></strong><div><b dir="ltr">${instaPayNumber}</b><button type="button">Copy number</button></div><small>Wait for RΛZZMN to confirm your order on WhatsApp before transferring.</small></aside>
 <label>Order notes (optional)<input name="notes" dir="auto" maxlength="180" placeholder="Landmark or delivery instructions"></label>
 <button class="order" type="submit">Review order →</button></form>
 <section id="confirmOrder" hidden><h3>Delivery details</h3><div id="addressPreview" dir="auto"></div>
 <button class="ask" type="button">Edit details</button>
 <p>WhatsApp will open with your order and delivery details. Tap Send there to place your request. No payment is taken here. Your details are used only to process and deliver your order.</p>
 <a class="order" target="_blank" rel="noopener noreferrer">Continue to WhatsApp${outArrow}</a><button type="button" class="direct continue95">Continue shopping</button></section></div>`
 const form=dialog.querySelector('form'),review=dialog.querySelector('#confirmOrder'),link=review.querySelector('a')
 const info=form.querySelector('.transferInfo'),payment=form.elements.payment
 const copy=info.querySelector('button')
 const syncPayment=()=>{
   info.hidden=!waysToPay.slice(1).includes(payment.value)
   info.querySelector('strong').textContent=info.hidden?'':payment.value+' · Transfer to'
   info.querySelector('b').textContent=transferFor(payment.value)
   copy.textContent='Copy number'
 }
 payment.addEventListener('change',syncPayment)
 payment.addEventListener('input',syncPayment)
 copy.onclick=async()=>{
   try{
     await navigator.clipboard.writeText(transferFor(payment.value))
     copy.textContent='Copied ✓'
   }catch{
     const range=document.createRange()
     range.selectNodeContents(info.querySelector('b'))
     const selection=window.getSelection()
     selection.removeAllRanges()
     selection.addRange(range)
     copy.textContent='Select and copy'
   }
 }
 const steps=dialog.querySelectorAll('.steps84 li')
 function step(index){
  steps.forEach((item,i)=>{
   item.classList.toggle('done84',i<index)
   if(i===index)item.setAttribute('aria-current','step')
   else item.removeAttribute('aria-current')
  })
  dialog.querySelector('.estimate84').textContent='Estimated arrival · '+deliveryWindow()
 }
 const notice=form.querySelector('.draft84')
 const draft=readDelivery()
 if(draft){
  for(const field of form.elements)if(field.name && typeof draft[field.name]==='string')field.value=draft[field.name]
  notice.hidden=false
  syncPayment()
 }
 function saveDelivery(){
  const fields=Object.fromEntries(new FormData(form))
  if(!Object.values(fields).some(x=>x.trim())){notice.hidden=true;forgetDelivery();return}
  try{
   sessionStorage.setItem(draftKey,JSON.stringify({fields,until:Date.now()+1800000}))
   expireDelivery(1800000)
   notice.hidden=false
  }catch{}
 }
 notice.querySelector('button').onclick=()=>{
  form.reset()
  for(const field of form.elements)field.setCustomValidity('')
  forgetDelivery();notice.hidden=true;syncPayment();form.elements.customer.focus()
 }
 form.addEventListener('input',saveDelivery)
 form.addEventListener('change',saveDelivery)
 link.addEventListener('click',()=>{step(2);forgetDelivery();notice.hidden=true})
 const clean=s=>s.trim().replace(/\s+/g,' ')
 form.oninput=e=>e.target.setCustomValidity('')
 form.onsubmit=async e=>{
   e.preventDefault()
   for(const field of form.querySelectorAll('[required]')){
     if(!clean(field.value)){field.setCustomValidity('Please complete this field.');field.reportValidity();return}
   }
   const values=Object.fromEntries([...new FormData(form)].map(([key,v])=>[key,clean(v)]))
   const phone=digits(values.phone).replace(/[()\s-]/g,'').replace(/^(?:\+20|0020|20)1/,'01')
   if(!/^01[0125]\d{8}$/.test(phone)){const field=form.elements.phone;field.setCustomValidity('Enter an Egyptian mobile number, e.g. 010 1234 5678.');field.reportValidity();return}
   const submit=form.querySelector('button[type=submit]'),idle=submit.textContent
   let problem=form.querySelector('.formError84')
   if(!problem){problem=document.createElement('p');problem.className='formError84';problem.setAttribute('role','alert');problem.style.cssText='color:#b3261e;margin:.5rem 0';submit.before(problem)}
   problem.textContent='';submit.disabled=true;submit.textContent='Placing your order…'
   const placed=await noirApi.order({requestId:checkoutId,customer:values.customer,phone,governorate:values.region,area:values.area,street:values.street,notes:values.notes||'',payment:paymentCodes[values.payment],items:ids.map(n=>({design:n,quantity:lines[n]}))})
   submit.disabled=false;submit.textContent=idle
   if(!placed.ok&&!placed.offline){problem.textContent=placed.message;return}
   // The server's totals win. If the store API is unreachable the order still goes to WhatsApp as before.
   const sum=placed.ok?{subtotal:placed.data.subtotal,pairs:placed.data.pairs,saving:placed.data.duoSaving,fee:placed.data.deliveryFee,total:placed.data.total-placed.data.deliveryFee}:{...t,fee:deliveryFee}
   const ref=placed.ok?placed.data.orderNumber:''
   syncPayment()
   const address=[values.customer,phone,values.region+' · '+values.area,values.street,values.notes?'Notes: '+values.notes:''].filter(Boolean).join('\n')
   const message=['Hi RΛZZMN! I’d like to order:',...(ref?['Order ref: '+ref]:[]),'',...products.map((p,i)=>p+' — '+money(unitPrice(ids[i])*lines[ids[i]])),'','Subtotal: '+money(sum.subtotal)]
   if(sum.pairs)message.push('Duo savings × '+sum.pairs+': −'+money(sum.saving))
   message.push('Delivery: '+money(sum.fee),'Order total: '+money(sum.total+sum.fee),'Estimated arrival if confirmed today: '+deliveryWindow(),'','Delivery details',address,'','Payment method: '+values.payment,values.payment===waysToPay[0]?'Please confirm availability and arrival date.':'Please confirm availability, arrival date and transfer details.')
   if(!info.hidden)message.splice(-1,0,'Transfer to: '+transferFor(values.payment))
   link.href=contact(message.join('\n'))
   review.dataset.ref=ref
   review.querySelector('#addressPreview').textContent=(ref?'Order ref: '+ref+'\n\n':'')+address+'\n\nPayment method: '+values.payment+(info.hidden?'\nPay the courier when your order arrives.':'')
   review.querySelector('#addressPreview').after(info)
   saveDelivery();step(1);form.hidden=true;review.hidden=false;dialog.scrollTop=0;review.querySelector('.ask').focus({preventScroll:true})
 }
 const clearOrdered=()=>{for(const id of ids)delete bag[id];syncBag();if(bagBox.open)bagBox.close()}
 link.addEventListener('click',()=>{
   const ref=review.dataset.ref
   if(!ref)return
   clearOrdered()
   // WhatsApp opens in another tab; what the customer finds on coming back is a confirmation, not the form again.
   setTimeout(()=>{
    step(2)
    review.innerHTML=`<div class="done95"><span class="tick95" aria-hidden="true">✓</span><h3>Your order is registered</h3><p class="ref95" dir="ltr">${ref}</p>
     <p>Send the message we prepared in WhatsApp. We reply there to confirm availability and the arrival date.</p>
     <button class="order" type="button" data-track>Track this order</button><button type="button" class="direct" data-more>Continue shopping</button>
     <p class="again95">Did WhatsApp not open? <a href="${link.href}" target="_blank" rel="noopener noreferrer">Open it again</a></p></div>`
    dialog.scrollTop=0
    review.querySelector('[data-more]').onclick=()=>finish()
    review.querySelector('[data-track]').onclick=()=>{
     const number=review.dataset.ref,phoneValue=form.elements.phone.value
     dialog.close();openAccount('track')
     const box=document.getElementById('account99')
     if(box){box.querySelector('[name=number]').value=number;box.querySelector('[name=phone]').value=phoneValue}
    }
   },400)
  })
 review.querySelector('button').onclick=()=>{step(0);payment.closest('label').after(info);review.hidden=true;link.removeAttribute('href');form.hidden=false;form.elements.customer.focus()}
 const finish=()=>{
   // Once the order is registered its pieces leave the bag; without a registered order they stay, as before.
   if(review.dataset.ref)clearOrdered()
   else for(const id of ids)bag[id]=Math.max(bag[id]||0,lines[id])
   syncBag()
   dialog.close()
   for(const panel of [bagBox,pairDialog,modal])if(panel.open)panel.close()
   if(catalog&&!el('grid').querySelector('article')){el('available95').checked=false;shop('all');drawRecent()}
   if(!catalog&&!modal.open&&!history.state?.noirProduct)el('collection').scrollIntoView({block:'start'})
 }
 review.querySelector('.continue95').onclick=finish
 dialog.onclose=()=>{dialog.replaceChildren();dialog.onclose=null}
 dialog.showModal();dialog.scrollTop=0
}
