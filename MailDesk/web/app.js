'use strict';
const $=sel=>document.querySelector(sel);
const esc=s=>String(s??'').replace(/[&<>"']/g,k=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'})[k]);
const dict={
 home:'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z',
 clock:'M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0M12 6v6l4 2',
 history:'M3 11a9 9 0 1 1 2.5 7.3M3 4v7h7M12 7v5l3 2',
 copy:'M8 8h13v13H8zM4 16H3V3h13v1',
 template:'M4 3h16v18H4zM4 9h16M10 9v12',
 settings:'M3 6h4m5 0h9M3 18h9m5 0h4M7 6a2.5 2.5 0 1 1 5 0 2.5 2.5 0 1 1-5 0M12 18a2.5 2.5 0 1 1 5 0 2.5 2.5 0 1 1-5 0',
 lan:'M9 3h6v6H9zM3 15h6v6H3zM15 15h6v6h-6zM12 9v3m-6 3v-3h12v3',
 plus:'M12 5v14M5 12h14',right:'m9 6 6 6-6 6',arrow:'M4 12h16m-6-6 6 6-6 6',
 send:'M21 3 3 10l7 3 4 8 7-18Zm0 0L10 13',check:'m5 12 4 4L19 6',
 mail:'M3 5h18v14H3zM3 6l9 7 9-7',out:'M4 7V4h16v16H4v-3M2 8h11v9H2zM5 12.5a2.5 3 0 1 1 5 0 2.5 3 0 1 1-5 0M13 12l7-5',
 x:'M6 6l12 12M6 18 18 6',warn:'M12 3 2 20h20L12 3ZM12 9v4m0 3v.3',
 cal:'M4 5h16v16H4zM4 10h16M8 3v4m8-4v4M8 14h2m4 0h2m-8 3h2',
 refresh:'M20 10A8 8 0 0 0 6 6L3 9m0-6v6h6M4 14a8 8 0 0 0 14 4l3-3m0 6v-6h-6',
 menu:'M3 5h18M3 12h18M3 19h18',file:'M5 3h9l5 5v13H5zM14 3v6h5M9 13h6M9 17h4',
 box:'m3 7 9-5 9 5v10l-9 5-9-5zM3 7l9 5 9-5m-9 5v10M7.5 4.5l9 5',
 list:'M9 5h12M9 12h12M9 19h12M3 5l1 1 2-3M3 12l1 1 2-3M3 19l1 1 2-3',
 shield:'M12 3 4 6v5q0 7 8 11 8-4 8-11V6l-8-3Zm-4 9 3 3 5-6',
 inbox:'M2 14 6 5h12l4 9v5H2zM2 14h6l2 2h4l2-2h6',pause:'M8 5v14M16 5v14',play:'M6 4v16l14-8z',
 eye:'M2 12Q12-3 22 12 12 27 2 12zM9 12a3 3 0 1 1 6 0 3 3 0 1 1-6 0',
 edit:'M15 5l4 4m-16 12 5-1L21 7l-4-4L4 16z',trash:'M3 6h18m-15 0 1 15h10l1-15M9 6V3h6v3m-5 4v7m4-7v7',
 clip:'M20 11 11 20A6 6 0 0 1 3 12L12 3a4 4 0 0 1 6 6L9 18a2 2 0 0 1-3-3l8-8',search:'M17 10a7 7 0 1 1-14 0 7 7 0 1 1 14 0M15 15l6 6',
 logout:'M10 4H4v16h6m5-13 5 5-5 5M9 12h11',save:'M4 3h13l4 4v14H4zM8 3v6h8V3M8 21v-7h9v7'
};
const icon=(name,size=19)=>`<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${dict[name]}"/></svg>`;
const button=(a,label,ic='',cl='light',id='')=>`<button type="button" class="${cl}" data-act="${a}" data-id="${esc(id)}" title="${esc(label)}">${ic?icon(ic,18):''}${cl.includes('square')?`<span class="sr">${esc(label)}</span>`:esc(label)}</button>`;
const brand=`<div class="brand"><img src="/mark.svg" width="36" alt="">MailDesk</div>`;
const starters=[
 {name:'Bàn giao ca',ic:'list',color:'blue',mail:{subject:'Bàn giao ca • {{ngay}}',body:'Chào anh/chị,\n\nEm gửi thông tin bàn giao ca lúc {{gio}} ngày {{ngay}}.\n\n• Công việc đã hoàn tất\n• Hạng mục cần theo dõi\n• Ghi chú cho ca tiếp theo\n\nTrân trọng.',styled:true}},
 {name:'Báo cáo tồn kho',ic:'box',color:'mint',mail:{subject:'Báo cáo tồn kho ngày {{ngay}}',body:'Chào anh/chị,\n\nEm gửi báo cáo tồn kho ngày {{ngay}}.\n\n• Tồn đầu kỳ\n• Nhập trong ngày\n• Xuất trong ngày\n• Tồn cuối kỳ\n\nTrân trọng.',styled:true}},
 {name:'Nhắc việc',ic:'clock',color:'violet',mail:{subject:'Nhắc việc • {{ngay}}',body:'Chào anh/chị,\n\nNhờ anh/chị kiểm tra và cập nhật tiến độ công việc trong hôm nay.\n\nCảm ơn anh/chị!',styled:false}}
];
const pages={home:'Tổng quan',clock:'Hàng đợi',template:'Mẫu thư',history:'Lịch sử',lan:'Mạng nội bộ',settings:'Cài đặt'};
const states={waiting:['Chờ gửi','blue'],sending:['Đang xử lý','blue'],retry:['Chờ thử lại','amber'],submitted:['Đã chuyển Outlook','mint'],simulated:['Đã chạy thử','violet'],uncertain:['Cần kiểm tra','red'],failed:['Lỗi','red'],canceled:['Đã hủy','gray'],retried:['Đã tạo lại','gray']};
const active=j=>['waiting','sending','retry'].includes(j.state);
const pretty=t=>t?`${t.slice(11,16)} · ${t.slice(8,10)}/${t.slice(5,7)}/${t.slice(0,4)}`:'—';
const uid=()=>Array.from(crypto.getRandomValues(new Uint8Array(16)),b=>b.toString(16).padStart(2,'0')).join('');
let token=location.hash.slice(1)||sessionStorage.getItem('md')||'';
history.replaceState(null,'','/');
let model, page='home', busy=false, generation=0, flashTimer, current=null, search='',filter='',limit=20;
const test=()=>model.mode==='test';
const jobs=()=>model.jobs||[];
const subject=j=>j.mail.subject.replaceAll('{{ngay}}',pretty(j.originalDue).slice(8)).replaceAll('{{gio}}',j.originalDue.slice(11,16)).replaceAll('{{ghichu}}','');
function toast(text,err=false){
 const t=$('#toast'); t.textContent=text;t.className=err?'error':'';t.hidden=false;
 clearTimeout(flashTimer);flashTimer=setTimeout(()=>t.hidden=true,4500);
}
function login(reason=''){
 if($('#dialog').open) $('#dialog').close();
 $('#layout').hidden=true;$('#login').hidden=false;
 $('#login').innerHTML=`<form id="access" class="panel">${brand}<h2>Truy cập MailDesk</h2>
 <p>${location.protocol==='https:'?'Nhập mã cá nhân do quản trị viên cấp.':'Trên máy chủ, mở MailDesk từ biểu tượng ở khay hệ thống Windows để vào trang quản trị.'}</p>
 ${reason?`<p class="danger">${esc(reason)}</p>`:''}
 ${location.protocol==='https:'?'<label>Mã truy cập<input type="password" name="token" autocomplete="off" required></label><button class="primary">Đăng nhập</button>':''}</form>`;
}
async function api(action,data={}){
 const res=await fetch('/api',{method:'POST',headers:{'Content-Type':'application/json',Authorization:'Bearer '+token},body:JSON.stringify({action,...data}),signal:AbortSignal.timeout(25000)});
 const json=await res.json();
 if(res.status===401){sessionStorage.removeItem('md');token='';login(json.error);}
 if(!res.ok)throw Error(json.error||'Không thể hoàn tất.');
 return json;
}
async function refresh(force=false){
 if(!token) {login();return;}
 const stamp=++generation;
 try{
  const next=await api('state');
  if(stamp!==generation)return;
  const changed=!model||JSON.stringify({...model,now:0})!==JSON.stringify({...next,now:0});
  const dayChanged=model?.now.slice(0,10)!==next.now.slice(0,10);
  model=next; sessionStorage.setItem('md',token);
  $('#login').hidden=true;$('#layout').hidden=false;$('#notice').hidden=true;
  if(!model.admin && ['settings','lan'].includes(page)) page='home';
  if(force||changed||dayChanged) render(force);
 }catch(e){
  if(!token)return;
  const msg='Không kết nối được máy chủ. Kiểm tra MailDesk trên máy chạy Outlook.';
  if(!model)login(e.message||msg);else {$('#notice').hidden=false;$('#notice').textContent=e.message.startsWith('Đã dừng')?e.message:msg;}
 }
}
function nav(k){
 return `<button data-act="nav" data-id="${k}" class="nav ${page===k?'sel':''}">${icon(k)}${pages[k]}${k==='clock'&&jobs().some(active)?`<b>${jobs().filter(active).length}</b>`:''}</button>`;
}
function render(force){
 const {admin,settings:s,paused,outlook,user}=model;
 $('#side').innerHTML=`${brand}${admin?button('compose','Soạn thư','plus','compose'):''}
 <nav>${['home','clock','template','history'].map(nav).join('')}
 ${admin?`<small>QUẢN TRỊ</small>${nav('lan')}${nav('settings')}`:''}</nav>
 <div class="foot"><div class="connection"><i class="outlook">${icon('out',24)}</i><div><strong>Outlook Classic</strong><span><i class="dot ${outlook?'online':''}"></i>${outlook?'Đang mở':'Chưa mở'}</span></div></div>
 <div class="identity"><b class="avatar">${admin?'QT':esc(user.slice(0,2).toUpperCase())}</b><div><strong>${esc(user)}</strong><small>${admin?'Máy chủ':'Thành viên'}</small></div>${button('logout','Đăng xuất','logout','square')}</div></div>`;
 document.title=pages[page]+' · MailDesk';
 $('#top').innerHTML=`${button('menu','Menu','menu','square mobile')}<h1>${pages[page]}</h1><div class="spacer"></div>
 <span class="date">${icon('cal',17)}${pretty(model.now).split(' · ')[1]}</span>
 <span class="pill ${paused?'amber':test()?'violet':'mint'}">${icon(paused?'pause':test()?'shield':'send',15)}${paused?'Đã tạm dừng':test()?'Chạy thử':'Gửi thật'}</span>
 ${button('refresh','Làm mới','refresh','square')}`;
 if(!force&&['settings','lan'].includes(page))return;
 if(!force&&['clock','history'].includes(page)) {renderRows();return;}
 const html=({home,template:templates,clock:queue,history:queue,settings,lan})[page]();
 $('#view').innerHTML=html;
 if(['clock','history'].includes(page))renderRows();
}
function go(k){
 page=k; search=filter='';limit=20;
 document.body.classList.remove('open'); render(true);scrollTo(0,0);
}
function empty(label,sub,ic='inbox'){
 return `<div class="empty"><i>${icon(ic,28)}</i><strong>${label}</strong><p>${sub}</p></div>`;
}
function home(){
 const all=jobs(),pending=all.filter(active),today=all.filter(j=>j.finished?.startsWith(model.now.slice(0,10)));
 const {admin,paused,outlook}=model;
 const count=(rows,keys)=>rows.filter(j=>keys.includes(j.state)).length;
 const stats=[['clock','Đang chờ',pending.length,'blue','clock',''],['send','Đã chuyển hôm nay',count(today,['submitted']),'mint','history','submitted'],['shield','Chạy thử hôm nay',count(today,['simulated']),'violet','history','simulated'],['warn','Cần chú ý',count(all,['failed','uncertain']),'amber','history','attention']];
 const title=paused?'Hàng đợi đang tạm dừng':test()?'Thử gửi thư nội bộ':!outlook?'Hãy mở Outlook Classic':'Tự động gửi qua Outlook';
 const desc=paused?'Lịch và thư đang chờ vẫn được lưu trên máy chủ.':test()?'Kiểm tra nội dung và lịch gửi mà không gửi email thật.':!outlook?'Mở Outlook trên máy chủ để xử lý các thư đến hạn.':'Thư đến hạn sẽ được chuyển cho Outlook trên máy chủ.';
 const top=admin?(paused?button('pause','Tiếp tục xử lý','play','dark'):button('compose',test()?'Soạn thư thử':'Soạn thư mới','send','dark')):button('nav','Chọn mẫu thư','template','dark','template');
 return `<section class="hero"><div><h2>${title}</h2><p>${desc}</p><div class="actions">${top}${admin?button('nav',test()?'Cài đặt gửi thật':'Xem hàng đợi','right','bare reverse',test()?'settings':'clock'):''}</div></div><svg class="post" aria-hidden="true" viewBox="0 0 382 185"><use href="#post"/></svg></section>
 <div class="stats">${stats.map(([ic,name,n,color,section,how])=>`<button class="stat panel" data-act="stat" data-id="${section},${how}"><i class="tile ${color}">${icon(ic,22)}</i><span>${name}<b>${n}</b></span></button>`).join('')}</div>
 <div class="columns"><section class="panel recent"><div class="sectionHead"><h3>Thư gần đây</h3>${button('nav','Xem lịch sử','arrow','bare reverse','history')}</div>${all.length?rows(all.slice(0,5)):empty('Chưa có thư nào','Thư bạn tạo sẽ xuất hiện tại đây.')}</section>
 <section class="panel quick"><div class="sectionHead"><h3>Soạn nhanh</h3>${button('nav','Tất cả','right','bare reverse','template')}</div>
 ${quickLinks()}</section></div>`;
}
function quickLinks(){
 const items=model.templates.slice(0,3);
 if(model.admin)items.push(...starters.slice(0,3-items.length));
 return items.map(t=>`<button class="quickLink" data-act="${t.id?(model.admin?'use':'trigger'):'starter'}" data-id="${t.id||starters.indexOf(t)}"><i class="tile ${t.color||'blue'}">${icon(t.ic||'file')}</i><span>${esc(t.name)}</span>${icon('right',17)}</button>`).join('')||empty('Chưa có mẫu','Hãy liên hệ quản trị viên.','template');
}
function rows(list){
 return list.map(j=>`<button class="row" data-act="detail" data-id="${j.id}">
 <i class="rowicon">${icon(j.daily?'clock':'mail')}</i><span class="info"><strong>${esc(subject(j))}</strong><small>${esc(j.mail.to)}${j.filename?' · 📎':''} · ${esc(j.author)}</small></span>
 <span class="time">${pretty(j.finished||j.due)}${j.daily&&active(j)?'<small>Hằng ngày</small>':''}</span>
 <span class="pill ${states[j.state][1]}">${states[j.state][0]}</span></button>`).join('');
}
function queue(){
 const wait=page==='clock';
 const opts=Object.entries(states).filter(([k])=>active({state:k})===wait);
 return `<section class="panel"><div class="sectionHead wrap">
 <div class="search">${icon('search',17)}<input aria-label="Tìm thư" id="q" placeholder="Tiêu đề, người nhận, người tạo"></div>
 <select id="filter" aria-label="Lọc trạng thái"><option value="">Tất cả trạng thái</option>${!wait?'<option value="attention">Cần chú ý</option>':''}${opts.map(([k,v])=>`<option value="${k}" ${filter===k?'selected':''}>${v[0]}</option>`).join('')}</select>
 ${wait&&model.admin?button('pause',model.paused?'Tiếp tục':'Tạm dừng',model.paused?'play':'pause','light'):''}</div>
 <div id="rows"></div></section><p class="hint">${wait?'Lịch sử dụng giờ trên máy chủ. Thư quá hạn hơn 2 tiếng sẽ dừng để kiểm tra.':'Lưu 300 thư đã xử lý gần nhất. “Đã chuyển Outlook” chưa xác nhận thư đến hộp thư người nhận.'}</p>`;
}
function renderRows(){
 const wait=page==='clock';
 const list=jobs().filter(j=>active(j)===wait&&(!filter || j.state===filter || (filter==='attention' && ['failed','uncertain'].includes(j.state)))&&[j.mail.to,subject(j),j.author].join(' ').toLowerCase().includes(search));
 list.sort((a,b)=>(wait?a.due.localeCompare(b.due):b.finished.localeCompare(a.finished)));
 if($('#rows'))$('#rows').innerHTML=list.length?rows(list.slice(0,limit))+(list.length>limit?button('more','Xem thêm','','bare'):''):empty('Không có thư phù hợp',wait?'Các thư chờ gửi và lịch hằng ngày sẽ xuất hiện tại đây.':'Thử thay đổi bộ lọc hoặc tạo thư mới.');
}
function templates(){
 return `<div class="sectionHead plain"><p>${model.admin?'Lưu nội dung và người nhận để dùng lại hoặc chia sẻ qua LAN.':'Chọn một mẫu đã được duyệt để gửi.'}</p>${model.admin?button('newTemplate','Tạo mẫu','plus','primary'):''}</div>
 <div class="cards">${model.templates.map(t=>`<article class="panel template"><div class="actions"><i class="tile blue">${icon('file')}</i><b>${esc(t.name)}</b></div><p>${esc(t.mail.subject)}</p><small>${esc(t.mail.to)}</small>
 <div class="actions">${button(model.admin?'use':'trigger','Dùng mẫu','send','light',t.id)}${model.admin?button('edit','Sửa mẫu','edit','square',t.id)+button('delete','Xóa mẫu','trash','square danger',t.id):''}</div>
 ${model.admin&&t.published?`<small>Đã chia sẻ · Mã mẫu</small><code>${t.id}</code>`:''}</article>`).join('')}</div>
 ${model.admin?`<h3 class="subhead">Mẫu gợi ý</h3><div class="cards">${starters.map((t,i)=>`<article class="panel template"><div class="actions"><i class="tile ${t.color}">${icon(t.ic)}</i><b>${t.name}</b></div><p>${t.mail.subject}</p>${button('starter','Dùng mẫu','arrow','bare reverse',i)}</article>`).join('')}</div>`:(!model.templates.length?empty('Chưa có mẫu','Hãy liên hệ quản trị viên.'):'' )}`;
}
function settings(){
 const s=model.settings;
 return `<div class="options"><form class="panel form" id="settings"><h3>Tài khoản và quyền gửi</h3>
 <div class="checkSender">
 <label>Địa chỉ gửi trên Outlook Classic<input name="sender" type="email" value="${esc(s.sender)}" placeholder="ban@congty.vn" maxlength="254"></label>
 ${button('probe','Kiểm tra Outlook','shield','light')}
 <small id="probeResult" role="status" aria-live="polite">Chỉ kiểm tra tài khoản, không gửi email.</small></div>
 <label>Người nhận được phép<textarea name="allowed" rows="4" placeholder="Địa chỉ thứ nhất; địa chỉ thứ hai">${esc(s.allowed)}</textarea><small>Áp dụng cho cả To, Cc và Bcc khi gửi thật. Mỗi dòng một email hoặc cách nhau bằng dấu chấm phẩy.</small></label>
 <label class="switch"><input type="checkbox" name="live" ${!test()?'checked':''}><span>Gửi thật qua Outlook<small>Khi bật, ứng dụng tự gửi mà không mở cửa sổ soạn thư.</small></span></label>
 <label class="switch"><input type="checkbox" name="startup" ${s.startup?'checked':''}><span>Chạy khi đăng nhập Windows<small>MailDesk sẽ thu nhỏ vào khay hệ thống.</small></span></label>
 <div class="actions"><button class="primary">${icon('save',17)}Lưu cài đặt</button></div></form>
 <section class="panel help"><i class="tile mint">${icon('shield')}</i><h3>MailDesk 1.0.1</h3><ol><li>Mở Outlook Classic trên máy này.</li><li>Nhập địa chỉ gửi, chọn Kiểm tra Outlook và thêm chính bạn vào danh sách người nhận.</li><li>Bật gửi thật, lưu rồi gửi một thư cho mình để kiểm tra.</li></ol><p>Thư chạy thử không được gửi lại khi bật gửi thật. Hãy hoàn tất hoặc hủy lịch cũ trước khi đổi chế độ.</p><p>Ứng dụng sử dụng phiên Windows hiện tại và không lưu mật khẩu Outlook.</p></section></div>`;
}
function lan(){
 const s=model.settings;
 return `<div class="options"><div class="stack">
 <form class="panel form" id="lan"><h3>Chia sẻ qua HTTPS</h3>
 ${s.error?`<p class="danger">${esc(s.error)}</p>`:''}
 ${s.url?`<label>Địa chỉ trên máy nhân viên<code>${esc(s.url)}</code></label><label>Vân tay SHA-256 của chứng chỉ<code>${s.thumb}</code></label>
 <div class="actions"><a class="light" download="MailDesk.cer" href="data:application/pkix-cert;base64,${s.cert}">Tải chứng chỉ công khai</a>${button('offline','Tắt LAN','','light danger')}</div>`:
 `<label>Địa chỉ IP nội bộ<select name="ip" required><option value="">Chọn IP của máy chủ</option>${s.ips.map(ip=>`<option ${ip===s.ip?'selected':''}>${ip}</option>`).join('')}</select></label><div class="actions"><button class="primary">${icon('lan')}Bật LAN</button>${s.ip?button('offline','Tắt LAN','','light danger'):''}</div>`}</form>
 ${s.url?`<form class="panel form" id="grant"><h3>Quyền truy cập</h3><label>Tên người dùng hoặc ứng dụng<input required maxlength="40" name="name" placeholder="Ví dụ: Kho ca 1"></label>
 <div class="actions"><button class="light">${icon('plus')}Cấp mã cá nhân</button></div>
 ${s.users.map(u=>`<div class="actions"><strong>${esc(u.name)}</strong><span class="spacer"></span>${button('revoke','Thu hồi','trash','light danger',u.id)}</div>`).join('')}</form>`:''}</div>
 <section class="panel help"><i class="tile blue">${icon('lan')}</i><h3>Phạm vi truy cập</h3><p>Trang quản trị chỉ mở trên máy chủ. Nhân viên chỉ được kích hoạt mẫu bạn đã chia sẻ và xem thư của mình.</p><p>HTTPS dùng cổng 8744 và chứng chỉ riêng của máy chủ. Nhờ IT xác minh vân tay, thiết lập tin cậy và cho phép cổng trong mạng công ty nếu cần. Không bỏ qua cảnh báo trình duyệt.</p><p>Gửi mã riêng cho từng người qua kênh bảo mật. Thu hồi ngay khi không còn dùng.</p></section></div>`;
}
function modal(title,body,foot,wide=false){
 const d=$('#dialog'); d.className=wide?'wide':'';
 d.innerHTML=`<form id="editor"><div class="sectionHead"><h3>${esc(title)}</h3>${button('close','Đóng','x','square')}</div>
 <div class="inside">${body}</div><div class="bottom"><div id="error" role="alert" hidden></div><div class="actions">${foot}</div></div></form>`;
 if(!d.open)d.showModal();
}
function sendButton(label,ic='send'){
 return `<button type="submit" class="primary">${icon(ic,17)}${esc(label)}</button>`;
}
function compose(mail={},template=null){
 current={type:template?'template':'enqueue',id:template?.id,key:uid(),mode:model.mode};
 const m=mail, mode=template?'Lưu mẫu':test()?'Chạy thử':'Gửi qua Outlook';
 const date=new Date(model.now+'Z');date.setMinutes(date.getMinutes()+10);
 modal(template?(template.id?'Chỉnh sửa mẫu':'Tạo mẫu thư'):'Soạn thư',
 `<div id="fields" class="stack">
 ${template?`<label>Tên mẫu<input name="name" required value="${esc(template.name)}" maxlength="64"></label>`:''}
 <label>Người nhận<input required name="to" value="${esc(m.to)}" placeholder="Nhập email, ngăn cách bằng dấu chấm phẩy"></label>
 <div class="split"><label>Cc<input name="cc" value="${esc(m.cc)}" placeholder="Tùy chọn"></label><label>Bcc<input name="bcc" value="${esc(m.bcc)}" placeholder="Tùy chọn"></label></div>
 <label>Tiêu đề<input required name="subject" maxlength="180" placeholder="Nhập tiêu đề" value="${esc(m.subject)}"></label>
 <label>Nội dung<textarea required name="body" rows="6" maxlength="16000" placeholder="Nhập nội dung thư…">${esc(m.body)}</textarea>
 <small>${template?'{{ghichu}} cho phép nhân viên thêm ghi chú. ':''}Dùng {{ngay}} và {{gio}} để chèn ngày và giờ theo lịch.</small></label>
 <label class="switch"><input type="checkbox" name="styled" ${m.styled?'checked':''}>Dùng bố cục HTML có tiêu đề</label>
 ${template?`<label class="switch"><input type="checkbox" name="published" ${template.published?'checked':''}>Cho phép nhân viên và ứng dụng LAN kích hoạt mẫu</label>`:
 `<label>Đính kèm một tệp · tối đa 8 MB<input type="file" name="file" accept=".xlsx,.pdf,.docx,.jpg,.jpeg,.png,.csv,.txt"></label>
 <div class="split"><label>Thời điểm<select name="timing"><option value="now">Ngay khi xử lý</option><option value="once">Hẹn giờ một lần</option><option value="daily">Lặp hằng ngày</option></select></label>
 <label id="dateRow" hidden>Lần gửi đầu tiên<input type="datetime-local" name="when" value="${date.toISOString().slice(0,16)}"></label></div>
 <small>Giờ máy chủ ${pretty(model.now)}. Lịch hằng ngày chỉ áp dụng cho thư không kèm tệp.</small>`}
 </div><div id="preview" hidden></div>`,
 `${template?'':`<span class="pill ${test()?'violet':'mint'}">${test()?'Không gửi thật':'Gửi thật'}</span>`}
 <span class="spacer"></span>${button('preview','Xem trước','eye')}${sendButton(mode,template?'save':'send')}`,true);
}
function readMail(f){
 return {to:f.to.value,cc:f.cc.value,bcc:f.bcc.value,subject:f.subject.value,body:f.body.value,styled:f.styled.checked};
}
function letter(m,t,note=''){
 const substitute=v=>esc((v||'').replaceAll('{{ngay}}',pretty(t).slice(8)).replaceAll('{{gio}}',t.slice(11,16)).replaceAll('{{ghichu}}',()=>note));
 return `<div class="recips"><div><b>Đến</b> ${esc(m.to)}</div>${m.cc?`<div><b>Cc</b> ${esc(m.cc)}</div>`:''}${m.bcc?`<div><b>Bcc</b> ${esc(m.bcc)}</div>`:''}</div>
 <div class="letter ${m.styled?'styled':''}"><h3>${substitute(m.subject)}</h3><div>${substitute(m.body)}</div></div>`;
}
function preview(btn){
 const f=$('#editor').elements;
 const open=$('#preview').hidden;
 if(open){
  if(!$('#editor').reportValidity())return;
  const time=f.timing && f.timing.value!=='now'?f.when.value:model.now;
  $('#preview').innerHTML=letter(readMail(f),time)+ (f.file?.files[0]?`<p>${icon('clip',16)} ${esc(f.file.files[0].name)}</p>`:'');
 }
 $('#fields').hidden=open;$('#preview').hidden=!open;btn.innerHTML=open?'Chỉnh sửa':'Xem trước';$('.inside').scrollTop=0;
}
function detail(j){
 if(!j)return;
 current=null;
 let foot=button('close','Đóng');
 if(model.admin){
  if(active(j)&&j.state!=='sending')foot+=button('cancel',j.daily?'Hủy lịch':'Hủy thư','x','light danger',j.id);
  if(j.state==='failed')foot+=button('retry','Thử lại','refresh','light',j.id);
  foot+=button('duplicate','Soạn bản sao','copy','primary',j.id);
 }
 modal('Chi tiết thư',`<div class="actions"><span class="pill ${states[j.state][1]}">${states[j.state][0]}</span>${j.mode==='test'?'Chạy thử':'Gửi thật'} · ${esc(j.author)}</div>
 <p>${j.daily?'Hằng ngày từ':'Giờ gửi'} ${pretty(j.originalDue)}${j.state==='retry'?'<br>Thử lại '+pretty(j.due):''}</p>
 ${j.message?`<p class="helptext">${esc(j.message)}</p>`:''}
 ${model.admin&&j.sender?`<p><b>Gửi từ</b> ${esc(j.sender)}</p>`:''}
 ${letter(j.mail,j.originalDue)}
 ${j.filename?`<p>${icon('clip',16)} ${esc(j.filename)} · ${Math.ceil(j.bytes/1024)} KB</p>`:''}
 <small>Mã thư ${j.id} · Tạo lúc ${pretty(j.created)}</small>`,foot,true);
}
function trigger(t){
 current={type:'trigger',template:t.id,key:uid(),mode:model.mode};
 modal(t.name,letter(t.mail,model.now)+(t.mail.body.includes('{{ghichu}}')?'<label>Ghi chú được chèn vào thư<textarea name="note" maxlength="1000" rows="3"></textarea></label>':''),button('close','Hủy')+sendButton(test()?'Chạy thử':'Gửi qua Outlook'));
}
function closeModal(){ $('#dialog').close(); current=null; }
async function change(action,payload={},message='Đã lưu'){
 const result=await api(action,payload);closeModal();await refresh(true);toast(message);return result;
}
async function submit(form){
 const f=form.elements;
 if(form.id==='access'){token=f.token.value.trim();await refresh(true);return;}
 if(form.id==='settings'){
  if(f.live.checked&&test()&&!confirm('Bật gửi thật cho cả các mẫu đã chia sẻ? Mọi yêu cầu hợp lệ sẽ được gửi từ Outlook của bạn.'))return;
  await change('settings',{mode:f.live.checked?'live':'test',sender:f.sender.value,allowed:f.allowed.value,startup:f.startup.checked});return;
 }
 if(form.id==='lan'){await change('lan',{ip:f.ip.value,enabled:true},'Đã bật LAN');return;}
 if(form.id==='grant'){
  const result=await change('grant',{name:f.name.value},'Đã cấp mã');
  modal('Mã truy cập cá nhân',`<p>Chỉ hiển thị lần này. Gửi hai thông tin sau qua kênh riêng cho đúng người.</p><code>${esc(model.settings.url)}</code><code>${result.token}</code>`,button('close','Đã lưu mã'));return;
 }
 if(!current)return;
 const c=current;
 if(c.type==='template'){
  await change('template',{name:f.name.value,id:c.id,mail:readMail(f),enabled:f.published.checked},'Đã lưu mẫu thư');return;
 }
 const body={key:c.key,mode:c.mode};
 if(c.type==='trigger'){body.template=c.template;body.note=f.note?.value||'';}
 else{
  body.mail=readMail(f); body.daily=f.timing.value==='daily';
  if(f.timing.value!=='now')body.when=f.when.value;
  const file=f.file.files[0];
  if(file){
   if(file.size>8388608)throw Error('Chỉ nhận tệp tối đa 8 MB.');
   body.filename=file.name;
   body.data=await new Promise((resolve,reject)=>{
    const r=new FileReader();r.onload=()=>resolve(r.result.split(',')[1]);r.onerror=()=>reject(Error('Không đọc được tệp.'));r.readAsDataURL(file);
   });
  }
 }
 const result=await change(c.type,body,body.mode==='test'?'Đã xếp lịch chạy thử. Không gửi email thật.':'Đã thêm vào hàng đợi Outlook.');
 if(result.duplicate)toast('Yêu cầu này đã tồn tại. Không tạo thêm thư.');
 go('home');
}
async function action(btn){
 const a=btn.dataset.act,id=btn.dataset.id;
 const t=model.templates.find(t=>t.id===id);
 switch(a){
 case 'probe':{
  const field=$('#settings').elements.sender, status=$('#probeResult'), address=field.value.trim();
  if(!address){field.focus();status.className='danger';status.textContent='Nhập địa chỉ gửi cần kiểm tra.';break;}
  if(!field.reportValidity())break;
  status.className='';status.textContent='Đang kiểm tra tài khoản…';btn.disabled=true;field.readOnly=true;
  try{
   const res=await api('probe',{sender:address});
   status.className='success';status.textContent=res.message+' Chưa gửi email.';
  }catch(e){
   status.className='danger';status.textContent=e.name==='TimeoutError'||e.name==='TypeError'?'Không thể kết nối. Hãy kiểm tra Outlook và thử lại.':e.message;
  }finally{btn.disabled=false;field.readOnly=false;}
  break;
 }
 case 'menu':document.body.classList.toggle('open');break;
 case 'nav':go(id);break;
 case 'refresh':await refresh(true);break;
 case 'logout':sessionStorage.removeItem('md');location.replace('/');break;
 case 'stat':{const [k,v]=id.split(',');go(k);filter=v;if($('#filter')){$('#filter').value=v;renderRows();}break;}
 case 'compose':document.body.classList.remove('open');compose();break;
 case 'starter':compose(starters[Number(id)].mail);break;
 case 'newTemplate':compose({},{});break;
 case 'use':compose(t.mail);break;
 case 'edit':compose(t.mail,t);break;
 case 'trigger':trigger(t);break;
 case 'close':closeModal();break;
 case 'preview':preview(btn);break;
 case 'more':limit+=20;renderRows();break;
 case 'detail':detail(jobs().find(j=>j.id===id));break;
 case 'duplicate':compose(jobs().find(j=>j.id===id).mail);$('#fields').insertAdjacentHTML('afterbegin','<p class="helptext">Đã sao chép nội dung. Hãy chọn lại tệp và thời gian.</p>');break;
 case 'pause':await change('pause',{enabled:!model.paused},model.paused?'Đã tiếp tục':'Đã tạm dừng hàng đợi');break;
 case 'offline':if(confirm('Tắt chia sẻ, thu hồi tất cả mã LAN và xóa chứng chỉ? Lần bật tiếp theo sẽ có chứng chỉ mới. Các thư đã xếp hàng vẫn được giữ.'))await change('lan',{enabled:false},'Đã tắt LAN');break;
 case 'cancel':case 'delete':case 'revoke':case 'retry':
  if(confirm({cancel:'Hủy thư này và các lần lặp tiếp theo?',delete:'Xóa mẫu này? Thư đã xếp lịch vẫn được giữ.',revoke:'Thu hồi quyền truy cập? Thư đã xếp hàng vẫn được giữ.',retry:'Tạo một lần gửi lại ngay bây giờ?'}[a]))await change(a,{id},'Đã cập nhật');
 }
}
async function run(fn){
 if(busy)return;
 busy=true; const submit=$('#editor button[type=submit]');
 if(submit)submit.disabled=true;
 if($('#error'))$('#error').hidden=true;
 try{await fn();}
 catch(e){
  const msg=e.name==='TimeoutError'||e.name==='TypeError'?'Mất kết nối. Kiểm tra hàng đợi trước khi thử lại.':e.message;
  if($('#dialog').open){$('#error').hidden=false;$('#error').textContent=msg;}else toast(msg,true);
 }finally{busy=false;if(submit)submit.disabled=false;}
}
document.addEventListener('click',ev=>{const el=ev.target.closest('[data-act]');if(el)run(()=>action(el));});
document.addEventListener('submit',ev=>{ev.preventDefault();run(()=>submit(ev.target));});
document.addEventListener('input',ev=>{
 if(ev.target.name==='sender' && $('#probeResult')){
  $('#probeResult').className='';$('#probeResult').textContent='Chỉ kiểm tra tài khoản, không gửi email.';
 }
 if(ev.target.id==='q'){search=ev.target.value.toLowerCase().trim();limit=20;renderRows();}});
document.addEventListener('change',ev=>{
 if(ev.target.id==='filter'){filter=ev.target.value;limit=20;renderRows();}
 if(ev.target.name==='timing'){
  const now=ev.target.value==='now';
  $('#dateRow').hidden=now;$('#editor').elements.when.required=!now;
  const file=$('#editor').elements.file;file.disabled=ev.target.value==='daily';if(file.disabled)file.value='';
 }
});
$('#dialog').addEventListener('cancel',e=>{if(busy)e.preventDefault();});
refresh(true);
setInterval(()=>{if(token&&!busy&&!document.hidden)refresh();},5000);
