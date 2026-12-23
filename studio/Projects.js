const kit={items:[],tools:[],jobs:new Map(),messages:new Map(),choices:new Map(),open:new Set(),urls:[],examples:[
 ['xiaotudui/pytorch-tutorial','PyTorch 教程 · 收录说明与 Python 示例','收录教程'],
 ['lispringing/SuperStar','学习通 · 工作台按需部署','部署源码'],
 ['TechXueXi/TechXueXi','Python / Docker · 需浏览器驱动及配置','部署项目'],
 ['LnYo-Cly/ChaoXingAutoSign','官网活动查看 · 本人确认签到','部署项目'],
 ['bear-zd/ChaoXingReserveSeat','可视化座位预约 · 提交前确认','部署项目'],
 ['Dainoar/SuperAutoStudy','Spring Boot · JDK、Maven 和数据库','部署源码'],
 ['lifegpc/fuckchaoxing','旧版 CRX · 仅迁移网页内容脚本','下载并迁移']
]};
const pm=(...a)=>send('projects',...a.map(String));
const sessions=new Map();
function openProjects(){
 enterStudio('desk')
}
function prepareAll(){
 const picks=kit.items.flatMap(p=>{
  if(!kit.examples.some(([r])=>r.toLowerCase()===p.source.toLowerCase()))return [];
  const i=p.entries.findIndex(x=>/\.py$|pom\.xml$/i.test(x));
  return i<0||p.ready?.includes(p.entries[i])||sessions.get(p.id)?.pid||kit.jobs.has(p.id)?[]:[[p,i]]
 });
 if(!picks.length)return toast('已收录的适配项目无需补装。可逐个点击「检查环境」。');
 ask('准备 '+picks.length+' 个项目的运行环境？',picks.map(x=>x[0].name).join('、')+'。将下载运行时和依赖，可能执行第三方构建代码，占用数 GB。只在信任来源时继续，不会自动启动业务任务。',()=>{for(const [p,i] of picks)pm('prepare',p.id,i)})
}
function getRuntime(k){
 const desc={java:'JDK 17 和 Maven',python:'uv 和 Python 3.12',node:'Node.js 与 npm',chrome:'Google Chrome（系统安装）',docker:'Docker Desktop（需系统权限及虚拟化支持，可能需要重启）'};
 ask('安装 '+desc[k]+'？','运行环境会从网络获取。Chrome 和 Docker 使用 Windows 软件包管理器，可能需要你在系统窗口确认。',()=>pm('runtime',k))
}
function runtimeMenu(){
 return '<details><summary>运行环境 · 一键安装</summary><div class="projbuttons">'+Object.entries({python:'Python',java:'JDK + Maven',node:'Node.js',chrome:'Chrome',docker:'Docker Desktop'}).map(([k,t])=>'<button class="tiny" onclick="getRuntime(\''+k+'\')">'+t+'</button>').join('')+'</div><small>启动项目也会按需准备 Python、Java 或 Node.js 环境。依赖从官方源或阿里云镜像下载。</small></details>'
}
function studioSession(id){
 const idx=kit.examples.findIndex(([r])=>kit.items.some(p=>p.id===id&&p.source===r));
 if(idx>=0)return '<button class="tiny" onclick="deskPick='+idx+';openProjects()">操作与教程 →</button>';
 const s=sessions.get(id);if(!s)return '';
 return '<div class="session"><div class="between"><b>'+esc(s.status)+'</b>'+(s.pid?'<button class="tiny warn" onclick="pm(\'stop\',\''+id+'\')">停止</button>':'')+'</div><pre id="out'+id+'">'+esc(s.out)+'</pre>'+(s.pid?'<form class="pair" onsubmit="event.preventDefault();pm(\'input\',\''+id+'\',this.elements.line.value);this.reset()"><input name="line" type="password" autocomplete="off" maxlength="1000" placeholder="输入内容后回车，不回显"><button class="tiny">发送</button></form>':'')+'</div>'
}
function projectPanel(){

 return '<section id="projectPanel"><div class="between"><h2>本地项目库</h2><button class="primary tiny" onclick="openProjects()">七项工作台 →</button><button class="tiny" onclick="pm(\'local\')">导入本地文件</button></div><p class="hint" id="runtimes">检查本机环境…</p>'+runtimeMenu()+'<div id="jobs"></div><div id="projectlist"></div><details><summary>常用仓库 · 7 个适配入口</summary><div id="presets"></div></details></section>'
}
function projectRow(repo,language){
 const ex=kit.examples.find(x=>x[0].toLowerCase()===repo.toLowerCase());
 const r=ex?ex[0]:repo;
 const p=kit.items.find(x=>x.source.toLowerCase()===r.toLowerCase());
 const label=ex?ex[1]:({Python:'Python 项目 · 检测入口与依赖',Java:'Java 项目 · 检测 JAR 与 Maven',JavaScript:'网页扩展 / Node.js · 检测运行方式',HTML:'网页项目 · 检测首页与脚本'}[language]||'可下载源码并检测入口');
 const n=encodeURIComponent(r).replaceAll("'","%27");
 const b=(cmd,t,cl='tiny')=>'<button class="'+cl+'" data-ref="'+n+'" onclick="projectAction(this,\''+cmd+'\')">'+esc(t)+'</button>';
 return '<div class="projrow"><b>'+esc(label)+'</b><div class="projbuttons">'+(kit.jobs.has(r)?'<small>'+esc(kit.jobs.get(r))+'</small>'+b('cancel','取消'):p?b('show','查看本地项目','primary tiny'):b('fetch',ex?ex[2]:'下载并部署','primary tiny'))+b('release','选发布包')+(r.toLowerCase()==='lispringing/superstar'?'<button class="tiny" onclick="activateStar()">工作台</button>':'')+'</div></div>'
}
function activateStar(){deskPick=1;openProjects()}
function projectAction(btn,cmd){
 const r=decodeURIComponent(btn.dataset.ref);
 if(cmd==='show'){
  const p=kit.items.find(x=>x.source.toLowerCase()===r.toLowerCase());if(!p)return;
  kit.open.add(p.id);drawProjects();$('#proj'+p.id)?.scrollIntoView({behavior:'smooth',block:'center'});return
 }
 pm(cmd,r)
}
function projectInput(){
 const val=$('#phrase').value.trim().replace(/^https:\/\/github\.com\//i,'').replace(/\/$/,'').replace(/\.git$/,'');
 if(/^[\w.-]+\/[\w.-]+$/.test(val)){pm('fetch',val);return}
 const s=$('#phrase').value.trim();
 if(/^https:\/\/(github\.com\/[^/]+\/[^/]+\/releases\/download\/|raw\.githubusercontent\.com\/)/i.test(s))return pm('fetch',s);
 toast('请粘贴 GitHub 仓库地址、发布文件地址或 Raw 链接')
}
function projectCommand(id,cmd){
 const p=kit.items.find(x=>x.id===id),i=kit.choices.get(id)||0;
 const index=kit.examples.findIndex(([r])=>r.toLowerCase()===p.source.toLowerCase());
 if(index>=0&&(cmd==='run'||cmd==='config')){
  if(index===0&&/\.py$/i.test(p.entries[i]))deskState[0].fields.example=String(i);
  deskPick=index;go('desk');return
 }
 if(cmd==='hide')return ask('从项目库移除？','保留项目文件、运行环境及配置。',()=>pm(cmd,id));
 if(cmd==='run'||cmd==='prepare'){
  const entry=p.entries[i],home=$('#site'+id)?.value.trim()||'';
  if(cmd==='run'&&/\.(md|txt|rst)$/i.test(entry))return pm(cmd,id,i,home);
  const details=cmd==='prepare'?'将创建环境或安装依赖。安装过程可能执行第三方构建代码。':'将自动准备所需依赖并启动 '+entry+'。第三方构建和程序可读取本机文件和环境变量，可能与外部服务通信。';
  return ask(cmd==='prepare'?'准备项目环境？':'信任并启动此项目？',p.source+'　'+details+(cmd==='prepare'&&p.kind==='PyTorch 教程'?' 将安装 torch、torchvision、tensorboard 和 pillow，可能需要数 GB 空间。':'')+(p.access?' 网页访问范围 '+p.access:'')+' 仅在你信任来源且已核对配置时确认。',()=>pm(cmd,id,i,home))
 }
 pm(cmd,id)
}
function drawProjects(){
 if(!$('#projectlist'))return;
 $('#runtimes').textContent='已检测到 '+(kit.tools.join(' · ')||'无外部运行环境')+'。下载后不会自动运行第三方代码。';
 if(!$('#allEnvs'))$('#runtimes').insertAdjacentHTML('afterend','<button class="tiny" id="allEnvs" onclick="prepareAll()">一键补齐已收录项目的环境</button>');
 $('#presets').innerHTML=kit.examples.map(([r])=>'<div class="projcard"><strong>'+esc(r)+'</strong>'+projectRow(r)+'</div>').join('');
 $('#projectlist').innerHTML=kit.items.map(p=>{
  const i=kit.choices.get(p.id)||0,e=p.entries[i]||'',btn=(action,name,cl='tiny')=>'<button class="'+cl+'" onclick="projectCommand(\''+p.id+'\',\''+action+'\')">'+name+'</button>';
  const tools=/\.py$/i.test(e)?p.env?[]:['python']:/pom\.xml$/i.test(e)?['java','mvn']:/\.jar$/i.test(e)?['java']:/\.ipynb$/i.test(e)?['jupyter']:/\.ya?ml$/i.test(e)?['docker']:/package\.json$|\.[cm]?js$/i.test(e)?['node']:[];
  const missing=tools.filter(x=>!kit.tools.includes(x));
  const canPrep=/\.(py|ipynb|jar)$|package\.json$|pom\.xml$/i.test(e);
  const ready=p.ready?.includes(e);
  return '<details class="projcard" id="proj'+p.id+'" '+(kit.open.has(p.id)?'open':'')+' ontoggle="rememberProject(this)"><summary>'+esc(p.name)+'<small>　'+esc(p.kind)+'</small></summary><p class="hint">'+esc(p.hint)+'</p>'+
   (p.entries.length?'<select aria-label="运行入口" onchange="kit.choices.set(\''+p.id+'\',this.selectedIndex);drawProjects()">'+p.entries.map((x,k)=>'<option '+(i===k?'selected':'')+'>'+esc(x)+'</option>').join('')+'</select>':'')+
   (ready?'<small>● 环境已准备</small>':missing.length?'<p class="missing">缺少 '+esc(missing.join('、'))+(missing.includes('docker')?'，请从运行环境安装。':'，启动时自动准备。')+'</p>':'')+
   (p.access?'<input id="site'+p.id+'" placeholder="https:// 平台首页" value="'+esc(p.home)+'"><p class="hint">网页权限　'+esc(p.access)+'</p>':'')+
   (p.env?'<small>独立 Python 环境已创建</small>':'')+
   '<div class="projbuttons">'+(e?btn('run',/\.(md|rst|txt)$/i.test(e)?'阅读':canPrep&&!ready?'安装并启动':'启动','primary tiny'):'')+(canPrep?btn('prepare',ready?'检查环境':'准备环境'):'')+(p.config?btn('config','配置'):'')+(p.readme?btn('read','说明'):'')+btn('folder','目录')+btn('hide','移除','tiny warn')+'</div><div id="session'+p.id+'">'+studioSession(p.id)+'</div><small id="msg'+p.id+'">'+esc(kit.messages.get(p.id)||'')+'</small><div class="hint">'+esc(p.source)+(p.hash?'<br>SHA-256 · '+esc(p.hash):'')+'</div></details>'
 }).join('')||'<small>项目下载后会出现在这里。可随时切换启动入口。</small>';
 drawJobs()
}
function rememberProject(el){if(el.isConnected){const id=el.id.slice(4);if(el.open)kit.open.add(id);else kit.open.delete(id)}}
function drawJobs(){
 if(!$('#jobs'))return;
 $('#jobs').innerHTML=[...kit.jobs].map(([k,t])=>'<div class="projrow"><small>'+esc(kit.items.find(p=>p.id===k)?.name||k)+'</small><div class="between"><span class="checking">'+esc(t)+'</span><button class="tiny" data-ref="'+encodeURIComponent(k)+'" onclick="projectAction(this,\'cancel\')">取消</button></div></div>').join('');
 redrawChecks()
}
function projectEvent(type,v){
 if(type==='live'){
  const s={pid:v.pid,status:v.text,out:v.pid?'':sessions.get(v.id)?.out||''};sessions.set(v.id,s);
  const box=$('#session'+v.id);if(box){box.innerHTML=studioSession(v.id);const p=$('#out'+v.id);if(p)p.scrollTop=p.scrollHeight}
  return
 }
 if(type==='output'){
  const s=sessions.get(v.id);if(!s)return;
  s.out=(s.out+v.text).slice(-26000);const p=$('#out'+v.id);if(p){p.textContent=s.out;if(p)p.scrollTop=p.scrollHeight}
  return
 }
 if(type==='list'){
  kit.items=v.items;kit.tools=v.tools;
  for(const p of kit.items){
   if(p.source==='xiaotudui/pytorch-tutorial'){
    const index=p.entries.findIndex(x=>x.endsWith('nn_conv.py'));
    if(index>=0&&!kit.choices.has(p.id))kit.choices.set(p.id,index);
    p.hint='默认先运行卷积示例，可切换到其他示例。部分练习会下载数据集或需要显卡。'
   }
   if(p.source==='Dainoar/SuperAutoStudy')p.hint='本机 Spring Boot 服务 · 127.0.0.1:18367。使用临时 H2 数据库，停止后清空。无独立网页首页。';
   if(kit.examples.some(([repo])=>repo===p.source))p.hint='打开工作台配置参数、查看教程和管理运行进度。';
  }
  drawProjects();return
 }
 if(type==='progress')kit.jobs.set(v.id,v.text);
  if(type==='end'){kit.jobs.delete(v.id);if($('#presets'))$('#presets').innerHTML=kit.examples.map(([r])=>'<div class="projcard"><strong>'+esc(r)+'</strong>'+projectRow(r)+'</div>').join('')}
 if(type==='message'){
  kit.messages.set(v.id,v.text);toast(v.text);
  const m=document.getElementById('msg'+v.id);if(m)m.textContent=v.text;
  if(v.text.startsWith('文件已部署')&&m){const el=$('#proj'+v.id);el.open=true;el.scrollIntoView({behavior:'smooth',block:'center'})}
 }
 if(type==='releases'){
  if(!v.urls.length)return toast('未找到支持的发布文件，可选择下载源码');
  kit.urls=v.urls;const m=$('#modal');if(m.open)return;
  hideSite();m.className='review';m.innerHTML='<div class="between"><h2>选择发布文件</h2><button onclick="this.closest(\'dialog\').close()">关闭</button></div><p class="hint">'+esc(v.id)+'　请选择适合 Windows 的文件。下载完成后自行决定是否运行。</p><div class="answers">'+v.urls.map((u,i)=>'<p><button onclick="this.closest(\'dialog\').close();pm(\'fetch\',kit.urls['+i+'])">'+esc(u.split('/').pop())+'</button></p>').join('')+'</div>';m.showModal()
 }
 drawJobs()
}

