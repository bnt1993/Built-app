const {test}=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');
const html=fs.readFileSync(path.join(__dirname,'..','Checking.html'),'utf8');
const source=html.slice(html.indexOf('    function chuanHoaTimKiem('),html.indexOf('    function coTuGanDung('));
function context(headers,rows){
  const c=vm.createContext({tieuDeCot:headers,tatCaDuLieu:[headers,...rows]});
  vm.runInContext(source,c);
  return c;
}
test('secondary SAP/Material headers resolve to BM, never primary SAP',()=>{
  for(const header of ['SAP Code','Material Number','Material Code','Mã SAP','SAP','BM No']){
    const c=context(['SAP','Description','MPN',header],[['00123','Motor','P1','10409348, 10460006']]);
    assert.equal(c.chiSoCotBmChinhXac(),3,header);
    const row=c.tatCaDuLieu[1];
    const rec={sap:row[0],desc:'motor',part:'p1',bmno:row[c.chiSoCotBmChinhXac()],bmCompact:'1040934810460006',all:row.join(' ').toLowerCase()};
    for(const [scope,q] of [['sap','00123'],['desc','Motor'],['part','P1'],['bmno','10460006'],['all','10460006']])
      assert.equal(c.khopTuKhoaVatTu(rec,q,scope,false),true,scope);
    assert.equal(c.khopTuKhoaVatTu(rec,'00123','bmno',false),false);
  }
});
test('explicit BM wins; missing BM never falls back to unrelated columns',()=>{
  assert.equal(context(['SAP','Description','SAP Code','BM No'],[]).chiSoCotBmChinhXac(),3);
  assert.equal(context(['SAP','Description','MPN'],[]).chiSoCotBmChinhXac(),-1);
});
test('MPN is recognized by actual stock index configuration',()=>{
  const match=html.match(/const chiSoPart=cotTheoTenTimKiem\(\[([\s\S]*?)\],-1\);/);
  assert.ok(match);
  const c=context(['SAP','Description','MPN','Stock','Price','Group'],[]);
  assert.equal(vm.runInContext('cotTheoTenTimKiem(['+match[1]+'],-1)',c),2);
  c.tieuDeCot=['SAP','Description','Stock','Price','Group'];
  assert.equal(vm.runInContext('cotTheoTenTimKiem(['+match[1]+'],-1)',c),-1);
});
