// Connects the storefront to the NOIR store API (/api/products, /api/orders).
// Everything here is optional: when the API is not reachable (for example on plain static hosting)
// the page keeps its built-in catalog and orders are sent through WhatsApp exactly as before.
const paymentCodes={'Cash on delivery':'CashOnDelivery','InstaPay':'InstaPay','Vodafone Cash':'VodafoneCash'}

function newCheckoutId(){
 if(crypto.randomUUID)return crypto.randomUUID()
 const b=crypto.getRandomValues(new Uint8Array(16))
 b[6]=b[6]&15|64;b[8]=b[8]&63|128
 const h=[...b].map(x=>x.toString(16).padStart(2,'0')).join('')
 return h.slice(0,8)+'-'+h.slice(8,12)+'-'+h.slice(12,16)+'-'+h.slice(16,20)+'-'+h.slice(20)
}

const noirApi={
 async settings(){
  try{
   const response=await fetch('/api/settings',{headers:{Accept:'application/json'}})
   if(!response.ok||!(response.headers.get('content-type')||'').includes('json'))return null
   return await response.json()
  }catch{return null}
 },
 async products(){
  try{
   const response=await fetch('/api/products',{headers:{Accept:'application/json'}})
   if(!response.ok||!(response.headers.get('content-type')||'').includes('json'))return null
   return await response.json()
  }catch{return null}
 },
 // { ok:true, data } when saved, { ok:false, message } when the shop refused it, { ok:false, offline:true } when there is no API.
 async order(payload){
  try{
   const response=await fetch('/api/orders',{method:'POST',headers:{'Content-Type':'application/json',Accept:'application/json'},body:JSON.stringify(payload)})
   const json=(response.headers.get('content-type')||'').includes('json')?await response.json().catch(()=>null):null
   if(response.ok&&json)return {ok:true,data:json}
   if(response.status===429)return {ok:false,message:'Too many attempts. Please wait a minute and try again.'}
   if(response.status===400&&json?.error)return {ok:false,message:json.error}
   return {ok:false,offline:true}
  }catch{return {ok:false,offline:true}}
 }
}

;(async()=>{
 const list=await noirApi.products()
 if(!Array.isArray(list)||!list.length)return
 const known=new Map(list.map(p=>[p.design,p]))
 let changed=false

 // Admin-created designs and edited content come from the API; built-in photos stay as they are.
 const catalogBefore=JSON.stringify([data,Object.keys(custom).filter(k=>custom[k].images.length).map(k=>custom[k].images)])
 const kinds={MetalWallet:'Metal wallet',CardHolder:'Card holder',JewelleryCase:'Jewellery case'}
 for(const p of list){
  let row=byId(p.design)
  if(!row){row=[p.design,0,0,p.name,p.description||''];data.push(row)}
  row[3]=p.name;if(p.description)row[4]=p.description
  if(p.colour)colours[p.design]=p.colour
  if(p.signature)signatures[p.design]=p.signature
  catMap[p.design]=kinds[p.category]||'Metal wallet'
  custom[p.design]={images:(p.imageIds||[]).map(id=>'/api/products/'+p.design+'/images/'+id)}
 }
 // Designs the admin removed or hid disappear from the shop.
 for(let i=data.length-1;i>=0;i--)if(!known.has(data[i][0]))data.splice(i,1)
 data.sort((x,y)=>(known.get(x[0])?.sortOrder??0)-(known.get(y[0])?.sortOrder??0))
 const active=data.map(d=>d[0])
 groups.wallets.length=0;groups.wallets.push(...active.filter(n=>catMap[n]==='Metal wallet'))
 groups.holders.length=0;groups.holders.push(...active.filter(n=>catMap[n]==='Card holder'))
 groups.cases.length=0;groups.cases.push(...active.filter(n=>catMap[n]==='Jewellery case'))
 groups.new.length=0;groups.new.push(...list.filter(p=>p.badge==='New').map(p=>p.design))
 groups.best.length=0;groups.best.push(...list.filter(p=>p.badge==='BestSeller').map(p=>p.design))
 groups.illustrated=groups.illustrated.filter(n=>known.has(n))
 groups.abstract=groups.abstract.filter(n=>known.has(n))
 for(const [n] of data){
  const before=[unitPrice(n),inStock(n)]
  const product=known.get(n)
  live[n]={price:product.price,inStock:product.inStock}
  if(before[0]!==live[n].price||before[1]!==live[n].inStock)changed=true
 }
 eligible.length=0;eligible.push(...data.filter(d=>groups.wallets.includes(d[0])&&inStock(d[0])))
 if(catalogBefore!==JSON.stringify([data,Object.keys(custom).filter(k=>custom[k].images.length).map(k=>custom[k].images)]))changed=true
 if(!changed)return
 for(const n of Object.keys(bag))if(!known.has(+n)||!inStock(+n))delete bag[n]
 render()
})()

// Owner settings from the admin page: WhatsApp number, payment numbers, delivery fee, notice, closed shop.
;(async()=>{
 const s=await noirApi.settings()
 if(!s)return
 const before=[instagramHandle,tiktokHandle,contactEmail,whatsappNumber,instaPayNumber,vodafoneNumber,deliveryFee].join('|')
 instagramHandle=s.instagramHandle;tiktokHandle=s.tiktokHandle;contactEmail=s.contactEmail;whatsappNumber=s.whatsAppNumber;instaPayNumber=s.instaPayHandle;vodafoneNumber=s.vodafoneCashNumber;deliveryFee=Number(s.deliveryFee)
 const text=s.ordersOpen?s.announcement:(s.closedMessage||'We are not taking new orders right now. Please check back soon.')
 let bar=document.getElementById('announce')
 if(text){
  if(!bar){bar=document.createElement('div');bar.id='announce';bar.setAttribute('role','status');document.body.prepend(bar)}
  bar.textContent=text
 }else bar?.remove()
 if(before!==[instagramHandle,tiktokHandle,contactEmail,whatsappNumber,instaPayNumber,vodafoneNumber,deliveryFee].join('|'))render()
})()
