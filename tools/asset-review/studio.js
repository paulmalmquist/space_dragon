import {skinResponse} from './skin.js'
import * as THREE from 'three'
import { OrbitControls } from 'three/addons/controls/OrbitControls.js'
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js'
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js'
const $ = id => document.getElementById(id)
const studio = $('studio'), scene = new THREE.Scene()
const renderer = new THREE.WebGLRenderer({alpha:true,antialias:true,preserveDrawingBuffer:true})
renderer.setPixelRatio(Math.min(2,Math.max(1.45,window.devicePixelRatio)))
renderer.toneMapping=THREE.ACESFilmicToneMapping
renderer.toneMappingExposure=.94
renderer.outputColorSpace=THREE.SRGBColorSpace
studio.prepend(renderer.domElement)
const camera=new THREE.PerspectiveCamera(22,1,.008,50)
const controls=new OrbitControls(camera, renderer.domElement)
controls.minDistance=.07
controls.maxDistance=13
controls.enableDamping=false
controls.zoomSpeed=1.3
controls.screenSpacePanning=true
controls.maxPolarAngle=Math.PI*.92
controls.minPolarAngle=.08*Math.PI
// OrbitControls keeps the camera, target and distance alive when a mesh
// changes. Mark a manual view on actual movement, not on pointer-down.
let manual=false, applyingPreset=false
controls.addEventListener('change',()=>{
 if(applyingPreset)return
 if(object){
  manual=true
  setActive('data-angle','')
 }
 render()
})
const pmrem=new THREE.PMREMGenerator(renderer)
const env=new RoomEnvironment()
scene.environment=pmrem.fromScene(env,.045).texture
env.dispose()
pmrem.dispose()
scene.environmentIntensity=.47
const key=new THREE.DirectionalLight(0xffefda,2.03)
key.position.set(-3,4,4)
const fill=new THREE.DirectionalLight(0xdfefff,1.02)
fill.position.set(4,.6,2)
const rim=new THREE.DirectionalLight(0xe0efff,2.08)
rim.position.set(2,2,-4)
scene.add(key,fill,rim)
const canvas=document.createElement('canvas')
canvas.width=canvas.height=256
const brush=canvas.getContext('2d'),shadow=brush.createRadialGradient(128,128,0,128,128,127)
shadow.addColorStop(0,'rgba(31,38,46,0.22)')
shadow.addColorStop(.35,'rgba(42,48,57,0.12)')
shadow.addColorStop(1,'rgba(42,48,57,0)')
brush.fillStyle=shadow
brush.fillRect(0,0,256,256)
const pad=new THREE.Mesh(new THREE.PlaneGeometry(1,1),new THREE.MeshBasicMaterial({map:new THREE.CanvasTexture(canvas),transparent:true,opacity:.93,depthWrite:false,toneMapped:false}))
pad.rotation.x=-Math.PI/2
scene.add(pad)
const label=name=>window.labels?.[name]||name
for (const button of document.querySelectorAll('[data-name]')) button.textContent=label(button.dataset.name)
const names=window.focusStudy?['Luke']:['Luke','Paul','Maria','Luna','Lyla'], options=['Everyday','Suit']
const parameters=new URLSearchParams(location.hash.slice(1))
const known=(array,value,fallback)=>array.includes(value)?value:fallback
let person=known(names,parameters.get('person'),'Luke'),style=known(options,parameters.get('look'),'Everyday')
let view=known(['Full','Face','Detail','Hands'],parameters.get('view'),'Face')
let quadView=null
let angle=Number(parameters.get('angle')||0),wire=false,side=false
let object,box,head,eyes,keyId,version=0,downloadUrl
let revision=parameters.get('version')==='original'?'original':'study'
const loader=new GLTFLoader()
const setActive=(attr,n)=>document.querySelectorAll('['+attr+']').forEach(b=>b.setAttribute('aria-pressed',String(b.getAttribute(attr)===String(n))))
function render(){renderer.render(scene,camera)}
function focus(keepView=false){
 if(!keepView)manual=false
 if(!object)return
 // Leave both position and target untouched, including pans. Reconstructing
 // from azimuth and distance would lose elevation and the offset pivot.
 if(!manual)applyPreset()
 render()
 setActive('data-view',view)
 setActive('data-angle',manual?'':angle)
 history.replaceState(null,'','#'+new URLSearchParams({person,look:style,view,angle,version:revision}))
}
function applyPreset(){
 const dim=box.getSize(new THREE.Vector3())
 const target=box.getCenter(new THREE.Vector3())
 let height=Math.max(dim.y*1.29,dim.x*1.18/camera.aspect)
 if(view==='Face'){
  head.getCenter(target)
  const h=head.getSize(new THREE.Vector3())
  if(person==='Maria'&&!object.getObjectByName('Sclera_and_iris'))h.y*=.78
  target.y=box.max.y-h.y*.58
  if(object.getObjectByName('Sclera_and_iris')){target.y=box.max.y-h.y*.535;h.y*=1.11}
  target.z=(head.min.z+head.max.z)/2
  height=Math.max(h.y*1.53,h.x*1.23/camera.aspect)
 }else if(view==='Detail'){
  const e=eyes.getSize(new THREE.Vector3())
  eyes.getCenter(target)
  const span=Math.max(.045,e.x/1.38)
  target.y-=.48*span
  target.z-=.14*span
  height=span*Math.max(2.79,2.36/camera.aspect)
 }else if(view==='Hands'){
  target.x=box.max.x-dim.y*.036
  let handY=0,handZ=0,handX=0,count=0
  object.traverse(n=>{
   if(!n.isMesh)return
   const attr=n.geometry.getAttribute('position'),p=new THREE.Vector3()
   for(let i=0;i<attr.count;i++){
    p.fromBufferAttribute(attr,i).applyMatrix4(n.matrixWorld)
    const fraction=(p.y-box.min.y)/dim.y
    if(p.x>dim.y*.133&&fraction>.27&&fraction<.49){
      handX+=p.x;handY+=p.y;handZ+=p.z;count++
    }
   }
  })
  if(count){target.x=handX/count;target.y=handY/count;target.z=handZ/count}
  height=dim.y*Math.max(.23,.22/camera.aspect)
 }
 const dist=height/(2*Math.tan(camera.fov*Math.PI/360))
 const a=angle*Math.PI/180
 controls.target.copy(target)
 camera.position.copy(target).add(new THREE.Vector3(Math.sin(a),view==='Full'?.024:.012,Math.cos(a)).multiplyScalar(dist))
 applyingPreset=true
 try{controls.update()}finally{applyingPreset=false}
}
function resize(){
 const w=studio.clientWidth,h=studio.clientHeight
 renderer.setSize(w,h)
 camera.aspect=w/h
 camera.updateProjectionMatrix()
 focus(true)
}
new ResizeObserver(resize).observe(studio)
resize()
function clear(){
 if(!object)return
 if(quadView){
   object.remove(quadView)
   quadView.geometry.dispose()
   quadView.material.dispose()
   quadView=null
 }
 scene.remove(object)
 object.traverse(n=>{
  if(!n.isMesh)return
  n.geometry.dispose()
  for(const p of Object.values(n.material)){if(p?.isTexture){p.dispose();p.source?.data?.close?.()}}
  n.material.dispose()
 })
 object=null
}
function imageMode(draw=true){
 if(!object)return
 object.traverse(n=>{if(n.isMesh)n.material.wireframe=wire&&!quadView})
 if(quadView)quadView.visible=wire
 $('wire').textContent=quadView?'Face loops':'Wireframe'
 key.position.set(side?-6:-3,side?1.0:4,side?.6:4)
 fill.intensity=side?.35:(quadView?.475:.69)
 scene.environmentIntensity=side?.32:(quadView?.392:.47)
 $('light').setAttribute('aria-pressed',String(side))
 $('wire').setAttribute('aria-pressed',String(wire))
 if(draw)render()
}
async function load(){
 const request=++version
 $('review').disabled=true
 $('decisionState').textContent=""
 clear()
 keyId=person.toLowerCase()+'-'+style.toLowerCase()
 const modelKey=(revision==='study'?'study-':'')+keyId
 $('revision').textContent=revision==='study'?(window.focusStudy?'Face test':'Human base'):'Previous portrait'
 $('switchVersion').textContent=revision==='study'?'See previous':'See latest'
 $('switchVersion').setAttribute('aria-pressed',String(revision==='original'))
 const info=window.inspection[modelKey]
 if(downloadUrl)URL.revokeObjectURL(downloadUrl)
 $('source').removeAttribute('href')
 $('source').hidden=true
 delete studio.dataset.loaded
 delete studio.dataset.version
 setActive('data-name',person)
 setActive('data-look',style)
 $('person').textContent=label(person)
 $('which').textContent=style==='Suit'?'Suit · open face':'Everyday clothes'
 $('prompt').textContent=revision==='study'?window.notices[keyId]:'Previous portrait. Press B or choose See latest to compare the smile and skin at this angle.'
 $('meta').textContent='Reading model'
 $('source').download=info.path.split('/').pop()
 $('finger').textContent=info.hash.slice(0,12)
 $('loading').textContent='Loading '+label(person)+'…'
 $('loading').hidden=false
 const tag=document.createElement('script')
 tag.src=info.script||'./Models/'+modelKey+'.js'
 try{
  const buffer=await new Promise((resolve,reject)=>{
   tag.onload=()=>{const data=window.glbBytes;window.glbBytes=null;resolve(data)}
   tag.onerror=()=>reject(new Error('Missing model data'))
   document.head.append(tag)
  })
  if(request!==version)return
  const bytes=Uint8Array.fromBase64?Uint8Array.fromBase64(buffer):Uint8Array.from(atob(buffer),c=>c.charCodeAt(0))
  const gltf=await loader.parseAsync(bytes.buffer,'')
  if(request!==version)return
  downloadUrl=URL.createObjectURL(new Blob([bytes],{type:'model/gltf-binary'}))
  $('source').href=downloadUrl
  $('source').hidden=false
  object=gltf.scene
  object.updateMatrixWorld(true)
  box=new THREE.Box3().setFromObject(object,true)
  head=new THREE.Box3()
  eyes=new THREE.Box3()
  let triangles=0
  object.traverse(n=>{
   if(!n.isMesh)return
   skinResponse(n)
   if(/head/i.test(n.name))head.expandByObject(n,true)
   if(/corneal/i.test(n.material.name)){
    // Corneal film and skin share the head position accessor. Only the
    // film's referenced vertices establish the detail camera's pivot.
    const a=n.geometry.getAttribute('position'),ix=n.geometry.index,p=new THREE.Vector3()
    for(let i=0;i<ix.count;i++)eyes.expandByPoint(p.fromBufferAttribute(a,ix.getX(i)).applyMatrix4(n.matrixWorld))
   }
   triangles+=(n.geometry.index?.count??n.geometry.attributes.position.count)/3
   if(n.material.map)n.material.map.anisotropy=Math.min(8,renderer.capabilities.getMaxAnisotropy())
  })
  const source=object.getObjectByName('Head')?.userData
  if(source?.quads){
    const geometry=new THREE.BufferGeometry()
    const verts=new THREE.Float32BufferAttribute(source.cageMM.map(x=>x*.001),3)
    const loop=source.quads, lines=[]
    for(let i=0;i<loop.length;i+=4){
      for(let k=0;k<4;k++)lines.push(loop[i+k],loop[i+((k+1)%4)])
    }
    geometry.setAttribute('position',verts)
    geometry.setIndex(lines)
    // Small depth bias keeps control edges visible on the smoothed skin.
    const ink=new THREE.LineBasicMaterial({color:0x0a333b,transparent:true,opacity:.84})
    ink.onBeforeCompile=shader=>{
      shader.vertexShader=shader.vertexShader.replace('#include <project_vertex>',
       '#include <project_vertex>\n gl_Position.z-=.00019*gl_Position.w;')
    }
    quadView=new THREE.LineSegments(geometry,ink)
    quadView.renderOrder=3
    object.add(quadView)
  }
  if(head.isEmpty())throw new Error('No head mesh')
  if(eyes.isEmpty())eyes.copy(head)
  const h=box.max.y-box.min.y
  pad.position.y=box.min.y-.001
  pad.scale.set(h*.52,h*.25,1)
  scene.add(object)
  $('meta').textContent=triangles.toLocaleString('en-US')+' triangles  ·  '+h.toFixed(2)+' m mesh'
  $('loading').hidden=true
  imageMode(false)
  focus(true)
  studio.dataset.loaded=keyId;studio.dataset.version=revision
  current=info.hash
  showDecision()
  $('review').disabled=false
 }catch(e){
  $('loading').textContent='Unable to display this model. Open its GLB below.'
  console.error(e)
 }finally{tag.remove()}
}
function bind(attr,fn){document.querySelectorAll('['+attr+']').forEach(b=>b.onclick=()=>fn(b.getAttribute(attr)))}
bind('data-name',n=>{if(n!==person)manual=false;person=n;load()})
bind('data-look',s=>{style=s;load()})
bind('data-angle',a=>{angle=Number(a);focus()})
bind('data-view',v=>{view=v;focus()})
$('switchVersion').onclick=()=>{revision=revision==='study'?'original':'study';load()}
$('switchVersion').title='Press B to compare versions at the same angle'
$('switchVersion').setAttribute('aria-keyshortcuts','B')
document.addEventListener('keydown',event=>{
 if(event.key.toLowerCase()!=='b'||event.repeat||event.isComposing||event.altKey||event.ctrlKey||event.metaKey)return
 if(!object||$('decision').open||event.target.isContentEditable||event.target.matches?.('input,textarea,select'))return
 event.preventDefault()
 $('switchVersion').click()
})
$('wire').onclick=()=>{wire=!wire;imageMode()}
$('light').onclick=()=>{side=!side;imageMode()}
$('reset').onclick=()=>{angle=0;side=wire=false;imageMode(false);focus()}

