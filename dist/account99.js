// Customer accounts: sign in, register, Google, forgot/reset password, order history and order tracking.
// Guest checkout keeps working; an account only adds convenience.
let customer=null,googleClientId=null,accountView='signin'
const acc={
 async call(path,method='GET',body){
  const options={method,credentials:'same-origin',headers:{Accept:'application/json'}}
  if(method!=='GET'){options.headers['Content-Type']='application/json';options.headers['X-Requested-With']='noir-admin'}
  if(body!==undefined)options.body=JSON.stringify(body)
  let response
  try{response=await fetch('/api/account'+path,options)}catch{throw new Error('We could not reach the shop. Please check your connection.')}
  const json=(response.headers.get('content-type')||'').includes('json')?await response.json().catch(()=>null):null
  if(!response.ok)throw Object.assign(new Error(json?.error||'Something went wrong. Please try again.'),{status:response.status})
  return json
 }
}
const accountDialog=(()=>{
 const d=document.createElement('dialog');d.id='account99';d.setAttribute('aria-label','Your account')
 d.addEventListener('click',e=>{if(e.target===d)d.close()})
 document.body.append(d);return d
})()
const esc99=s=>String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]))
function syncAccountButton(){
 const label=document.getElementById('accountLabel99');if(label)label.textContent=customer?customer.name.split(' ')[0]:'Sign in'
}
const accountRender=render
render=function(){accountRender();syncAccountButton()}

function accountShell(title,inner,note){
 accountDialog.innerHTML=`<button class="close" aria-label="Close" onclick="accountDialog.close()">${xIcon}</button><div class="acc99"><h2>${title}</h2>${note?`<p class="accNote">${note}</p>`:''}${inner}</div>`
}
function accountError(form,message){const e=form.querySelector('.accError');if(e)e.textContent=message||''}
function field99(label,name,type='text',extra=''){return `<label class="f99"><span>${label}</span><input name="${name}" type="${type}" ${extra} required></label>`}
function googleBlock(){return googleClientId?'<div class="or99"><span>or</span></div><div id="g99"></div>':''}
function mountGoogle(){
 if(!googleClientId)return
 const draw=()=>{
  const host=document.getElementById('g99');if(!host||!window.google?.accounts?.id)return
  google.accounts.id.initialize({client_id:googleClientId,callback:async r=>{
   try{customer=await acc.call('/google','POST',{credential:r.credential});afterSignIn()}catch(err){const f=accountDialog.querySelector('form');if(f)accountError(f,err.message)}
  }})
  google.accounts.id.renderButton(host,{theme:'outline',size:'large',shape:'rectangular',text:'continue_with',width:Math.min(340,host.clientWidth||340)})
 }
 if(window.google?.accounts?.id)return draw()
 if(!document.getElementById('gsi99')){
  const s=document.createElement('script');s.id='gsi99';s.src='https://accounts.google.com/gsi/client';s.async=true;s.onload=draw;document.head.append(s)
 }else document.getElementById('gsi99').addEventListener('load',draw)
}
function afterSignIn(){syncAccountButton();openAccount('account');toast99('Signed in')}
function toast99(text){const t=document.createElement('div');t.className='toast99';t.setAttribute('role','status');t.textContent=text;document.body.append(t);setTimeout(()=>t.remove(),2600)}

