const deskInfo=[
 ['卷积与张量','PyTorch','本地运行，无需登录','运行示例','选择示例|建议从 nn_conv.py 开始。它使用内置张量，在 CPU 上即可运行，无需账号或数据集。','设置参数|随机种子影响使用 PyTorch 随机数的示例。线程控制 CPU 并行度，重复次数表示在同一进程中执行脚本的次数。','查看输出|点击运行。展开下方输出可查看张量尺寸、卷积结果或错误。已执行次数以脚本返回为准。','遇到报错|部分示例需要数据集、模型文件或 GPU，也可能下载大文件或弹出绘图窗口。缺少资源时先停止，再换回卷积示例。'],
 ['课程学习','SuperStar','学习通账号登录 · 跳过作业','登录并获取课程','登录|填入学习通绑定的手机号和密码。工作台将调用此项目登录，第三方项目可能在本机保存登录状态。','设置播放|首次使用建议单线程、正常速度。并发数表示同时处理的章节数。未开放章节跳过，作业不提交。','选择课程|登录后在运行区选择一门课，点开始并确认。开始前不会运行章节。','核对进度|已检查数包含跳过、失败和已完成的章节。结束后到学习通核对实际记录，登录验证失败时先在官网处理。'],
 ['扫码学习','TechXueXi','学习强国 App 扫码','启动扫码','准备浏览器|需要本机 Chrome。未安装时点击下方安装按钮，安装结束后再启动。驱动由项目环境提供。','扫码登录|选择模块和等待时间。用学习强国 App 扫描工作台显示的登录页，并在手机确认。过期时停止再启动。','选择操作|先核对登录后读取的积分。仅查积分可刷新一次，文章和视频模式在确认后调用对应模块。','查看反馈|显示登录、模块和积分查询状态。页面改版或网络问题可能造成读取失败。停止会关闭这次启动的浏览器进程。'],
 ['课程活动','签到助手','在内置官网窗口登录','打开活动窗口','进入官网|优先选择课程目录。若要求认证，使用官网提供的扫码或账号登录。窗口由 Studio 管理。','查找活动|返回工作台，页面识别到课程后选择课程，点击查看活动。目录为空时可在官网直接进入对应课程。','本人确认|打开教师发布的活动，按页面要求本人完成验证和签到。需要手机、定位或现场二维码的活动请按学校要求操作。','核实结果|活动数仅统计页面识别到的条目，签到结果以官网为准。停止会关闭窗口，不会退出网站账号。'],
 ['座位预约','图书馆','学习通账号登录 · 单次预约','登录并核对预约','查找位置|在学校座位系统确认开放区域。房间编号一般对应座位链接的 roomId 或 id，座位号对应 seatNum，保留前导零。','选择时段|按本机日期选择今天或明天。开始时间必须早于结束时间，注意学校开放时间和预约时长限制。','核对并提交|输入账号后点登录。再次核对房间、座位和时段，点击提交并确认只发送一次预约。','确认凭证|结果不明时先查学校预约记录。需要滑块或验证码时在官网完成。停止不会撤销已经提交的预约。'],
 ['课程服务','SuperAutoStudy','本机服务启动后登录','启动本机服务','启动服务|保留默认端口，点击启动。首次需要下载 Java 和构建依赖。若端口占用，请改成其他 1024 至 65535 的端口。','获取课程|看到服务就绪后，在下方填写学习通账号与密码。请求由本机 Java 服务处理，项目会访问学习通。','选择任务|从返回列表选择课程，确认后交给服务执行。服务已接受仅代表请求成功，课程结果请在官网核对。','停止服务|本机数据库只在服务运行时存在。停止会结束服务并清空临时任务，平台已收到的记录不会撤销。'],
 ['网页增强','内容扩展','官网登录 · 仅内容脚本','启动扩展窗口','设置首页|选择学习通个人中心或课程目录，按屏幕大小设置页面缩放。扩展只在本次内置窗口中加载。','登录|在内置官网完成登录，按提示处理验证码。第三方扩展可以读取匹配的网页内容，请确认信任作者。','检查效果|进入课程页，在工作台查看域名和加载状态。扩展加载不代表当前网址匹配，效果取决于页面结构。','关闭|停止会关闭本次窗口。旧版扩展的后台和标签页功能未迁移，如需退出账号请先在官网退出。']
];
let deskPick=0;
const deskState=deskInfo.map(()=>({fields:{},lines:[]}));
const deskItem=i=>kit.items.find(x=>x.source.toLowerCase()===kit.examples[i][0].toLowerCase());
function deskPage(){return '<section id="desk"><header><div><small>STUDIO　/　01 — 07</small><h1>项目工作台</h1></div><div class="row"><button class="primary" onclick="activateAdapter(\'auto\')">Auto_WeLearn　↗</button><button onclick="go(\'add\')">项目库与环境　↗</button></div></header><div class="dg"><div id="dnav"></div><section id="dcenter"></section><aside id="dhelp"></aside></div></section>'}
function deskNav(){
 $('#dnav').innerHTML=deskInfo.map(([title,name],i)=>{
  const p=deskItem(i),s=deskState[i];
  return '<button class="'+(i===deskPick?'picked':'')+'" onclick="deskPick='+i+';drawDesk()"><i>0'+(i+1)+'</i><span>'+title+'<small>'+name+'</small></span><b title="'+(s.running?'运行中':p?'已安装':'待下载')+'" class="'+(s.running?'lit':p?'installed':'')+'"></b></button>'
 }).join('')
}
function dField(k,label,opts,value='',wide=false){
 const old=deskState[deskPick].fields[k]??value;
 const content=Array.isArray(opts)?'<select name="'+k+'" required>'+opts.map(([id,t])=>'<option value="'+esc(String(id))+'" '+(String(id)===String(old)?'selected':'')+'>'+esc(String(t))+'</option>').join('')+'</select>':'<input required autocomplete="off" name="'+k+'" '+opts+' value="'+esc(String(old))+'">';
 return '<label class="'+(wide?'span':'')+'">'+label+content+'</label>'
}
function dAuth(){return dField('user','学习通账号','maxlength="80" placeholder="手机号或账号"')+dField('password','密码','type="password" maxlength="160" placeholder="输入本次密码"')}
function deskFields(i,p){
 const f=dField;
 switch(i){
 case 0:return f('example','示例脚本',p.entries.map((t,j)=>[j,t]).filter(([,t])=>/\.py$/i.test(t)),p.entries.findIndex(t=>t.endsWith('nn_conv.py')),true)+f('threads','CPU 线程','type="number" min="1" max="16"',1)+f('repeat','执行次数','type="number" min="1" max="10"',1)+f('seed','随机种子','type="number" min="0" max="2147483647"',42);
 case 1:return dAuth()+f('speed','播放速度',[[1,'1.0 ×'],[1.25,'1.25 ×'],[1.5,'1.5 ×']])+f('jobs','并行章节',[[1,'1 章'],[2,'2 章']]);
 case 2:return f('task','模块',[['score','查询积分'],['article','文章学习'],['video','视频学习']])+f('timeout','扫码时限',[[120,'2 分钟'],[240,'4 分钟']]);
 case 3:case 6:return f('page','启动页面',[['courses','课程目录'],['home','个人中心']],i===3?'courses':'home')+f('zoom','页面缩放',[75,90,100,110,125,150].map(z=>[z,z+'%']),100);
 case 4:return dAuth()+f('room','房间编号','pattern="[0-9]{1,16}" placeholder="roomId"')+f('seat','座位号','pattern="[a-zA-Z0-9]{1,16}" placeholder="seatNum"')+f('start','开始时间','type="time"','09:00')+f('end','结束时间','type="time"','11:00')+f('day','预约日期',[[0,'今天'],[1,'明天']]);
 case 5:return f('port','本机端口','type="number" min="1024" max="65535"',18367)
 }
}
function drawDesk(){
 deskNav();
 const i=deskPick,p=deskItem(i),s=deskState[i],[title,name,info,action,...steps]=deskInfo[i];
 $('#dhelp').innerHTML='<h2>使用教程</h2>'+steps.map((t,j)=>{let [a,b]=t.split('|');return '<article><strong><i>0'+(j+1)+'</i>'+a+'</strong><p>'+b+'</p></article>'}).join('');
 $('#dcenter').innerHTML='<div class="dp"><small>'+kit.examples[i][0]+'</small><h2>'+title+'</h2><p>'+info+'</p><form id="df" autocomplete="off"><fieldset>'+(p?deskFields(i,p):'<p class="span">首次使用需下载第三方项目。启动时自动准备所需依赖，请确认信任来源。</p>')+'</fieldset><div class="da"><button class="primary" id="dstart">'+(p?action:'下载项目')+'</button><button type="button" id="dstop" onclick="deskStop()">停止</button>'+(i===2?'<button type="button" onclick="pm(\'runtime\',\'chrome\')">安装 Chrome</button>':'')+'</div></form></div><div class="dp"><header><h2>运行进度</h2><time id="dtime"></time></header><div id="dstatus" aria-live="polite"></div><progress id="dbar" value="0" max="1"></progress><div id="dnext"></div><div id="dlines"></div><details id="ddetail" '+(!i?'open':'')+'><summary>本次输出</summary><pre id="dout"></pre></details></div>';
 $('#df').dataset.pid=p?.id||'';
 $('#df').oninput=e=>{if(!['password','user'].includes(e.target.name))s.fields[e.target.name]=e.target.value};
 $('#df').onsubmit=e=>{
  e.preventDefault();
  if(!p)return ask('下载 '+name+'？','将从 GitHub 下载 '+kit.examples[i][0]+'。请确认信任此项目。',()=>pm('fetch',kit.examples[i][0]));
  const data=Object.fromEntries(new FormData(e.target));
  if(i===4&&data.start>=data.end)return toast('结束时间必须晚于开始时间');
  function launch(){
   if(deskPick!==i||s.running)return;
   for(const [k,val] of Object.entries(data))if(!['user','password'].includes(k))s.fields[k]=val;
   if($('#df').elements.password)$('#df').elements.password.value='';
   Object.assign(s,{lines:[],text:'正在启动',error:false,done:0,total:0,started:Date.now(),ended:0,next:{},pending:true});
   if([3,6].includes(i))pm('page',p.id,data.page,data.zoom);
   else pm('run',p.id,data.example||0,'',JSON.stringify(data));
   deskRefresh(true)
  }
  ask('启动 '+name+'？',i===0?'执行 '+p.entries[data.example]+'。部分示例会下载数据或写入示例文件。':i===6?'此扩展能读取匹配的网页内容，请仅加载信任的项目。':i===3?'将在应用内打开学习通官网，签到请本人确认。':'将按需安装依赖并启动第三方项目。登录信息将交给项目处理，请仅运行信任的代码。',launch)
 };
 deskRefresh(true)
}
function deskStop(){
 const p=deskItem(deskPick),s=deskState[deskPick];
 if(s.running){s.stopping=true;pm('stop',p.id)}else pm('cancel',p?.id||kit.examples[deskPick][0])
}
function deskTick(){
 const s=deskState[deskPick],el=$('#dtime');
 if(el)el.textContent=s.started?mm(Math.floor(((s.ended||Date.now())-s.started)/1000)):'00:00'
}
function deskRefresh(next=false){
 const i=deskPick,s=deskState[i],p=deskItem(i),job=kit.jobs.get(p?.id)||kit.jobs.get(kit.examples[i][0]);
 const busy=!!(job||s.running||s.pending);
 $('#df fieldset').disabled=busy;
 $('#dstart').disabled=busy;$('#dstop').disabled=!busy;
 $('#dstatus').textContent=(job||s.text||(p?'等待启动':'尚未安装'))+(s.total?'　'+s.done+' / '+s.total:'');
 $('#dstatus').className=s.error?'problem':'';
 const bar=$('#dbar');bar.max=s.total||1;
 if(busy&&!s.total)bar.removeAttribute('value');else bar.value=s.done||0;
 $('#dlines').innerHTML=s.lines.slice(-4).map(t=>'<div>'+esc(t)+'</div>').join('');
 const out=$('#dout');out.textContent=(sessions.get(p?.id)?.out||'')+s.lines.join('\n');out.scrollTop=out.scrollHeight;
 if(next)deskNext(i,s,p);
 deskTick();deskNav()
}
function deskNext(i,s,p){
 const box=$('#dnext'),n=s.next||{};
 box.innerHTML='';
 if(!s.running)return;
 function button(label,fn){
  let b=document.createElement('button');b.type='button';b.className='primary';b.textContent=label;b.onclick=fn;box.append(b)
 }
 function sendTask(label,body,fn){
  ask(label,body,()=>{if(!s.running||s.next!==n)return;s.next={};box.innerHTML='';fn()})
 }
 if(n.qr){
  const img=new Image();img.alt='学习强国登录页';img.title='点击放大';img.onclick=()=>document.fullscreenElement?document.exitFullscreen():img.requestFullscreen();img.src='data:image/png;base64,'+n.qr;box.append(img)
 }else if(n.courses?.length){
  box.innerHTML=dField('course','选择课程',n.courses.map((t,k)=>[k,t]),0,true);
  button('开始课程',()=>{
   const index=box.querySelector('select').value;
   sendTask('开始课程任务？',n.courses[index]+' · 该任务会访问真实课程并可能更新学习记录。',()=>i===5?pm('javaStart',p.id,index):pm('input',p.id,JSON.stringify({index})))
  })
 }else if(n.confirm){

  const v=s.fields;
  const desc=i===4?((v.day==='1'?'明天':'今天')+'　'+(v.start||'09:00')+' – '+(v.end||'11:00')+'　房间 '+v.room+'　座位 '+v.seat):({article:'文章学习',video:'视频学习',score:'刷新积分'}[v.task||'score']);
  box.textContent=desc+'　';
  button(i===4?'提交预约':'开始',()=>sendTask('确认操作？',desc,()=>pm('input',p.id,'{"confirm":true}')))
 }else if(n.ready){
  box.innerHTML='<form autocomplete="off"><fieldset>'+dAuth()+'</fieldset><button class="primary">登录并获取课程</button></form>';
  box.firstChild.onsubmit=e=>{e.preventDefault();pm('javaCourse',p.id,JSON.stringify(Object.fromEntries(new FormData(e.target))));box.innerHTML='';s.next={}}
 }else if([3,6].includes(i)){
  if(n.links?.length){
   box.innerHTML=dField('course','识别到的课程',n.links.map(([title,pair])=>[pair,title]),'');
   button('查看活动',()=>pm('course',p.id,box.querySelector('select').value))
  }
  button('返回官网窗口',()=>pm('focus',p.id))
 }
}
function deskEvent(type,v){
 const i=kit.examples.findIndex(([r],j)=>v.id===r||deskItem(j)?.id===v.id);
 if(type==='list'){
  if(view==='desk'){
   if($('#df')?.dataset.pid!==(deskItem(deskPick)?.id||''))drawDesk();else deskRefresh()
  }
  return
 }
 if(v.id==='chrome'&&view==='desk'&&deskPick===2){
  if(type==='progress'||type==='message')$('#dstatus').textContent=v.text;
  return
 }
 if(i<0)return;
 const s=deskState[i];let next=false;
 if(type==='live'){
  s.running=!!v.pid;s.pending=false;s.next={};next=true;
  if(s.running){s.started=Date.now();s.ended=0;s.stopping=false;s.text=v.text}
  else {s.ended=Date.now();if(s.stopping)s.text='已停止';else if(!s.error||v.text.includes('失败'))s.text=v.text.includes('退出码 0')?s.text+' · 已结束':v.text;s.stopping=false}
 }else if(type==='desk'){
  if(!s.running)return;
  const d=v.data;s.error=!!d.error;
  if(d.qr&&s.next?.qr&&view==='desk'&&deskPick===i&&$('#dnext img')){
   s.next=d;$('#dnext img').src='data:image/png;base64,'+d.qr;return
  }
  if('total' in d){s.done=d.done;s.total=d.total}
  if(d.courses||d.confirm||d.ready||'links' in d||'qr' in d||d.accepted||d.error){
   s.next=d.error?(i===5?{ready:true}:{}):d;next=true
  }
  if(s.text!==d.text){s.text=d.text;s.lines.push(new Date().toLocaleTimeString()+'  '+d.text);s.lines=s.lines.slice(-150)}
 }else if(type==='message'){
  s.text=v.text;s.error=/未完成|失败/.test(v.text)
 }else if(type==='end'){
  s.pending=false;if(!s.running)s.ended=Date.now()
 }
 if(view!=='desk')return;
 if(deskPick===i){
  deskRefresh(next);
  if(next&&s.running&&$('#dnext').childElementCount&&$('#dnext').getBoundingClientRect().bottom>innerHeight)$('#dnext').scrollIntoView({block:'center',behavior:'smooth'})
 }else deskNav()
}
function verifyDesk(){
 go('desk');
 for(let i=0;i<7;i++){
  deskPick=i;drawDesk();
  if(!$('#dstart')||!$('#dstop')||document.querySelectorAll('#dhelp article').length!==4||document.querySelectorAll('#dnav button').length!==7)throw Error('desk '+i);
  const fields=deskFields(i,{entries:['nn_conv.py']});
  if(!fields.includes('name='))throw Error('fields '+i)
 }
 deskPick=0
}

