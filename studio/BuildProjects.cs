using System;
using System.Linq;
using System.Text;
using System.IO;
using System.IO.Compression;
using Mono.Cecil;
using Mono.Cecil.Cil;
class BuildProjects{
 static void Main(){
  using(var m=ModuleDefinition.ReadModule("StudioBase.dll")){
   m.Kind=ModuleKind.Windows;
   m.EntryPoint=m.GetType("Entry").Methods.Single(x=>x.Name=="Main");
   if(m.Mvid.ToString()!="701c337d-c36b-4e3e-93a1-22c32369fd24")throw new Exception("Unexpected input");
   var msg=m.GetType("Hub").Methods.Single(x=>x.Name=="Message");
   var route=msg.Body.GetILProcessor();var first=msg.Body.Instructions[0];
   route.InsertBefore(first,route.Create(OpCodes.Ldarg_0));
   route.InsertBefore(first,route.Create(OpCodes.Ldarg_2));
   route.InsertBefore(first,route.Create(OpCodes.Call,m.ImportReference(typeof(Projects).GetMethod("Route"))));
   route.InsertBefore(first,route.Create(OpCodes.Brfalse,first));
   route.InsertBefore(first,route.Create(OpCodes.Ret));
   var method=m.GetType("Tutor").Methods.Single(x=>x.Name=="Model");
   method.Body=new MethodBody(method);
   var il=method.Body.GetILProcessor();
   il.Emit(OpCodes.Ldsfld,m.GetType("Entry").Fields.Single(x=>x.Name=="local"));
   il.Emit(OpCodes.Call,m.ImportReference(typeof(ModelStore).GetMethod("Get")));
   il.Emit(OpCodes.Ret);
   var pack=(EmbeddedResource)m.Resources.Single(x=>x.Name=="pack");
   var buf=new MemoryStream();
   using(var input=new ZipArchive(pack.GetResourceStream(),ZipArchiveMode.Read))
   using(var output=new ZipArchive(buf,ZipArchiveMode.Create,true)){
    foreach(var item in input.Entries){
     var entry=output.CreateEntry(item.FullName,CompressionLevel.Optimal);
     using(var src=item.Open())using(var dst=entry.Open()){
      if(item.FullName!="home.html"){src.CopyTo(dst);continue;}
      var html=new StreamReader(src).ReadToEnd();
      int firstAuto=html.IndexOf("function autoPage(){",StringComparison.Ordinal);
      int afterAuto=html.IndexOf("let scans=",firstAuto,StringComparison.Ordinal);
      html=html.Substring(0,firstAuto)+File.ReadAllText("AutoWeLearn.js")+"\n"+html.Substring(afterAuto);
      html=html.Replace("'plus','queue','ycc','brain'","'plus','queue','auto','ycc','brain'")
       .Replace("on?'已启用':'已内置'","on?'已启用':k==='auto'?'按需安装':'已内置'")
       .Replace("if(view==='market')renderMarket();else go(id)","if(k==='auto')go('we');else if(view==='market')renderMarket();else go(id)")
       .Replace("!['star','auto'].includes(pref[i])","pref[i]!=='star'")
       .Replace("const key=repoAdapters.get(repo.toLowerCase());","if(repo.toLowerCase()==='jhl337/auto_welearn')return '<button class=\"primary\" onclick=\"activateAdapter(\\'auto\\')\">Auto_WeLearn · 版本与启动</button>';const key=repoAdapters.get(repo.toLowerCase());")
       .Replace("if(kind==='desktop'&&id==='we'&&chosen.we==='auto')return desktopEvent(v);","")
       .Replace("if(id==='market')renderMarket();","if(id==='we'&&!demo&&chosen.we==='auto')awOpen();if(id==='market')renderMarket();")
       .Replace("querySelectorAll('.plug').length!==7","querySelectorAll('.plug').length!==8")
       .Replace("if(id==='catalog'){receiveCatalog","if(id==='projects'&&(kind==='autowe'||kind==='autobytes')){awEvent(kind,v);return}\n if(id==='catalog'){receiveCatalog");
      html=html.Replace("function discoverPage(){",File.ReadAllText("Projects.js")+"\n"+File.ReadAllText("Desk.js")+"\nfunction discoverPage(){")
       .Replace("main.innerHTML=id==='we'","main.innerHTML=id==='desk'?deskPage():id==='we'")
       .Replace("if(id==='market')renderMarket();","if(id==='desk'){drawDesk();pm('list')}if(id==='market')renderMarket();")
       .Replace("function update(){","function update(){if(view==='desk')deskTick();")
       .Replace("...ids,'add','market'].map(tab)","...ids,'desk','add','market'].map(tab)")
       .Replace("market:'插件市场',add:'＋'","market:'插件市场',desk:'工作台',add:'＋'")
       .Replace("免登录查看插件与教程，或选择平台登录。","<button class=\"link\" onclick=\"openProjects()\">打开项目运行中心　→</button>")
       .Replace("<h1>发现更多平台</h1>","<h1>项目运行中心</h1>")
       .Replace("if(id==='catalog'){receiveCatalog","if(id==='projects'){if(kind!=='desk')projectEvent(kind,v);deskEvent(kind,v);return}\n if(id==='catalog'){receiveCatalog")
       .Replace("function renderDiscover(){","function renderDiscover(){pm('list');drawProjects();")
       .Replace("自动检测 GitHub 发布包与默认分支，兼容插件可一键安装。","网页扩展、独立程序和源码项目都可以从这里部署。")
       .Replace("搜平台名或粘贴 GitHub 仓库地址。检测后，核对作者、访问范围，再点「安装并启用」。","搜索平台、粘贴仓库链接或导入本地文件。扩展可直接启用，源码项目下载后按需准备环境。")
       .Replace("暂不运行仓库里的安装脚本、EXE 或编译命令。","项目库另支持 ZIP、CRX、Python、Node.js、Java、HTML、Jupyter、Docker Compose 和 Windows EXE。在线下载单包上限 256 MB。旧扩展仅尝试迁移内容脚本。")
       .Replace("<h3>我的平台</h3>","$"+"{projectPanel()}<h3>我的平台</h3>")
       .Replace("<div class=\"row topics\">","<div class=\"projbuttons\"><button class=\"tiny\" onclick=\"projectInput()\">直接部署仓库或发布链接</button><small>可跳过 GitHub 搜索</small></div><div class=\"row topics\">")
       .Replace("if(!c||c.status==='pending')return ","if(!c||c.status==='pending')return projectRow(repo,found?.results[j]?.language)+")
       .Replace("if(problem){$('#hits').innerHTML=", "if(problem){$('#hits').innerHTML=(/^[a-z0-9_.-]+\\/[a-z0-9_.-]+$/i.test(phrase)?projectRow(phrase):'')+")
       .Replace("if(c.status!=='ready')return ","if(c.status!=='ready')return projectRow(repo,found?.results[j]?.language)+")
       .Replace("检测未完成':'暂不支持","扩展检测未完成':'未匹配直装扩展")
       .Replace("</style>",File.ReadAllText("Projects.css")+File.ReadAllText("Desk.css")+"</style>")
       .Replace("go('home');window.checkStatus='pass'","go('add');await wait(()=>$('#runtimes')?.textContent.includes('已检测到')&&$('#presets')?.children.length===7,'project library');if(!checkRow('TechXueXi/TechXueXi',0).includes('projectAction'))throw Error('source install missing');go('home');window.checkStatus='pass'");
      html=html.Replace("go('home');window.checkStatus='pass'","verifyDesk();go('home');window.checkStatus='pass'");
      string marker="if(manualPause||t.submitted||r.value)return requestNext();";
      if(!html.Contains(marker))throw new Exception("Unknown interface");
      html=html.Replace(marker,"if(d.error){manualPause=true;log('we','模型未就绪，请点击继续填答重试');return}"+marker);
      html=html.Replace("本地答题助手 · 等待练习页","本地答题助手 · 首次识题时自动下载 1.12 GB 模型");
      byte[] bytes=Encoding.UTF8.GetBytes(html);
      dst.Write(bytes,0,bytes.Length);
     }
    }
   }
   m.Resources.Remove(pack);
   m.Resources.Add(new EmbeddedResource("pack",pack.Attributes,buf.ToArray()));
   m.Mvid=Guid.NewGuid();
   Directory.CreateDirectory("projects");
   m.Write(@"projects\SuperStar Studio.exe");
   File.Copy("ModelStore.dll",@"projects\ModelStore.dll",true);
   File.Copy("ProjectHost.dll",@"projects\ProjectHost.dll",true);
  }
 }
}