async function openAccount(view){
 if(!view)view=customer?'account':'signin'
 if(!accountDialog.open)accountDialog.showModal()
 accountView=view
 if(view==='signin')return signinView()
 if(view==='register')return registerView()
 if(view==='forgot')return forgotView()
 if(view==='reset')return resetView()
 if(view==='track')return trackView()
 return accountHome()
}
function bindForm(handler){
 const form=accountDialog.querySelector('form');if(!form)return
 form.onsubmit=async e=>{
  e.preventDefault();const button=form.querySelector('button[type=submit]');accountError(form,'')
  button.disabled=true
  try{await handler(Object.fromEntries(new FormData(form)),form)}
  catch(err){accountError(form,err.message)}
  finally{button.disabled=false}
 }
}
// The shop owner signs in on the same form: an admin email goes straight to the dashboard.
async function adminSignIn(values){
 try{
  const response=await fetch('/api/admin/login',{method:'POST',credentials:'same-origin',headers:{'Content-Type':'application/json','X-Requested-With':'noir-admin'},body:JSON.stringify({email:values.email,password:values.password})})
  if(!response.ok)return false
  location.href='/admin/';return true
 }catch{return false}
}
function signinView(){
 accountShell('Sign in',`<form novalidate>${field99('Email','email','email','autocomplete="username"')}${field99('Password','password','password','autocomplete="current-password"')}
 <div class="accError" role="alert"></div><button class="order" type="submit">Sign in</button>
 <button type="button" class="linkBtn99" onclick="openAccount('forgot')">Forgot your password?</button></form>${googleBlock()}
 <p class="swap99">New here? <button class="linkBtn99" onclick="openAccount('register')">Create an account</button></p>
 <p class="swap99"><button class="linkBtn99" onclick="openAccount('track')">Track an order without an account</button></p>`)
 bindForm(async v=>{
  try{customer=await acc.call('/login','POST',v)}
  catch(err){
   if(err.status!==401||!await adminSignIn(v))throw err
   return
  }
  afterSignIn()
 })
 mountGoogle()
}
function registerView(){
 accountShell('Create your account',`<form novalidate>${field99('Name','name','text','autocomplete="name" maxlength="80"')}${field99('Email','email','email','autocomplete="email"')}${field99('Password','password','password','autocomplete="new-password" minlength="8"')}
 <small class="hint99">At least 8 characters.</small><div class="accError" role="alert"></div><button class="order" type="submit">Create account</button></form>${googleBlock()}
 <p class="swap99">Already have an account? <button class="linkBtn99" onclick="openAccount('signin')">Sign in</button></p>`)
 bindForm(async v=>{customer=await acc.call('/register','POST',v);afterSignIn()})
 mountGoogle()
}
function forgotView(){
 accountShell('Reset your password','<p>Enter your email and we will send you a link to choose a new password.</p>'+`<form novalidate>${field99('Email','email','email','autocomplete="username"')}<div class="accError" role="alert"></div><button class="order" type="submit">Email me a reset link</button></form>
 <p class="swap99"><button class="linkBtn99" onclick="openAccount('signin')">Back to sign in</button></p>`)
 bindForm(async(v,form)=>{
  const r=await acc.call('/forgot-password','POST',v)
  form.innerHTML=`<p class="okNote99">${esc99(r.message)}</p><p>Check your inbox and spam folder. The link works for one hour.</p>`
 })
}
let resetToken99=''
function resetView(){
 accountShell('Choose a new password',`<form novalidate>${field99('New password','password','password','autocomplete="new-password" minlength="8"')}<small class="hint99">At least 8 characters.</small><div class="accError" role="alert"></div><button class="order" type="submit">Save password</button></form>`)
 bindForm(async v=>{
  customer=await acc.call('/reset-password','POST',{token:resetToken99,password:v.password})
  history.replaceState(null,'',location.pathname+location.hash);afterSignIn()
 })
}
const statusText99={Pending:'Received',Confirmed:'Confirmed',Shipped:'On its way',Delivered:'Delivered',Cancelled:'Cancelled'}
const orderCard99=o=>`<div class="ord99"><div class="ordHead99"><b>${esc99(o.orderNumber)}</b><span class="st99 ${esc99(o.status)}">${statusText99[o.status]||esc99(o.status)}</span></div>
 <div class="ordLines99">${o.items.map(i=>`${i.quantity} × ${esc99(i.name)}`).join('<br>')}</div>
 <div class="ordFoot99"><span>${new Date(o.createdAt).toLocaleDateString('en-GB',{day:'numeric',month:'short',year:'numeric'})}</span><span>${o.paymentStatus==='Paid'?'Paid · ':''}${money(o.total)}</span></div></div>`
async function accountHome(){
 if(!customer)return signinView()
 accountShell(`Hi, ${esc99(customer.name.split(' ')[0])}`,`<p class="accNote">${esc99(customer.email)}</p><h3 class="sub99">Your orders</h3><div id="orders99" class="orders99"><p>Loading…</p></div>
 <div class="accActions99"><button class="cta" onclick="openAccount('track')">Track another order</button><button class="cta" onclick="signOut99()">Sign out</button></div>`)
 try{
  const list=await acc.call('/orders')
  document.getElementById('orders99').innerHTML=list.length?list.map(orderCard99).join(''):'<p>No orders yet. Your next order will appear here.</p>'
 }catch(err){
  if(err.status===401){customer=null;syncAccountButton();return signinView()}
  document.getElementById('orders99').innerHTML='<p>We could not load your orders.</p>'
 }
}
async function signOut99(){try{await acc.call('/logout','POST')}catch{}customer=null;syncAccountButton();accountDialog.close();toast99('Signed out')}
function trackView(){
 accountShell('Track your order',`<form novalidate>${field99('Order number','number','text','placeholder="RZ-XXXXXXXXXX" autocapitalize="characters"')}${field99('Phone used at checkout','phone','tel','autocomplete="tel" inputmode="tel"')}<div class="accError" role="alert"></div><button class="order" type="submit">Track order</button></form><div id="track99"></div>`)
 bindForm(async v=>{
  let r
  try{r=await (await fetch('/api/orders/track?number='+encodeURIComponent(v.number)+'&phone='+encodeURIComponent(v.phone),{headers:{Accept:'application/json'}})).json()}
  catch{throw new Error('We could not reach the shop. Please check your connection.')}
  if(r.error)throw new Error(r.error)
  document.getElementById('track99').innerHTML=orderCard99(r)
 })
}
function openReset99(token){resetToken99=token;openAccount('reset')}

;(async()=>{
 try{const c=await acc.call('/config');googleClientId=c?.googleClientId||null}catch{}
 try{customer=await acc.call('/me')}catch{customer=null}
 syncAccountButton()
 const token=new URLSearchParams(location.search).get('reset')
 if(token)openReset99(token)
})()
