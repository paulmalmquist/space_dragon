const {createCanvas,Path2D}=require('@napi-rs/canvas');
const {spawn,execFileSync}=require('node:child_process');
const {once}=require('node:events');
const {readFileSync}=require('node:fs');
require('node:fs').mkdirSync('artifacts/toys',{recursive:true});
const FPS=12;
const load=n=>readFileSync('toys/'+n+'.js','utf8');
const sources=['hand','street','quiet'].map(load).join('\n');
const shell=load('shell').split('const icons=')[0];
const loadToy=new Function('document','Path2D','name','mode',sources+'\n'+shell+'\nvariant=mode;return {hand:handToy,street:streetToy,quiet:quietToy}[name]();');
const lengths={hand:56,street:28,quiet:24};
async function film(name) {
 const canvas=createCanvas(960,540), ctx=canvas.getContext('2d'), n=lengths[name];
 const file=('artifacts/toys')+'/'+name;
 const ff=spawn('ffmpeg',['-hide_banner','-loglevel','error','-y','-f','rawvideo','-pixel_format','rgba','-video_size','960x540','-framerate',String(FPS),'-i','-','-an','-c:v','libx264','-threads','2','-preset','veryfast','-crf','18','-pix_fmt','yuv420p',file+'.mp4'],{stdio:['pipe','ignore','inherit']});
 const end=once(ff,'close');
 for(const mode of ['A','B']) {
   const toy=loadToy({getElementById:()=>canvas},Path2D,name,mode);
   let last='';
   for(let i=0;i<n*FPS;i++) {
     const t=i/FPS;
     let loud=0;
     if(name==='hand'){
       if(t===2||t===28||t===43) toy.press('act');
       if(t===2.5 && mode==='B') toy.release('act');
       if(t===10 && mode==='B') toy.press('act');
       if(t===(mode==='A'?10:10.25)||t===29||t===53) toy.release('act');
     }
     if(name==='street'){
       if([2,4,8,12,21].includes(t)){toy.press('act');toy.release('act')}
       if([6,10,18,19,20].includes(t)){toy.press('left');toy.release('left')}
       if(t===24)toy.tap(708,290);
     }
     if(name==='quiet'){
       const on=(t>=2 && t<6)||(t>=7&&t<12)||(t>=15&&t<16);
       loud=on?(mode==='B'?1:.6+.30*Math.sin(t*5)):0;
       if(mode==='B'&&[2,7,15].includes(t))toy.press('act');
       if(mode==='B'&&[6,12,16].includes(t))toy.release('act');
     }
     if(last!==toy.phase){last=toy.phase;console.log(name,mode,t.toFixed(2),last);}
     ctx.save();toy.draw();ctx.restore();
     if(!ff.stdin.write(canvas.data())) await once(ff.stdin,'drain');
     for(let j=0;j<5;j++) toy.tick(1/60,loud);
   }
   toy.stop?.();
 }
 ff.stdin.end();
 if ((await end)[0]!==0)throw new Error('encode failed');
 for(const mode of ['A','B']){
   const rate=name==='hand'?'1/2':'1',cells=n/(name==='hand'?2:1);
   execFileSync('ffmpeg',['-hide_banner','-loglevel','error','-y','-ss',mode==='A'?'0':String(n),'-i',file+'.mp4','-vf','fps='+rate+',scale=320:180,tile=4x'+(cells/4)+':padding=2:color=#222222','-frames:v','1','-q:v','2',file+mode+'.jpg']);
 }
}
Promise.all((process.argv.length>2?process.argv.slice(2):Object.keys(lengths)).map(film)).catch(err=>{console.error(err);process.exitCode=1});
