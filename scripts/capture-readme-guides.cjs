const { chromium } = require('playwright');
const fs = require('node:fs');
const path = require('node:path');
const root = process.cwd();
const target = path.resolve('guide-captures');
fs.mkdirSync(target,{recursive:true});
const source = name => fs.readFileSync(path.join(root,name),'utf8');
const stock=[['SAP','Description','Part No','Stock','Price','Unit','Reorder Point','Storage Location','Bin'],
 ['DEMO1001','Motor 2.2 kW','M-22',16,4200000,'PC',5,'Hall 1','0101'],
 ['DEMO1002','Bearing 6205','B-6205',3,155000,'PC',10,'Hall 1','0102'],
 ['DEMO1003','Proximity sensor','S-18',0,780000,'PC',4,'Hall 1','0103'],
 ['DEMO1004','Solenoid valve','V-24',5,1350000,'PC',5,'Hall 1','0104'],
 ['DEMO1005','Timing belt','TB-200',24,180000,'PC',10,'Hall 1','0105'],
 ['DEMO1006','Hydraulic pump','P-55',4,13200000,'PC',2,'Hall 1','0106'],
 ['DEMO1007','Seal kit','SEAL-01',14,240000,'SET',5,'Hall 1','0107'],
 ['DEMO1008','Control relay','R-24',1,190000,'PC',8,'Hall 1','0108']];
