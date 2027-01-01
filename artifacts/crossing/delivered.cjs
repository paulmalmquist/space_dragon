// Run node artifacts/crossing/check.cjs once the film and chapters are in place.
const {chromium}=require('C:/Projects/space_dragon/node_modules/playwright')
const assert=require('node:assert/strict')
const path=require('node:path')
const {pathToFileURL}=require('node:url')
const fs=require('node:fs')
for(const name of ['Watch.html','Evenfall.mp4','chapters.js'])assert(fs.statSync(path.join('C:/Users/paulm/Downloads/Evenfall - LIFELIKE walkthrough',name)).size>0,name)
;(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true})
 try{
  const page=await browser.newPage({viewport:{width:1366,height:768}})
  const click=q=>page.locator(q).click(),errors=[]
  page.setDefaultTimeout(15000)
  page.on('pageerror',e=>errors.push(String(e)))
  page.on('request',r=>{if(!r.url().startsWith('file:'))errors.push(r.url())})
  await page.goto(pathToFileURL(path.join('C:/Users/paulm/Downloads/Evenfall - LIFELIKE walkthrough','Watch.html')).href)
  const t=await page.evaluate(()=>window.tour)
  assert(t&&t.frames>0&&t.fps===60&&Array.isArray(t.chapters)&&t.chapters.length>1,'Missing chapters.js data')
  assert(Number.isInteger(t.jumpStart)&&t.jumpStart>=0&&t.jumpStart<t.frames,'Incorrect jumpStart')
  for(const [i,c] of t.chapters.entries()){
   assert(c.title&&Number.isInteger(c.frame)&&c.frame>=0&&c.frame<t.frames&&(!i||t.chapters[i-1].frame<c.frame),'Chapter '+(i+1))
  }
  const media=await page.waitForFunction(()=>{
    const v=document.querySelector('video')
    if(v.error)throw Error(v.error.message)
    return v.readyState>=2&&[v.videoWidth,v.videoHeight,v.duration]
  }).then(h=>h.jsonValue())
  assert(media[0]>0&&media[1]>0&&Math.abs(media[2]-t.frames/t.fps)<.05,'Duration disagreement '+JSON.stringify(media))
  const at=n=>page.waitForFunction(n=>{
    const v=document.querySelector('video')
    return v.paused&&!v.seeking&&v.readyState>=2&&Math.abs(v.currentTime*60-n)<.55&&Number(document.querySelector('#seek').value)===n
  },n)
  const running=n=>page.waitForFunction(n=>{
    const v=document.querySelector('video')
    return !v.paused&&!v.seeking&&v.currentTime*60>n+3
  },n)
  const layout=async desktop=>{
    const measures=await page.evaluate(()=>{
       const rect=s=>document.querySelector(s).getBoundingClientRect()
       const v=rect('video'),p=rect('#player')
       return {width:v.width,height:v.height,overflow:document.documentElement.scrollWidth-innerWidth,
        controls: Array.from(document.querySelectorAll('button,input')).filter(b=>b.offsetWidth>0).every(b=>{
           const r=b.getBoundingClientRect()
           return r.left>=0&&r.right<=innerWidth+1&&(b.closest('#chapters')||r.bottom<=innerHeight+1)
        }),bar:rect('#bar').top>=v.bottom-.5,side:rect('aside').left>=p.right-.5,below:rect('aside').top>=p.bottom-.5,
        bottom:p.bottom<=innerHeight+1}
    })
    assert(measures.overflow<=1&&measures.controls&&measures.bar&&measures.bottom&&(desktop?measures.side:measures.below),JSON.stringify(measures))
    return [measures.width,measures.height].map(Math.round)
  }
  const desktop=await layout(true); await page.screenshot({path:'Final/view.jpg', quality:88})
  assert(await page.locator('header').innerText().then(x=>x.includes('Evenfall')&&x.includes('LIFELIKE')))
  const chapters=page.locator('#chapters button')
  assert.equal(await chapters.count(),t.chapters.length)
  for(const [i,c] of t.chapters.entries()){
    await chapters.nth(i).click()
    await at(c.frame)
    assert.equal(await page.locator('#title').textContent(),c.title)
    assert.equal(await page.locator('#detail').textContent(),c.detail||'')
    assert.equal(await page.locator('#chapters [aria-current=true]').count(),1)
    assert.equal(await chapters.nth(i).getAttribute('aria-current'),'true')
  }
  const target=Math.floor(t.frames/2)
  async function scrub(n){
    await page.locator('#seek').evaluate((el,n)=>{el.value=n;el.dispatchEvent(new Event('input'))},n)
    await at(n)
  }
  await scrub(target)
  await click('#next');await at(target+1)
  await click('#prev');await at(target)
  for(const [i,rate] of [.25,.5,1].entries()){
   await page.locator('[data-speed]').nth(i).click()
   assert.equal(await page.locator('video').evaluate(v=>v.playbackRate),rate)
  }
  await click('#sound');assert(await page.locator('video').evaluate(v=>v.muted))
  await click('#sound');assert(await page.locator('video').evaluate(v=>!v.muted))
  await click('#play');await running(target);await click('#play')
  assert(await page.locator('video').evaluate(v=>v.paused))
  await page.evaluate(()=>{
    const v=document.querySelector('video')
    window.jumps=[]
    v.addEventListener('seeking',()=>window.jumps.push(v.currentTime*60))
  })
  await click('#jump');await running(t.jumpStart)
  await click('#play')
  const start=await page.evaluate(()=>window.jumps[0])
  assert(Math.abs(t.jumpStart-start)<2,'Hyperspace start does not match '+start)
  await scrub(t.frames-10)
  await click('#play');await page.waitForFunction(()=>document.querySelector('video').ended)
  await click('#play');await running(0)
  assert(await page.locator('video').evaluate(v=>v.currentTime<2))
  await click('#play')
  if(await page.locator('#expand').isVisible()){
    await click('#expand')
    await page.waitForFunction(()=>document.fullscreenElement?.id==='player')
    await click('#expand')
    await page.waitForFunction(()=>!document.fullscreenElement)
  }
  await page.setViewportSize({width:390,height:844})
  const mobile=await layout(false)
  await chapters.last().click()
  await at(t.chapters.at(-1).frame)
  await click('#restart');await running(0);await click('#play')
  assert(await page.locator('video').evaluate(v=>v.currentTime<2))
  assert(await page.locator('#warn').isHidden())
  assert.deepEqual(errors,[])
  console.log(JSON.stringify({media,chapters:t.chapters.length,desktop,mobile,jumpFrame:Math.floor(start),playback:'passed'}))
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})

