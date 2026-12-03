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
test('BM search uses only BM No even when SAP Code contains matching values',()=>{
  const headers=['Material','Material Description','Storage Bin','Available stock','Base Unit of Measure','Part No','Type order','Reorder point','Min lot size','Price','SAP Code','BM No'];
  const rows=[['100119425','Motor','041303','8','PC','P1','Z1','5','5','56561','10668020, 08746053',''],['100119426','Valve','041303','8','PC','P2','Z1','5','5','56561','10668020','08746053, 10518778']];
  const c=context(headers,rows);
  assert.equal(c.chiSoCotBmChinhXac(),11);
  for(const [i,row] of rows.entries()){
    const bmno=row[c.chiSoCotBmChinhXac()];
    const rec={bmno,bmCompact:bmno.replace(/[^a-z0-9]/g,''),all:row.join(' ').toLowerCase()};
    assert.equal(c.khopTuKhoaVatTu(rec,'08746053','bmno',false),i===1);
    assert.equal(c.khopTuKhoaVatTu(rec,'10668020','bmno',false),false);
    assert.equal(c.khopTuKhoaVatTu(rec,'10668020','all',false),true);
  }
});
test('missing BM No never falls back to SAP Code',()=>{
  assert.equal(context(['Material','SAP Code'],[]).chiSoCotBmChinhXac(),-1);
  assert.equal(context(['Material','BM No','SAP Code'],[]).chiSoCotBmChinhXac(),1);
});
test('MPN is recognized by actual stock index configuration',()=>{
  const match=html.match(/const chiSoPart=cotTheoTenTimKiem\(\[([\s\S]*?)\],-1\);/);
  assert.ok(match);
  const c=context(['SAP','Description','MPN','Stock','Price','Group'],[]);
  assert.equal(vm.runInContext('cotTheoTenTimKiem(['+match[1]+'],-1)',c),2);
  c.tieuDeCot=['SAP','Description','Stock','Price','Group'];
  assert.equal(vm.runInContext('cotTheoTenTimKiem(['+match[1]+'],-1)',c),-1);
});