const history=[['Storage Location','Posting Date','Movement Type','Material','Qty in unit of entry','Unit of Entry','Amt.In','Cost Center']];
const dates=[['15/01/2024','DEMO1006',-1,-13200000],['12/01/2025','DEMO1007',-2,-480000]];
for(const [d,s,q,a] of dates)history.push(['Hall 1',d,'OUTPUT',s,q,'PC',a,'5244041000']);
for(let m=1;m<=11;m++){
 const mm=String(m).padStart(2,'0');
 history.push(['Hall 1','05/'+mm+'/2026','INPUT','DEMO1001',7,'PC',7000000+m*160000,'5244041000'],['Hall 1','13/'+mm+'/2026','OUTPUT','DEMO1002',-4,'PC',-600000-m*12000,'5244042000'],['Hall 1','19/'+mm+'/2026','OUTPUT','DEMO1005',-8,'PC',-1440000,'5244033020'],['Hall 1','23/'+mm+'/2026','OUTPUT','DEMO1008',-3,'PC',-570000,'5244041000'],['Hall 2','20/'+mm+'/2026','OUTPUT','DEMO1002',-1,'PC',-155000,'5244041000']);
}
history.push(['Hall 1','01/12/2026','INPUT','DEMO1004',2,'PC',2700000,'5244041000'],['Hall 1','04/12/2026','OUTPUT','DEMO1002',-3,'PC',-465000,'5244042000']);
const amounts=Array.from({length:48},(_,n)=>{let x=new Date(Date.UTC(2026,0,5+n*7));return [String(x.getUTCDate()).padStart(2,'0')+'/'+String(x.getUTCMonth()+1).padStart(2,'0')+'/2026',95500000+n*830000+(n%5)*1500000]});
const po=[['Pur. Doc.','Item','Material','PO Quantity','OUn','Doc. Date','Supplier','Short Text']];
const gr=[['Purchase order','Item','Material','Movement Type','Qty in unit of entry','Unit of Entry','Material Document','Material Doc.Item','Posting Date']];
const req=[['File Name','SAP No','Requested date','Qty need to order','Status','PO No.','Hall','Description','Unit','Price(EUR)','Amount(EUR)','Supplier','OrderType']];
const names=['Motor 2.2 kW','Bearing 6205','Proximity sensor','Solenoid valve','Timing belt','Hydraulic pump','Seal kit','Control relay'];
for(let i=0;i<32;i++){const code=String(4810000000+i),sap='DEMO'+(1001+i%8),date='2026-11-'+String(i%22+1).padStart(2,'0');
 po.push([code,'10',sap,10,'PC',date,'Example Supplier '+(i%3+1),names[i%8]]);
 req.push(['DEMO_2026_WK'+String(45+i%4)+'.xlsx',sap,date,10,'Waiting for IR',i%4?code:'',i%2?'2':'1',names[i%8],'PC',25+i,250+i*10,'Example Planner '+(i%3+1),'Z1']);
 if(i%4>=2){gr.push([code,'10',sap,'101',i%4===2?5:10,'PC','DEMO-GR-'+i,'1',date]);if(i%4===2)gr.push([code,'10',sap,'102',1,'PC','DEMO-REV-'+i,'1',date]);}
}
async function routePage(page,filename){
 await page.route('**/*',async r=>{
 const u=new URL(r.request().url());let body='',contentType='text/javascript';
 if(u.hostname!=='guide-demo.test')return r.abort();
 if(r.request().method()==='HEAD')return r.fulfill({status:200,headers:{etag:'"guide-demo"'}});
 const name=u.pathname.slice(1);
 if(!name){body=source(filename);contentType='text/html';}
 else if(name==='data.js')body='window.duLieuCongTy='+JSON.stringify(stock)+';window.thoiGianCapNhat="DEMO / sample data";';
 else if(name==='History.js')body='window.materialHistory='+JSON.stringify(history)+';window.thoiGianCapNhatHistory="DEMO";';
 else if(name==='Amount.js')body='window.amountData='+JSON.stringify(amounts)+';';
 else if(name==='HistoryWorker.js')body=source(name);
 else if(name==='PO.js')body='window.duLieuPO='+JSON.stringify(po)+';';
 else if(name==='GR.js')body='window.duLieuGR='+JSON.stringify(gr)+';';
 else if(name==='Request.js')body='window.duLieuRequest='+JSON.stringify(req)+';';
 else if(name.endsWith('manifest.js'))body='window.MaterialImageManifest={version:2,complete:true,materials:{}};';
 else if(name==='Database.js'||name==='Database')body='window.duLieuCongTy='+JSON.stringify(stock)+';';
 else return r.fulfill({status:404,body:''});
 return r.fulfill({status:200,body,contentType});
 });
}
const sleep=(page,ms=300)=>page.waitForTimeout(ms);
async function shot(page,name,selector){
 const p=path.join(target,name+'.jpeg');
 if(selector){
  const l=typeof selector==='string'?page.locator(selector).first():selector;
  await l.waitFor({state:'visible',timeout:10000});await l.scrollIntoViewIfNeeded();await sleep(page,120);
  await l.screenshot({path:p,type:'jpeg',quality:82,animations:'disabled',timeout:20000});
 }else{
  await sleep(page,200);
  await page.screenshot({path:p,type:'jpeg',quality:82,animations:'disabled'});
 }
 console.log('CAPTURE',name,fs.statSync(p).size);
}
async function dashboard(browser){
 const page=await browser.newPage({viewport:{width:1680,height:1040},deviceScaleFactor:1,timezoneId:'Asia/Ho_Chi_Minh'});
 page.on('pageerror',e=>console.log('Dashboard browser error:',e.message));
 await page.clock.install({time:new Date('2026-12-09T03:00:00Z')});
 await routePage(page,'Dashboard_Analysis.html');
 await page.goto('http://guide-demo.test/',{waitUntil:'domcontentloaded'});
 await page.locator('#tab-dashboard').click();
 await page.waitForFunction(()=>typeof historyLoaded!=='undefined'&&historyLoaded&&typeof analyticsReady!=='undefined'&&analyticsReady,{},{timeout:30000});
 for(const lang of ['vi','en']){
  await page.locator('#lang-'+lang).click();await page.locator('#tab-dashboard').click();
  await page.locator('#dashboard-hall').selectOption('hall1');await page.locator('#dashboard-range-mode').selectOption('year');
  await page.locator('#dashboard-value-period').selectOption('month');await page.locator('#dashboard-usage-period').selectOption('month');
  await page.evaluate(()=>{window.scrollTo(0,0);document.querySelector('#view-dashboard').scrollTop=0;});await shot(page,'dashboard-'+lang+'-start');
  await shot(page,'dashboard-'+lang+'-value',page.locator('#insight-value-trend').locator('..'));
  await shot(page,'dashboard-'+lang+'-movement',page.locator('#insight-usage').locator('..'));
  await shot(page,'dashboard-'+lang+'-stock',page.locator('#warehouse-stock-coverage').locator('..'));
  await shot(page,'dashboard-'+lang+'-compare','#warehouse-compare-panel');
  await page.locator('#tab-analytics').click();
  await page.evaluate(()=>{window.scrollTo(0,0);document.querySelector('#view-analytics').scrollTop=0;});await shot(page,'dashboard-'+lang+'-analytics');
  await shot(page,'dashboard-'+lang+'-quality','#quality-upgrade-analytics');
  await shot(page,'dashboard-'+lang+'-risk','#risk-upgrade-analytics');
  await shot(page,'dashboard-'+lang+'-value-top',page.locator('#dashboard-limit').locator('xpath=ancestor::div[contains(@class,"analytics-table-card")][1]'));
  await shot(page,'dashboard-'+lang+'-out',page.locator('#dashboard-out-period').locator('xpath=ancestor::div[contains(@class,"analytics-table-card")][1]'));
  await shot(page,'dashboard-'+lang+'-dormant',page.locator('#dashboard-dormant-days').locator('xpath=ancestor::div[contains(@class,"analytics-table-card")][1]'));
  await shot(page,'dashboard-'+lang+'-consumption','#analytics-consumption-card');
  await shot(page,'dashboard-'+lang+'-export','.analytics-export');
 }
 await page.close();
}
async function request(browser){
 const page=await browser.newPage({viewport:{width:1680,height:1040},deviceScaleFactor:1,timezoneId:'Asia/Ho_Chi_Minh'});
 page.on('pageerror',e=>console.log('Request browser error:',e.message));
 await page.clock.install({time:new Date('2026-12-09T03:00:00Z')});
 await routePage(page,'Request.html');
 await page.goto('http://guide-demo.test/',{waitUntil:'domcontentloaded'});
 await page.locator('#lang-en').click();
 await page.waitForFunction(()=>document.querySelector('#stat-total').textContent.trim()==='32',{},{timeout:30000});
 await page.locator('#tab-request').click();
 await page.waitForFunction(()=>document.querySelector('#request-stat-total').textContent.trim()==='32',{},{timeout:30000});
 await page.evaluate(()=>window.scrollTo(0,0));
 // Keep the actual top navigation and source controls visible.
 await page.screenshot({path:path.join(target,'request-en-start.jpeg'),type:'jpeg',quality:82,clip:{x:0,y:0,width:1680,height:145}});
 await shot(page,'request-en-list');
 const rows=page.locator('#request-body tr');
 await rows.filter({hasText:'4810000002'}).first().dblclick();await shot(page,'request-en-detail','#request-dialog');await page.locator('#request-dialog-close').click();
 await page.locator('#tab-request-dashboard').click();
 await page.waitForFunction(()=>document.querySelectorAll('#dash-kpis .dash-metric').length>0,{},{timeout:30000});
 await page.evaluate(()=>window.scrollTo(0,0));
 await shot(page,'request-en-dashboard');
 await page.evaluate(()=>document.querySelector('.dash-grid').scrollIntoView({block:'start'}));await shot(page,'request-en-charts');
 await shot(page,'request-en-table','.dash-detail-panel');
 await page.locator('#tab-po-gr').click();await page.evaluate(()=>window.scrollTo(0,0));
 await shot(page,'request-en-po');
 await page.locator('#report-body tr').filter({hasText:'4810000002'}).first().dblclick();await shot(page,'request-en-gr','#details-dialog');await page.locator('#close-dialog').click();
 await page.locator('.source-details summary').click();
 await shot(page,'request-en-sources','.source-details');
 await page.close();
}
(async()=>{
 const browser=await chromium.launch({headless:true});
 const errors=[];
 try{for(const [name,fn] of [['dashboard',dashboard],['request',request]]){try{await fn(browser);}catch(e){console.error('CAPTURE ERROR',name,e);errors.push(name+': '+e.message);}}}
 finally{await browser.close();}
 if(errors.length){fs.writeFileSync(path.join(target,'errors.txt'),errors.join('\n'));process.exitCode=1;}
})().catch(e=>{console.error(e);process.exit(1)});
