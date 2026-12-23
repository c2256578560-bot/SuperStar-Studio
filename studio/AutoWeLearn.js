plugins.auto={
 id:'we',name:'Auto_WeLearn',v:'1.0b',author:'jhl337',
 desc:'社区版已内置原作者的 Windows 程序。首次启动无需下载插件。',
 tools:['随附安装','版本检测','SHA-256 校验','一键启动'],
 how:[['内置插件','来自 jhl337/Auto_WeLearn。仅供学习参考，永久免费，禁止倒卖和代刷牟利。'],
 ['直接启动','点击「一键启动」。本地程序通过大小与 SHA-256 校验后直接打开，无需连接 GitHub。'],
 ['登录与退出','在原作者的独立窗口中完成登录与操作。退出请关闭该窗口，在 Studio 中可查看退出状态。'],
 ['更新与修复','需要时点「检查更新」。仅更新或修复时联网下载，更新失败可继续使用已校验的内置版本。']]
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
 autoInfo={...autoInfo,busy:true,checking:action==='check'||action==='local',text:action==='check'?'正在检测最新版本':action==='local'?'正在核对内置文件':'正在准备启动',received:-1};
 awDraw();pm('autowe',action)
}
function awOpen(){
 if(!$('#awstate'))return;
 awDraw();if(!autoInfo.running&&!autoInfo.busy)awSend('local')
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
 const actions=a.running?'请在独立窗口中操作或退出':a.busy?(a.checking&&!autoQueue?btn('run','一键启动','primary'):'')+btn('cancel','取消'):(a.local?btn('run','一键启动','primary'):btn('update','在线修复并启动','primary'))+(update?btn('update','更新并启动'):'')+btn('check','检查更新');
 el.innerHTML='<div class="chips"><span>内置　v1.0b</span><span>本地　'+esc(a.local?.tag||(a.busy?'校验中':'待修复'))+'</span>'+(a.remote?'<span>发行版　'+esc(a.remote.tag)+'</span>':'')+(v?'<span>'+awSize(v.size)+'</span>':'')+'</div><p role="status">'+esc(a.text)+'</p>'+(a.busy?'<progress style="accent-color:#80e4ce;width:100%" '+(a.received>=0&&v?'max="'+v.size+'" value="'+a.received+'"':'')+'></progress>':'')+'<div class="row">'+actions+'</div><small style="overflow-wrap:anywhere">WeLearn.Helper.exe'+(v?'<br>预期 SHA-256　'+esc(v.sha):'')+'</small><p class="hint">第三方独立程序，仅供学习参考。启动无需下载，登录及课程操作需要联网。</p>'
}

