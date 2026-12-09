const {chromium}=require('playwright');
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const root=process.cwd(),out=path.resolve('guide-captures');fs.mkdirSync(out,{recursive:true});
const portal=fs.readFileSync(path.join(root,'Spare_Parts_Portal.html'),'utf8');
const checking=fs.readFileSync(path.join(root,'Checking.html'),'utf8');
const apps=[
 {id:'stock',name:'Tra cứu tồn kho',path:'Checking.html',group:'Tra cứu',desc:'Tra nhiều mã SAP, xem hình ảnh và lịch sử vật tư.',tags:['SAP','tồn kho'],icon:'stock'},
 {id:'dashboard',name:'Dashboard & Phân tích kho',path:'Dashboard_Analysis.html',group:'Báo cáo',desc:'Theo dõi xuất, nhập, tồn và các cảnh báo.',tags:['Phân tích','Dashboard'],icon:'chart'},
 {id:'request',name:'Request Summary',path:'Request.html',group:'Báo cáo',desc:'Theo dõi yêu cầu vật tư và đối chiếu PO/GR.',tags:['PO','GR','Request'],icon:'orders'},
 {id:'mb5b',name:'Phân tích MB5B theo tuần',path:'MB5B_Weekly_Analysis.html',group:'Báo cáo',desc:'Phân tích số liệu xuất nhập tồn theo tuần.',tags:['SAP','MB5B'],icon:'chart'},
 {id:'layout',name:'Sơ đồ kho',path:'Layout WH.html',group:'Công cụ',desc:'Xem vị trí vật tư theo sơ đồ kho.',tags:['LX02','Vị trí'],icon:'layout'}
];
const stock=[['SAP','Description','Part No','Stock','Price','Unit','Reorder Point','Storage Location','Bin'],['DEMO1001','Motor 2.2 kW','M-22',16,4200000,'PC',5,'Hall 1','0101'],['DEMO1002','Bearing 6205','B-6205',3,155000,'PC',10,'Hall 1','0102'],['DEMO1003','Proximity sensor','S-18',0,780000,'PC',4,'Hall 1','0103']];
const history=[['Storage Location','Posting Date','Movement Type','Material','Qty in unit of entry','Unit of Entry','Amt.In'],['Hall 1','04/12/2026','OUTPUT','DEMO1001',-2,'PC',-8400000]];
(async()=>{
 const browser=await chromium.launch({headless:true});
 try{
  const page=await browser.newPage({viewport:{width:1440,height:980},deviceScaleFactor:1,acceptDownloads:true});
  const errors=[];page.on('pageerror',e=>errors.push(e.message));
  await page.route('**/*',r=>{
   const u=new URL(r.request().url());if(u.hostname!=='portal-demo.test')return r.abort();
   let body='',type='text/javascript';const f=decodeURIComponent(u.pathname.slice(1));
   // Synthetic catalog & demo stock only; all other requests are blocked or local.
   if(f==='Spare_Parts_Portal.html'){body=portal;type='text/html';}
   else if(f==='apps.js')body='window.PORTAL_APPS='+JSON.stringify(apps)+';';
   else if(f==='Checking.html'){body=checking;type='text/html';}
   else if(f==='data.js')body='window.duLieuCongTy='+JSON.stringify(stock)+';window.thoiGianCapNhat="DEMO";';
   else if(f==='History.js')body='window.materialHistory='+JSON.stringify(history)+';';
   else if(f==='Amount.js')body='window.amountData=[["04/12/2026",12000000]];';
   else if(f==='HistoryWorker.js')body=fs.readFileSync(path.join(root,f),'utf8');
   else if(f.endsWith('manifest.js'))body='window.MaterialImageManifest={version:2,complete:true,materials:{}};';
   else if(f==='Database.js'||f==='Database')body='window.duLieuCongTy='+JSON.stringify(stock)+';';
   else return r.fulfill({status:404,body:''});
   return r.fulfill({status:200,body:r.request().method()==='HEAD'?'':body,contentType:type,headers:{etag:'"demo"'}});
  });
  await page.goto('http://portal-demo.test/Spare_Parts_Portal.html');await page.waitForFunction(()=>document.getElementById('napps').textContent==='5');
  const shot=async(name,selector)=>{
   const opts={path:path.join(out,'launchpad-'+name+'.jpeg'),type:'jpeg',quality:84,animations:'disabled'};
   await page.waitForTimeout(150);
   if(selector)await page.locator(selector).screenshot(opts);else await page.screenshot(opts);
   console.log('CAPTURE',name);
  };
  await shot('home');
  const tile=page.locator('#grid [data-id="stock"]');
  await tile.locator('[data-action="pin"]').click();await tile.locator('[data-action="favorite"]').click();
  await page.locator('#sidebar [data-filter="fav"]').click();assert.equal(await page.locator('#grid .tile').count(),1);
  await shot('favorites');
  await page.locator('#sidebar [data-filter="all"]').click();await page.locator('#q').fill('tra cuu');
  assert.equal(await page.locator('#grid .tile').count(),1);await shot('search');
  await page.locator('#q').fill('');
  await page.keyboard.press('Control+k');await page.locator('#cmdInput').fill('dashboard');await shot('quick','#cmdOverlay .dialog');await page.locator('#cmdOverlay').evaluate(el=>el.close());
  await tile.locator('[data-action="open"]').click();
  await page.locator('#modal').waitFor({state:'visible'});
  await page.waitForFunction(()=>document.getElementById('opens').textContent==='1',{},{timeout:8000}).catch(()=>{});
  console.log('VIEWER',await page.locator('#viewerStatus').textContent(),await page.locator('#frame').getAttribute('src'),await page.locator('#opens').textContent());
  await page.waitForTimeout(500);await shot('viewer');
  await page.locator('#homeApp').click();
  if((await page.locator('#opens').textContent())==='0'){
    await tile.locator('summary').click();const popup=page.waitForEvent('popup');await tile.locator('[data-action="tab"]').click();const tab=await popup;await tab.close();await page.waitForFunction(()=>document.getElementById('opens').textContent!=='0');
  }
  await shot('recent');
  await page.locator('#historyBtn').click();await shot('history','#histOverlay .dialog');await page.locator('.closeHist').click();
  await tile.locator('summary').click();await shot('menu');await tile.locator('summary').click();
  await page.locator('#addBtn').click();await page.locator('#aName').fill('Kiểm tra hàng nhận');await page.locator('#aPath').fill('Goods_Receiving.html');await page.locator('#aGroup').fill('Công cụ');await page.locator('#aDesc').fill('Đối chiếu số lượng nhận theo mã vật tư.');await page.locator('#aTags').fill('SAP, GR');await page.locator('#aVersion').fill('1.0');await page.locator('#aUpdated').fill('2026-12-09');await page.locator('#iconPicker [data-icon="orders"]').click();await shot('editor','#addOverlay .dialog');await page.locator('.closeAdd').click();
  await page.locator('#settings').click();await shot('settings','#settingsPanel');
  const backup=page.waitForEvent('download');await page.locator('#exportSettings').click();assert.equal((await backup).suggestedFilename(),'portal-settings.json');
  await page.locator('#settingsClose').click();const catalog=page.waitForEvent('download');await page.locator('#exportApps').click();assert.equal((await catalog).suggestedFilename(),'apps.js');
  await page.locator('#theme').click();await shot('dark');await page.locator('#theme').click();
  // Demonstrate the genuine missing-file and retry UI with an intentionally unavailable demo route.
  await page.locator('#grid [data-id="mb5b"] [data-action="open"]').click();await page.waitForFunction(()=>document.getElementById('viewerStatus').textContent.includes('Không tìm thấy file'));await shot('error');await page.locator('#homeApp').click();
  console.log('VIEWER_PAGE_ERRORS',JSON.stringify(errors));console.log('PASS portal screenshots and demo interactions');
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exit(1)});
