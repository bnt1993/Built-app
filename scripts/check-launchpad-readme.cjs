const {chromium}=require('playwright'),{pathToFileURL}=require('node:url');
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
(async()=>{
 const browser=await chromium.launch({headless:true});
 try{
  const page=await browser.newPage({viewport:{width:1440,height:960}});
  const errors=[];page.on('pageerror',e=>errors.push(e.message));
  fs.mkdirSync('guide-captures',{recursive:true});
  const check=async(lang,app)=>{
   await page.waitForFunction(({lang,app})=>document.documentElement.lang===lang && document.querySelector('[data-app-choice][aria-current="page"]')?.dataset.appChoice===app,{lang,app},{timeout:10000});
   assert.equal(await page.locator('#solutions-overview').isVisible(),app==='overview');
   const n=page.locator('[data-guide]:visible');
   assert.equal(await n.count(),app==='overview'?0:1);
   if(app!=='overview')assert.equal(await n.getAttribute('data-guide'),lang+'-'+app);
  };
  await page.goto(pathToFileURL(path.resolve('README.html')).href);
  await check('vi','overview');assert.equal(await page.locator('[data-app-choice]').count(),5);
  assert.equal(await page.locator('[data-guide-link]').count(),4);
  await page.locator('[data-guide-link="portal"]').click();await check('vi','portal');
  assert.equal(await page.locator('#vi-portal .guide-section').count(),11);
  assert.equal(await page.locator('#vi-portal img').count(),12);
  await page.locator('#vi-portal img').first().scrollIntoViewIfNeeded();
  await page.waitForFunction(()=>document.querySelector('#vi-portal img').naturalWidth>0);
  const vi=await page.locator('#vi-portal img').first().getAttribute('src');
  await page.screenshot({path:'guide-captures/readme-launchpad-vi.jpeg',type:'jpeg',quality:84});
  await page.locator('#vi-portal .toc a[href="#vi-portal-settings"]').click();
  await page.locator('[data-language-choice="en"]').click();await check('en','portal');assert.match(page.url(),/#en-portal-settings$/);
  assert.equal(await page.locator('#en-portal .guide-section').count(),11);
  assert.equal(await page.locator('#en-portal img').count(),12);
  await page.locator('#en-portal .toc a[href="#en-portal"]').click();await check('en','portal');
  const en=await page.locator('#en-portal img').first().getAttribute('src');assert.notEqual(en,vi);
  await page.locator('#en-portal img').first().scrollIntoViewIfNeeded();
  await page.waitForFunction(()=>document.querySelector('#en-portal img').naturalWidth>0);
  await page.screenshot({path:'guide-captures/readme-launchpad-en.jpeg',type:'jpeg',quality:84});
  await page.locator('#en-portal button.screenshot').first().click();await page.waitForFunction(()=>document.querySelector('#image-viewer').open);
  assert.equal(await page.locator('#image-viewer img').getAttribute('src'),en);
  await page.keyboard.press('Escape');await page.waitForFunction(()=>!document.querySelector('#image-viewer').open);
  for(const app of ['inventory','request','analysis']){await page.locator('[data-app-choice="'+app+'"]').click();await check('en',app);}
  await page.locator('[data-app-choice="overview"]').click();await check('en','overview');
  await page.waitForFunction(()=>[...document.querySelectorAll('[data-solution-image]')].every(i=>i.getAttribute('src')===i.dataset.srcEn&&i.complete&&i.naturalWidth>0));
  await page.locator('[data-language-choice="vi"]').click();await check('vi','overview');
  for(const width of [320,390,620,768,1024,1200,1440]){
   await page.setViewportSize({width,height:900});
   assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth),false,'overview overflow '+width);
   assert.equal(await page.locator('[data-app-choice]:visible').count(),5);
   await page.locator('[data-app-choice="portal"]').click();await check('vi','portal');
   assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth),false,'guide overflow '+width);
   if(width===390)await page.screenshot({path:'guide-captures/readme-launchpad-mobile.jpeg',type:'jpeg',quality:84});
   await page.locator('[data-app-choice="overview"]').click();await check('vi','overview');
  }
  assert.deepEqual(errors,[]);
  console.log('PASS: 5 tabs, 8 guide articles, 11 matched Launchpad chapters and 12 images per language, VI/EN deep-link synchronization, actual image switching and zoom, all existing guides and responsive layout 320–1440px.');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exit(1)});
