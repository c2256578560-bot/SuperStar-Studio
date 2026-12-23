plugins.auto={
 id:'we',name:'Auto_WeLearn',v:'GitHub',author:'jhl337',
 desc:'首次使用从原作者的 GitHub Releases 下载 Windows 程序，校验后在独立窗口启动。',
 tools:['版本检测','下载进度','SHA-256 校验','一键启动'],
 how:[['选择来源','确认信任 jhl337/Auto_WeLearn。社区版不包含该程序，首次启动会联网下载。'],
 ['安装并启动','点击「下载并启动」。文件通过大小与 SHA-256 校验后自动启动，无需手动解压。'],
 ['登录与退出','在原作者的独立窗口中完成登录与操作。退出请关闭该窗口，在 Studio 中可查看退出状态。'],
 ['更新与修复','打开本页时检查发行版本。已有可用版本时可直接启动。校验异常时会重新下载，下载失败可重试。']]
};
let autoInfo={text:'正在读取版本信息',busy:false},autoQueue=false;
function autoPage(){
 return title('we')+'<section class="wide"><div class="panel inside stack"><h2>Auto_WeLearn</h2><div class="between"><small>jhl337 / Auto_WeLearn　·　Windows</small><button class="link" onclick="pm(\'autowe\',\'source\')">原作者发行页 ↗</button></div><div id="awstate" class="stack"></div></div><article class="panel guide"><h2>使用教程</h2><ol>'+plugins.auto.how.map(([t,d])=>'<li><b>'+t+'</b>　'+d+'</li>').join('')+'</ol></article></section>'
}
function localStatus(){return autoInfo.text}
function awSize(n){return (n/1048576).toFixed(1)+' MB'}
function awSend(action){
 if(action==='cancel'){autoQueue=false;pm('autowe',action);return}
 if(autoInfo.running)return;
 if(autoInfo.busy){
  if(action==='run'&&autoInfo.checking){autoQueue=true;autoInfo.text='检测完成后将启动';awDraw()}
  return
 }
 autoInfo={...autoInfo,busy:true,checking:action==='check',text:action==='check'?'正在检测最新版本':'正在准备启动',received:-1};
 awDraw();pm('autowe',action)
}
function awOpen(){
 if(!$('#awstate'))return;
 awDraw();if(!autoInfo.running&&!autoInfo.busy)awSend('check')
}
function awEvent(kind,data){
 if(kind==='autobytes'){
  autoInfo.received=data.received;
  autoInfo.text=data.received===data.total?'正在校验 SHA-256':'正在下载　'+awSize(data.received)+' / '+awSize(data.total)+'　'+Math.floor(data.received*100/data.total)+'%';
 }else{
  const checking=autoInfo.checking&&data.busy;
  autoInfo={...data,checking};
  if(!data.busy&&autoQueue){autoQueue=false;if(!data.running){awSend('run');return}}
 }
 awDraw()
}
function awDraw(){
 const el=$('#awstate');if(!el)return;
 const a=autoInfo,v=a.remote||a.local,update=a.local&&a.remote&&a.local.sha!==a.remote.sha;
 const btn=(action,label,cl='')=>'<button class="'+cl+'" onclick="awSend(\''+action+'\')">'+label+'</button>';
 const actions=a.running?'请在独立窗口中操作或退出':a.busy?(a.checking&&!autoQueue?btn('run',a.local?'启动':'下载并启动','primary'):'')+btn('cancel','取消'):btn('run',a.local?'一键启动':'下载并启动','primary')+(update?btn('update','更新并启动'):'')+btn('check','检查更新');
 el.innerHTML='<div class="chips"><span>本地　'+esc(a.local?.tag||'未安装')+'</span><span>发行版　'+esc(a.remote?.tag||'待核实')+'</span>'+(v?'<span>'+awSize(v.size)+'</span>':'')+'</div><p role="status">'+esc(a.text)+'</p>'+(a.busy?'<progress style="accent-color:#80e4ce;width:100%" '+(a.received>=0&&v?'max="'+v.size+'" value="'+a.received+'"':'')+'></progress>':'')+'<div class="row">'+actions+'</div><small style="overflow-wrap:anywhere">WeLearn.Helper.exe'+(v?'<br>预期 SHA-256　'+esc(v.sha):'')+'</small><p class="hint">第三方独立程序，点击启动即同意下载并运行。校验用于确认文件与发行记录一致。请先确认信任原作者。</p>'
}

