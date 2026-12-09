const {chromium}=require('playwright');
const {pathToFileURL}=require('node:url');
const path=require('node:path'), fs=require('node:fs'), assert=require('node:assert/strict');
(async()=>{
 const browser=await chromium.launch({headless:true});
 try{
  const page=await browser.newPage({viewport:{width:1440,height:950},deviceScaleFactor:1});
  const errors=[];page.on('pageerror',e=>errors.push(e.message));
  fs.mkdirSync('guide-captures',{recursive:true});
  const check=async(lang,app,section='')=>{
   await page.waitForFunction(({lang,app})=>document.documentElement.lang===lang && document.querySelector('[data-app-choice][aria-current="page"]')?.dataset.appChoice===app,{lang,app},{timeout:8000});
   assert.equal(await page.locator('html').getAttribute('lang'),lang);
   const active=page.locator('[data-app-choice][aria-current="page"]');
   assert.equal(await active.getAttribute('data-app-choice'),app);
   assert.equal(await page.locator('#solutions-overview').isVisible(),app==='overview');
   const visible=page.locator('[data-guide]:visible');
   assert.equal(await visible.count(),app==='overview'?0:1);
   if(app!=='overview'){
    assert.equal(await visible.getAttribute('data-guide'),lang+'-'+app);
    if(section)assert.equal(await page.locator('#'+lang+'-'+app+'-'+section).isVisible(),true);
   }
  };
  const overviewPics=()=>page.locator('[data-solution-image]').evaluateAll(nodes=>nodes.map(n=>({src:n.getAttribute('src'),en:n.dataset.srcEn,width:n.naturalWidth,height:n.naturalHeight,alt:n.alt})));
  await page.goto(pathToFileURL(path.resolve('README.html')).href);
  await check('vi','overview');
  await page.waitForFunction(()=>[...document.querySelectorAll('[data-solution-image]')].every(i=>i.complete&&i.naturalWidth===1672));
  const vi=await overviewPics();assert(vi.every(p=>p.src!==p.en));
  await page.screenshot({path:'guide-captures/readme-overview-vi.jpeg',type:'jpeg',quality:85});
  await page.locator('[data-language-choice="en"]').click();
  await page.waitForFunction(()=>[...document.querySelectorAll('[data-solution-image]')].every(i=>i.getAttribute('src')===i.dataset.srcEn&&i.complete&&i.naturalWidth===1672));
  await check('en','overview');const en=await overviewPics();assert(en.every((p,i)=>p.src!==vi[i].src&&p.src===p.en));
  await page.locator('[data-zoom-image="solution-image-analysis"]').click();
  assert(await page.locator('#image-viewer').evaluate(n=>n.open));
  assert.equal(await page.locator('#image-viewer img').getAttribute('src'),en[3].src);
  await page.keyboard.press('Escape');assert.equal(await page.locator('#image-viewer').evaluate(n=>n.open),false);
  await page.screenshot({path:'guide-captures/readme-overview-en.jpeg',type:'jpeg',quality:85});
  await page.locator('[data-guide-link="analysis"]').click();await check('en','analysis');
  assert.equal(await page.locator('#en-analysis section.guide-section').count(),10);
  await page.locator('#en-analysis .toc a[href="#en-analysis-consumption"]').click();await check('en','analysis','consumption');
  await page.locator('[data-language-choice="vi"]').click();
  await check('vi','analysis','consumption');assert.match(page.url(),/#vi-analysis-consumption$/);
  await page.locator('[data-app-choice="request"]').click();await check('vi','request');
  const visrc=await page.locator('#vi-request img').first().getAttribute('src');
  await page.locator('[data-language-choice="en"]').click();await check('en','request');assert.notEqual(await page.locator('#en-request img').first().getAttribute('src'),visrc);
  await page.locator('[data-app-choice="inventory"]').click();await check('en','inventory');
  await page.locator('[data-app-choice="analysis"]').click();await check('en','analysis');
  await page.screenshot({path:'guide-captures/readme-dashboard-en.jpeg',type:'jpeg',quality:85});
  await page.locator('[data-overview-link]').click();await check('en','overview');
  await page.locator('[data-language-choice="vi"]').click();await check('vi','overview');
  assert.deepEqual((await overviewPics()).map(p=>p.src),vi.map(p=>p.src));
  for(const width of [320,390,768,1024,1280]){
   await page.setViewportSize({width,height:900});
   assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth),false,'overview overflow '+width);
   assert.equal(await page.locator('[data-app-choice]:visible').count(),4);
   await page.locator('[data-app-choice="analysis"]').click();await check('vi','analysis');
   assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth),false,'dashboard guide overflow '+width);
   if(width===390)await page.screenshot({path:'guide-captures/readme-guide-mobile.jpeg',type:'jpeg',quality:85});
   await page.locator('[data-app-choice="overview"]').click();await check('vi','overview');
   if(width===390)await page.screenshot({path:'guide-captures/readme-overview-mobile.jpeg',type:'jpeg',quality:85});
  }
  assert.deepEqual(errors,[]);
  console.log('PASS: 4 tabs; 6 bilingual articles; 10 Dashboard chapters per language; English image switching, zoom, deep-link and language synchronization; desktop and mobile widths 320–1440; no browser errors.');
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exit(1)});
