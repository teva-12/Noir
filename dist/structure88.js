(()=>{
 if(catalog)return
const section=document.getElementById('structure')
section.innerHTML=`<h2 id="structTitle">Wallet Structure</h2><div class="orbitTitle">360°</div>
<div class="orbitStage"><canvas tabindex="0" aria-label="Nine Lives 3D wallet. Drag in any direction or use arrow keys. Use Q and E to roll." width="640" height="640"></canvas><svg aria-hidden="true" viewBox="0 0 560 560"></svg><output>Loading Nine Lives…</output></div>
<p>Drag in any direction · Twist with two fingers</p>
<div class="orbitBar"><button aria-pressed="true">Dimensions</button><button>Side view</button><button>Reset</button></div>
<p class="orbitSpecs">60 mm wide &nbsp;·&nbsp; 103 mm tall &nbsp;·&nbsp; 21 mm deep</p>
<p class="orbitNote">Approximate case dimensions, excluding the clasp and hinge.</p>`
const stage=section.querySelector('.orbitStage'),canvas=stage.querySelector('canvas'),svg=stage.querySelector('svg'),msg=stage.querySelector('output')
const [dims,side,reset]=section.querySelectorAll('button')
const {sin,cos,hypot,abs,PI}=Math
const initial=()=>[.28,-.54,0],scale=3.42
let matrix,renderer,frame=0,labels=true
function rotate(axis,ang){
 const i=(axis+1)%3,j=(axis+2)%3,c=cos(ang),s=sin(ang)
 for(let k=0;k<9;k+=3){
  const a=matrix[i+k],b=matrix[j+k]
  matrix[i+k]=a*c-b*s;matrix[j+k]=a*s+b*c
 }
}
function view([x,y,z]){
 placement.fill(0)
 matrix=[1,0,0,0,1,0,0,0,1]
 rotate(1,y);rotate(0,x);rotate(2,z);queue()
}
function queue(){if(!frame)frame=requestAnimationFrame(render)}
function render(){
 frame=0;if(!renderer)return
 renderer(matrix)
 stage.style.setProperty('--shadowWidth',Math.min(1.45,.52+.55*abs(matrix[0])+abs(matrix[3])))
 if(labels)measure()
}
const lengths=[60,103,21]
const placement=[0,0,0]
const marks=lengths.map(mm=>{
 const g=document.createElementNS(svg.namespaceURI,'g')
 g.innerHTML='<path/><line/><circle r="2.5"/><circle r="2.5"/><text text-anchor="middle" dominant-baseline="central">'+mm+' mm</text>'
 svg.append(g);return g
})
// Each box encloses the complete annotation, including its extension lines.
function separated(a,b){
 const x=b.cx-a.cx,y=b.cy-a.cy
 for(const [u,v] of [[a.dx,a.dy],[a.nx,a.ny],[b.dx,b.dy],[b.nx,b.ny]]){
  const radius=p=>p.w*abs(p.dx*u+p.dy*v)+p.h*abs(p.nx*u+p.ny*v)
  if(abs(x*u+y*v)>radius(a)+radius(b)+2)return true
 }
 return false
}
function layout(axes,previous){
 const choices=axes.map(([x,y],i)=>{
  const len=hypot(x,y)
  // At grazing angles the projected edge can vanish into a single point.
  if(len<(previous[i]?12:15))return []
  const dx=x/len,dy=y/len
  return [1,-1].map(sign=>{
   const nx=sign*dy,ny=-sign*dx
   let mx=280,my=280
   // Project both ends of the silhouette edge, retaining the tangential
   // displacement of the other two axes rather than centering on the canvas.
   axes.forEach(([u,v],j)=>{
    if(j===i)return
    const s=nx*u+ny*v>=0?1:-1
    mx+=s*u;my+=s*v
   })
   const offset=19
   const tx=mx+nx*offset,ty=my+ny*offset
   const preference=[-ny,-nx,(nx+ny)*.7][i]
   const score=1000+len+preference*2+(previous[i]===sign?12:0)
   return {tx,ty,nx,ny,dx,dy,sign,len,offset,score,cx:mx+nx*31,cy:my+ny*31,w:Math.max(len+4,i===1?44:38),h:20}
  })
 })
 let best=-1,result=[]
 function pick(picked,score){
  const i=picked.length
  if(i===3){if(score>best){best=score;result=picked.slice()}return}
  for(const item of choices[i]){
   if(picked.every(p=>!p||separated(p,item)))pick([...picked,item],score+item.score)
  }
  pick([...picked,null],score)
 }
 pick([],0)
 return result
}
function measure(){
 const axes=lengths.map((l,i)=>[matrix[3*i]*scale*l/2,-matrix[3*i+1]*scale*l/2])
 layout(axes,placement).forEach((item,i)=>{
  const g=marks[i]
  g.style.display=item?'':'none'
  placement[i]=item?.sign||0
  if(!item)return
  const {tx,ty,dx,dy,len,sign,offset}=item
  const flip=dx< -1e-7?-1:1
  const out=-sign*flip
  const [extensions,line,c1,c2,t]=g.children
  extensions.setAttribute('d',[-len,len].map(x=>'M'+x+' '+(-out*(offset-3))+'V'+out*4).join(' '))
  line.setAttribute('x1',-len);line.setAttribute('x2',len)
  c1.setAttribute('cx',-len);c2.setAttribute('cx',len)
  t.setAttribute('y',out*17)
  g.setAttribute('transform','translate('+tx+' '+ty+') rotate('+Math.atan2(dy*flip,dx*flip)*180/PI+')')
 })
}
const points=new Map()
canvas.onpointerdown=e=>{
 if(e.button!==0)return
 canvas.setPointerCapture(e.pointerId)
 points.set(e.pointerId,[e.clientX,e.clientY])
}
canvas.onpointermove=e=>{
 const prev=points.get(e.pointerId)
 if(!prev)return
 const x=e.clientX,y=e.clientY
 if(points.size===1){
  const dx=x-prev[0],dy=y-prev[1],factor=2*PI/canvas.clientWidth
  rotate(1,dx*factor);rotate(0,dy*factor)
 }else{
  const other=Array.from(points.values()).find(p=>p!==prev)
  rotate(2,Math.atan2(prev[1]-other[1],prev[0]-other[0])-Math.atan2(y-other[1],x-other[0]))
 }
 points.set(e.pointerId,[x,y]);queue()
}
canvas.onlostpointercapture=canvas.onpointerup=canvas.onpointercancel=e=>points.delete(e.pointerId)
canvas.onkeydown=e=>{
 const step={ArrowRight:[1,1],ArrowLeft:[1,-1],ArrowDown:[0,1],ArrowUp:[0,-1],q:[2,1],e:[2,-1]}[e.key]
 if(step){e.preventDefault();rotate(step[0],step[1]*PI/18);queue()}
}
dims.onclick=()=>{labels=!labels;svg.style.display=labels?'':'none';dims.setAttribute('aria-pressed',labels);queue()}
reset.onclick=()=>view(initial());side.onclick=()=>view([0,-PI/2,0])
view(initial())
async function load(){
 const response=await fetch('noir87.glb')
 if(!response.ok)throw Error('Model unavailable')
 const buffer=await response.arrayBuffer(),len=new DataView(buffer).getUint32(12,true)
 const model=JSON.parse(new TextDecoder().decode(new Uint8Array(buffer,20,len)))
 function bytes(index,Type){
  const v=model.bufferViews[index]
  return new Type(buffer,28+len+v.byteOffset,v.byteLength/Type.BYTES_PER_ELEMENT)
 }
 const attr=index=>bytes(model.accessors[index].bufferView,Float32Array)
 const parts=model.meshes[0].primitives.map(p=>bytes(model.accessors[p.indices].bufferView,Uint16Array))
 const img=new Image()
 img.src=URL.createObjectURL(new Blob([bytes(model.images[0].bufferView,Uint8Array)],{type:'image/png'}))
 await img.decode();URL.revokeObjectURL(img.src)
 const args=[attr(0),attr(1),attr(2),parts,img]
 const gl=canvas.getContext('webgl',{alpha:true,antialias:true})
 renderer=gl?hardware(gl,...args):software(...args)
 msg.hidden=true;queue()
 canvas.addEventListener('webglcontextlost',e=>e.preventDefault())
 canvas.addEventListener('webglcontextrestored',()=>{renderer=hardware(gl,...args);queue()})
}
function hardware(gl,P,N,T,parts,img){
 canvas.width=canvas.height=Math.min(1200,Math.max(700,Math.round(canvas.clientWidth*devicePixelRatio)))
 gl.viewport(0,0,canvas.width,canvas.height)
 const program=gl.createProgram()
 function shader(type,src){
  const s=gl.createShader(type);gl.shaderSource(s,src);gl.compileShader(s)
  if(!gl.getShaderParameter(s,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(s))
  gl.attachShader(program,s)
 }
 shader(gl.VERTEX_SHADER,`attribute vec3 p,n;attribute vec2 uv;uniform mat3 R;varying vec3 normal,pt;varying vec2 st;
 void main(){normal=R*n;pt=R*p;st=uv;gl_Position=vec4(pt.xy*12.2142857,-pt.z*10.,1.);}`)
 shader(gl.FRAGMENT_SHADER,`precision highp float;
 varying vec3 normal,pt;varying vec2 st;uniform sampler2D artwork;uniform int material;
 float band(float x,float c,float w,float f){return 1.-smoothstep(w,w+f,abs(x-c));}
 void main(){
 vec3 n=normalize(normal),v=normalize(vec3(0.,0.,.31)-pt),r=reflect(-v,n);
 float q=r.y-.25*r.x+.08*r.z;
 float l=.16+.43*smoothstep(-.5,.36,q)+.31*band(q,.18,.085,.18)+.25*band(q,-.32,.1,.14)-.19*band(q,-.12,.033,.06);
 l+=.55*band(r.x+.2*r.y,-.62,.084,.04)+.39*band(r.x-.18*r.y,.82,.11,.04)+.33*band(r.y,.78,.15,.085)+.24*band(r.x+.5*r.y,.23,.008,.028);
 vec3 color=vec3(.96,.99,1.02)*l+.02;
 if(material==2)color*=.22;
 if(material==1){
 float fres=.03+.74*pow(1.-clamp(dot(n,v),0.,1.),5.);
 vec2 edges=(.5-abs(st-.5))*vec2(49.44,92.44);
 float edge=min(edges.x,edges.y);
 color=mix(texture2D(artwork,st).rgb*(.62+.36*n.z-.04*n.x)*(.82+.18*smoothstep(0.,1.8,edge)),color,fres);
 color+=.023*band(q,.32,.09,.28)+.027*band(r.x+.2*r.y,-.62,.052,.12)+.42*band(edge,0.,.6,1.1)*band(abs(r.x),.55,.09,.14)*band(r.y,.1,.08,.17);
 }
 gl_FragColor=vec4(color,1.);}`)
 gl.linkProgram(program);gl.useProgram(program)
 function buffer(target,data){const b=gl.createBuffer();gl.bindBuffer(target,b);gl.bufferData(target,data,gl.STATIC_DRAW);return b}
 for(const [name,arr,size] of [['p',P,3],['n',N,3],['uv',T,2]]){
  buffer(gl.ARRAY_BUFFER,arr);const loc=gl.getAttribLocation(program,name)
  gl.enableVertexAttribArray(loc);gl.vertexAttribPointer(loc,size,gl.FLOAT,false,0,0)
 }
 const indices=parts.map(a=>buffer(gl.ELEMENT_ARRAY_BUFFER,a))
 gl.bindTexture(gl.TEXTURE_2D,gl.createTexture())
 gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,img)
 for(const key of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T])gl.texParameteri(gl.TEXTURE_2D,key,gl.CLAMP_TO_EDGE)
 gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR)
 gl.enable(gl.DEPTH_TEST);gl.enable(gl.CULL_FACE)
 const rot=gl.getUniformLocation(program,'R'),mat=gl.getUniformLocation(program,'material')
 return R=>{
  gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT)
  gl.uniformMatrix3fv(rot,false,R)
  indices.forEach((b,i)=>{gl.uniform1i(mat,i);gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,b);gl.drawElements(gl.TRIANGLES,parts[i].length,gl.UNSIGNED_SHORT,0)})
 }
}
// Software rasterizer for browsers without hardware 3D.
function software(P,N,T,parts,img){
 const size=canvas.width=canvas.height=560,ctx=canvas.getContext('2d')
 const tmp=document.createElement('canvas');tmp.width=img.width;tmp.height=img.height
 const c=tmp.getContext('2d');c.drawImage(img,0,0)
 const tex=c.getImageData(0,0,img.width,img.height).data
 const out=ctx.createImageData(size,size),rgba=out.data,z=new Float32Array(size*size)
 const V=new Float32Array(P.length),L=new Float32Array(P.length/3)
 return R=>{
  z.fill(-1);rgba.fill(0)
  for(let i=0;i<P.length;i+=3){
   for(let j=0;j<3;j++){
    const a=P[i]*R[j]+P[i+1]*R[j+3]+P[i+2]*R[j+6]
    V[i+j]=j===2?a:280+a*(j?-3420:3420)
   }
   const x=N[i]*R[0]+N[i+1]*R[3]+N[i+2]*R[6],y=N[i]*R[1]+N[i+1]*R[4]+N[i+2]*R[7]
   const k=y-.32*x-.8*V[i+2]+.001*(280-V[i+1])
   L[i/3]=Math.min(251,150+78*sin(8*k)+28*cos(17*k)+68*cos(10*x+.01*V[i]))
  }
  parts.forEach((indices,m)=>{
   for(let h=0;h<indices.length;h+=3){
    const A=indices[h],B=indices[h+1],C=indices[h+2],a=A*3,b=B*3,d=C*3
    const x=V[a],y=V[a+1],u=V[b]-x,v=V[b+1]-y,r=V[d]-x,s=V[d+1]-y,det=u*s-v*r
    if(det>=-1e-6)continue
    const xmax=Math.max(x,V[b],V[d]),ymax=Math.max(y,V[b+1],V[d+1]),xmin=Math.ceil(Math.min(x,V[b],V[d]))
    for(let j=Math.ceil(Math.min(y,V[b+1],V[d+1]));j<=ymax;j++)for(let k=xmin;k<=xmax;k++){
     const f=((k-x)*s-(j-y)*r)/det,g=((j-y)*u-(k-x)*v)/det,w=1-f-g
     if(f<-.00001||g<-.00001||w<-.00001)continue
     const idx=j*size+k,depth=w*V[a+2]+f*V[b+2]+g*V[d+2]
     if(depth<=z[idx])continue
     z[idx]=depth
     const light=(w*L[A]+f*L[B]+g*L[C])*(m===2?.22:1),p=idx*4
     if(m===1){
      const tx=Math.round((img.width-1)*(w*T[A*2]+f*T[B*2]+g*T[C*2])),ty=Math.round((img.height-1)*(w*T[A*2+1]+f*T[B*2+1]+g*T[C*2+1]))
      for(let q=0;q<3;q++)rgba[p+q]=tex[(ty*img.width+tx)*4+q]*.93+light*.05
     }else{rgba[p]=light*.97;rgba[p+1]=light;rgba[p+2]=light*1.03}
     rgba[p+3]=255
    }
   }
  })
  ctx.putImageData(out,0,0)
 }
}
function start(){load().catch(()=>{msg.textContent='Could not load the model. Tap Reset to retry.';reset.onclick=()=>location.reload()})}
if(window.IntersectionObserver){
 const observer=new IntersectionObserver(entries=>{if(entries.some(e=>e.isIntersecting)){observer.disconnect();start()}},{rootMargin:'650px'})
 observer.observe(section)
}else start()
})()
