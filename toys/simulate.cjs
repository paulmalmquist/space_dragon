// Optional headless regression. Requires @napi-rs/canvas. This is a simulated
// DOM and Web Audio graph, so use the check HTML separately in a browser.
const {readFileSync}=require('node:fs');
const {createCanvas,Path2D}=require('@napi-rs/canvas');
const {runInNewContext}=require('node:vm');
const {performance}=require('node:perf_hooks');
const html=readFileSync(process.argv[2]||'toys/Checks.local.html','utf8');
let out;
const elements=new Map();
class Element {
  constructor(id) {
    this.id=id; this.classList=new Set(); this.classList.remove=this.classList.delete;
    this.dataset={}; this.textContent=''; this.style={}; this.children=[];
  }
  getContext() {return createCanvas(960,540).getContext('2d');}
  focus(){}
  click(){this.onclick();}
  append(x){this.children.push(x);}
  prepend(x){out=x;}
  showModal(){this.open=true;}
  close(){this.open=false;}
  dispatchEvent(e){this['on'+e.type](e);}
}
class Input {
  constructor(type,opts){this.type=type; Object.assign(this,opts);}
  preventDefault(){}
}
class AudioContext {
  state='running';currentTime=0;
  createGain(){return {gain:{setValueAtTime(){},exponentialRampToValueAtTime(){},setTargetAtTime(){}},connect(){}};}
  createOscillator(){return {frequency:{},connect(node){return node;},start(){},stop(){}};}
}
const events={}, document={
  getElementById(id) {
    if(!elements.has(id)) elements.set(id,new Element(id));
    return elements.get(id);
  },
  createElement:id=>new Element(id),body:new Element('body'),
  querySelectorAll:()=>elements.get('events').children,
  addEventListener:(name,f)=>{events[name]=f;}
};
const storage={getItem(){return null;},setItem(){throw Error('unexpected write');}};
const window={document,Path2D,AudioContext,localStorage:storage,sessionStorage:{},navigator:{},
  performance,PointerEvent:Input,KeyboardEvent:Input,
  addEventListener:document.addEventListener,dispatchEvent:e=>events[e.type](e)};
window.window=window;
runInNewContext(html.split('<script>')[1].split('</script>')[0],window).then(()=>{
  console.log(out.textContent);
  if(!out.textContent.includes('ALL PASS')) process.exitCode=1;
});