let current=''
const store='space-dragon-asset-review-v1'
let saved={}
try{saved=JSON.parse(localStorage.getItem(store)||'{}')}catch{}
function showDecision(){
 $('decisionState').textContent=saved[current]?.assessment||'Pending'
}
$('review').onclick=()=>{
 $('decisionTitle').textContent=[label(person),style,revision==='study'?'Natural':'Previous'].join(' · ')
 $('assessment').value=saved[current]?.assessment||'Pending'
 $('feedback').value=saved[current]?.feedback||''
 $('decision').showModal()
}
$('reviewClose').onclick=()=>$('decision').close()
$('save').onclick=()=>{
 saved[current]={person:label(person),style,revision,sha256:current,assessment:$('assessment').value,feedback:$('feedback').value,reviewed:new Date().toISOString()}
 try{localStorage.setItem(store,JSON.stringify(saved));$('decision').close()}
 catch{$('stored').textContent='This browser blocked saving. Export your notes before closing.'}
 showDecision()
}
$('exportNotes').onclick=()=>{
 const a=document.createElement('a')
 a.href=URL.createObjectURL(new Blob([JSON.stringify(Object.values(saved),null,2)],{type:'application/json'}))
 a.download='Space Dragon - Model review.json'
 a.click()
 setTimeout(()=>URL.revokeObjectURL(a.href),5000)
}
load()
