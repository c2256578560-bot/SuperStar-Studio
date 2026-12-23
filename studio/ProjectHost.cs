using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Text;
public static partial class Projects {
 static readonly Dictionary<string,CancellationTokenSource> work=new Dictionary<string,CancellationTokenSource>();
 static readonly Dictionary<string,Project> registry=new Dictionary<string,Project>();
 static Form hub;
 static MethodInfo emit;
 static void Notify(string type,object data){
  Action fire=()=>{if(!hub.IsDisposed)emit.Invoke(hub,new object[]{"projects",type,data});};
  if(!hub.IsDisposed&&hub.IsHandleCreated){if(hub.InvokeRequired)hub.BeginInvoke(fire);else fire();}
 }
 static string Tool(string name){
  var managed=Managed(name);if(managed!=null)return managed;
  if(name=="uv.exe"){string uv=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".local","bin",name);if(File.Exists(uv))return uv;}
  foreach(var d in Environment.GetEnvironmentVariable("PATH").Split(';')){
   try{string path=Path.Combine(d.Trim('"',' '),name);if(Path.IsPathRooted(path)&&File.Exists(path)&&!path.Contains("\\WindowsApps\\python"))return path;}catch{}
  }return null;
 }
 static void ListAll(){
  Directory.CreateDirectory(Store);registry.Clear();
  foreach(var d in Directory.GetDirectories(Store)){
   try{
    if(!Regex.IsMatch(Path.GetFileName(d),"^[0-9a-f]{32}$")||!File.Exists(Path.Combine(d,"project.json")))continue;
    var p=Json().Deserialize<Project>(File.ReadAllText(Path.Combine(d,"project.json")));
    if(p.id==Path.GetFileName(d))registry[p.id]=p;
   }catch{}
  }
  Notify("list",new{items=registry.Values.OrderByDescending(x=>Directory.GetCreationTimeUtc(Dir(x))).Select(p=>new{p.id,p.name,p.kind,p.source,p.home,p.entries,p.hint,p.readme,p.config,p.access,p.hash,p.requires,env=File.Exists(Venv(p)),ready=p.entries.Where(e=>Buildable(e)&&File.Exists(ReadyFile(p,e))).ToArray()}).ToArray(),
   tools=new[]{ "uv.exe","python.exe","node.exe","java.exe","mvn.cmd","docker.exe","jupyter.exe" }.Where(n=>Tool(n)!=null).Select(Path.GetFileNameWithoutExtension).ToArray()});
 }
 static string Venv(Project p){return Path.Combine(Store,p.id,"env","Scripts","python.exe");}
 static string Quote(string path){return "\""+path+"\"";}
 static Process Spawn(string path,string args,string cwd,bool visible){
  if(string.IsNullOrEmpty(path))throw new IOException("缺少运行环境，请先查看环境检测与项目说明");
  var psi=new ProcessStartInfo(path,args){UseShellExecute=false,WorkingDirectory=cwd,CreateNoWindow=!visible};
  if(Managed("java.exe")!=null)psi.EnvironmentVariables["JAVA_HOME"]=Path.Combine(Runtime,"jdk");
  psi.EnvironmentVariables["PATH"]=Path.Combine(Runtime,"node")+";"+Path.Combine(Runtime,"jdk","bin")+";"+psi.EnvironmentVariables["PATH"];
  psi.EnvironmentVariables["UV_HTTP_TIMEOUT"]="75";
  if(!visible){psi.RedirectStandardError=true;psi.RedirectStandardOutput=true;}
  return Process.Start(psi);
 }
 static void Step(string exe,string args,string cwd,Action<string> log,CancellationToken token){
  using(var proc=Spawn(exe,args,cwd,false)){
   string last="";
   DataReceivedEventHandler read=(s,e)=>{if(!string.IsNullOrWhiteSpace(e.Data)){last=e.Data.Substring(0,Math.Min(165,e.Data.Length));log(last);}};
   proc.OutputDataReceived+=read;proc.ErrorDataReceived+=read;
   proc.BeginOutputReadLine();proc.BeginErrorReadLine();
   using(token.Register(()=>{try{proc.Kill();}catch{}})){proc.WaitForExit();}
   token.ThrowIfCancellationRequested();if(proc.ExitCode!=0)throw new IOException("依赖准备失败 "+last);
  }
 }
 static string Npm(string node){
  if(node==null)throw new IOException("缺少 Node.js");
  string cli=Path.Combine(Path.GetDirectoryName(node),"node_modules","npm","bin","npm-cli.js");
  if(!File.Exists(cli))throw new IOException("请安装包含 npm 的 Node.js 运行时");return Quote(cli);
 }
 static void Prepare(Project p,string entry,Action<string> log,CancellationToken ct){
  string root=Dir(p),file=Inside(root,entry),cwd=Path.GetDirectoryName(file);
  if(Ext(entry)==".py"){
   var python=Tool("python.exe");string v=Venv(p);
   if(!File.Exists(v)){
    log("创建独立 Python 环境");Step(python,"-I -m venv "+Quote(Path.GetDirectoryName(Path.GetDirectoryName(v))),Store,log,ct);
   }
   if(p.requires!=null){
    log("安装 requirements.txt");Step(v,"-I -m pip install --disable-pip-version-check --no-input -r "+Quote(Inside(root,p.requires)),root,log,ct);
   }else if(Is(p.source,"bear-zd/ChaoXingReserveSeat"))Step(v,"-I -m pip install --disable-pip-version-check --no-input cryptography",root,log,ct);
   else if(Is(p.source,"xiaotudui/pytorch-tutorial"))Step(v,"-I -m pip install --disable-pip-version-check --no-input torch torchvision tensorboard pillow",root,log,ct);
   else if(File.Exists(Path.Combine(root,"pyproject.toml")))Step(v,"-I -m pip install --disable-pip-version-check --no-input .",root,log,ct);
   else log("没有依赖清单，仅创建独立环境");
  }else if(Is(Short(entry),"package.json")){
   var node=Tool("node.exe");Step(node,Npm(node)+" install --no-audit --no-fund",cwd,log,ct);
  }else throw new IOException("该入口无需此操作");
 }
 static void Run(Project p,string entry,string home){
  string path=Inside(Dir(p),entry),wd=Path.GetDirectoryName(path),ext=Ext(path),cmd=null,args="";
  if(!File.Exists(path))throw new IOException("入口文件已移动，请重新下载");
  if(Is(Short(path),"manifest.json")){
   Uri u;if(!Uri.TryCreate(home,UriKind.Absolute,out u)||u.Scheme!="https"||u.UserInfo!="")throw new IOException("请填写有效的 HTTPS 平台首页");
   var t=hub.GetType().Assembly.GetType("StudyWindow");
   var window=(Form)Activator.CreateInstance(t,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{new[]{p.name,u.AbsoluteUri,wd,p.access??""},p.id},null);
   window.Show(hub);return;
  }
  if(ext==".md"||ext==".rst"||ext==".txt"){Read(path);return;}
  if(ext==".html"||ext==".htm"){Process.Start(new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=wd});return;}
  if(ext==".exe")cmd=path;
  else if(ext==".py"){cmd=File.Exists(Venv(p))?Venv(p):Tool("python.exe");args=Quote(path);}
  else if(ext==".jar"){cmd=Tool("java.exe");args="-jar "+Quote(path);}
  else if(ext==".ipynb"){cmd=Tool("jupyter.exe");args="notebook "+Quote(path);}
  else if(Is(Short(path),"package.json")){
   var package=Json().Deserialize<Dictionary<string,object>>(Small(Dir(p),entry));cmd=Tool("node.exe");
   if(!package.ContainsKey("scripts"))throw new IOException("未定义 npm 脚本，请选择 JS 入口");
   var scripts=(Dictionary<string,object>)package["scripts"];
   string script=new[]{"start","dev","serve"}.FirstOrDefault(x=>scripts.ContainsKey(x));
   if(script==null)throw new IOException("未定义 start、dev 或 serve 脚本");args=Npm(cmd)+" run "+script;
  }else if(new[]{".js",".mjs",".cjs"}.Contains(ext)){
   if(path.EndsWith(".user.js",StringComparison.OrdinalIgnoreCase))throw new IOException("需要用户脚本管理器");
   cmd=Tool("node.exe");args=Quote(path);
  }else if(Is(Short(path),"pom.xml")){
   var mvn=Tool("mvn.cmd");
   if(mvn==null||Tool("java.exe")==null)throw new IOException("需要 JDK 和 Maven，请先安装并重启 Studio");
   if(mvn.IndexOfAny(new[]{'%','"','&','|','<','>','^'})>=0)throw new IOException("Maven 路径包含特殊字符");
   cmd=Path.Combine(Environment.SystemDirectory,"cmd.exe");args="/d /s /c \"\""+mvn+"\" spring-boot:run\"";
  }else if(ext==".yaml"||ext==".yml"){cmd=Tool("docker.exe");args="compose -f "+Quote(path)+" up";}
  else throw new IOException("请查看项目目录或说明");
  var proc=Spawn(cmd,args,wd,true);
  Notify("message",new{id=p.id,text="进程已启动 · PID "+proc.Id+"，请查看独立窗口"});
  proc.Exited+=(s,e)=>{Notify("message",new{id=p.id,text="进程退出 · 代码 "+proc.ExitCode});proc.Dispose();};proc.EnableRaisingEvents=true;
 }
 static void Read(string file){Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"notepad.exe"),Quote(file)){UseShellExecute=false});}
 static async void Handle(string[] a){
  string cmd=a[1],key=a.Length>2?a[2]:"";
  CancellationTokenSource c=null;
  try{
   if(cmd=="list"){ListAll();return;}
   if(cmd=="autowe"){AutoCommand(key);return;}
   if(cmd=="stop"&&active.ContainsKey(key)){ControlRun(cmd,key,a);return;}
   if(cmd=="cancel"){if(work.ContainsKey(key))work[key].Cancel();return;}
   if(work.ContainsKey(key))return;
   string local=null;
   if(cmd=="local"){
    using(var f=new OpenFileDialog{Filter="可导入项目|*.zip;*.crx;*.exe;*.jar;*.py;*.js;*.html;*.ipynb;*.mjs;*.htm;*.md;*.cjs"}){
     if(f.ShowDialog(hub)!=DialogResult.OK)return;
     local=f.FileName;key="本地导入";
    }
   }
   c=new CancellationTokenSource();work[key]=c;
   DateTime last=DateTime.MinValue;
   Action<string> log=t=>{if((DateTime.UtcNow-last).TotalMilliseconds<200)return;last=DateTime.UtcNow;Notify("progress",new{id=key,text=t});};
   if(cmd=="runtime"){log("正在获取运行环境");await Task.Run(()=>EnvironmentSetup(key,log,c.Token));ListAll();Notify("message",new{id=key,text="运行环境已准备 · "+key});return;}
   if(cmd=="release"){
    log("查询发布包");var urls=await Task.Run(()=>Releases(key,c.Token));
    Notify("releases",new{id=key,urls});return;
   }
   if(cmd=="fetch"||cmd=="local"){
    log("准备安装");var item=await Task.Run(()=>Import(key,local,Store,log,c.Token));ListAll();
    Notify("message",new{id=item.id,text="文件已部署 · "+item.name+" · "+item.kind});return;
   }
   Project p;if(!registry.TryGetValue(key,out p))return;
   if(pages.ContainsKey(key)){
    if(cmd=="stop")pages[key].Close();
    else if(cmd=="focus")pages[key].Activate();
    else if(cmd=="course")OpenActivity(key,a[3]);
    return;
   }
   if(cmd=="page"){DeskPage(p,a[3],a[4]);return;}
   if(cmd=="javaCourse"||cmd=="javaStart"){await JavaAction(key,cmd,a[3]);return;}
   if(cmd=="input"||cmd=="stop"){ControlRun(cmd,key,a);return;}
   if(active.ContainsKey(key)&&(cmd=="run"||cmd=="prepare"||cmd=="hide"))throw new IOException("请先停止正在运行的项目");
   if(cmd=="hide"){File.Move(Path.Combine(Store,p.id,"project.json"),Path.Combine(Store,p.id,"removed.json"));ListAll();return;}
   if(cmd=="folder"){Process.Start(new ProcessStartInfo("explorer.exe",Quote(Dir(p))){UseShellExecute=true});return;}
   if(cmd=="read"||cmd=="config"){Read(Inside(Dir(p),cmd=="read"?p.readme:p.config));return;}
   int i=int.Parse(a[3]);var entry=p.entries[i];
   bool build=Buildable(entry),js=new[]{".js",".mjs",".cjs"}.Contains(Ext(entry));
   if(js&&entry.EndsWith(".user.js",StringComparison.OrdinalIgnoreCase))throw new IOException("需要用户脚本管理器");
   bool need=build&&(!File.Exists(ReadyFile(p,entry))||IsPython(entry)&&!File.Exists(Venv(p))||Is(Short(entry),"pom.xml")&&Tool("java.exe")==null||Is(Short(entry),"package.json")&&Tool("node.exe")==null);
   if(cmd=="prepare"||cmd=="run"&&(need||Ext(entry)==".jar"||js)){
    log("正在检查环境与依赖");await Task.Run(()=>Setup(p,entry,log,c.Token));ListAll();
    if(cmd=="prepare")Notify("message",new{id=key,text="环境准备完成，请核对项目配置再启动"});
   }
   if(cmd=="run"){
    if(build||Ext(entry)==".jar"||js)ManagedRun(p,entry,a.Length>5?a[5]:null);
    else Run(p,entry,a[4]);
   }
  }catch(Exception e){Notify("message",new{id=key,text=c!=null&&c.IsCancellationRequested?"已取消":"操作未完成 · "+e.GetBaseException().Message});}
  finally{if(c!=null){work.Remove(key);c.Dispose();Notify("end",new{id=key});}}
 }
 public static bool Route(object owner,object args){
  try{
   var raw=(string)args.GetType().GetProperty("WebMessageAsJson").GetValue(args,null);
   if(raw==null||raw.Length>8192||!raw.Contains("\"projects\""))return false;
   var a=Json().Deserialize<string[]>(raw);if(a.Length<2||a[0]!="projects")return false;
   if(hub==null){
    hub=(Form)owner;emit=owner.GetType().GetMethod("Emit");
    hub.FormClosing+=(s,e)=>{
     if(!e.Cancel&&autoJob!=null&&!AutoRunning()&&active.Count+work.Count==0)autoJob.Cancel();
     if(e.Cancel||active.Count+work.Count==0)return;
     if(MessageBox.Show("关闭会停止正在运行的项目和下载，确定退出？","项目运行中心",MessageBoxButtons.YesNo)!=DialogResult.Yes){e.Cancel=true;return;}
     if(autoJob!=null&&!AutoRunning())autoJob.Cancel();
     foreach(var job in work.Values.ToArray())job.Cancel();
     foreach(var id in active.Keys.ToArray())try{ControlRun("stop",id,null);}catch{}
    };
   }
   Handle(a);return true;
  }catch{return false;}
 }
}
