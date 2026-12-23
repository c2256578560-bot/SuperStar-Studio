using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Net;
using System.Linq;
using System.Threading;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
public static partial class Projects{
 static readonly string Runtime=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SuperStar","Runtime");
 static readonly SemaphoreSlim installLock=new SemaphoreSlim(1,1);
 static readonly string AppDir=AppDomain.CurrentDomain.BaseDirectory;
 static string Managed(string exe){
  string rel=exe=="uv.exe"?"uv\\uv.exe":exe=="java.exe"?"jdk\\bin\\java.exe":exe=="mvn.cmd"?"maven\\bin\\mvn.cmd":exe=="node.exe"?"node\\node.exe":exe=="docker.exe"?"docker\\docker.exe":null;
  if(rel==null)return null;
  string path=Path.Combine(Runtime,rel);return File.Exists(path)?path:null;
 }
 static void FetchRuntime(string target,string name,string[] urls,string hash,Action<string> log,CancellationToken ct){
  Exception err=null;
  foreach(var url in urls){
   try{
    log("连接 "+new Uri(url).Host+" · "+name);
    ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
    var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=25000;req.ReadWriteTimeout=40000;req.UserAgent="SuperStar-Studio/1.3";
    using(ct.Register(req.Abort))
    using(var res=(HttpWebResponse)req.GetResponse()){
     if(res.ResponseUri.Scheme!="https")throw new IOException("非 HTTPS 下载");
     using(var stream=res.GetResponseStream())using(var f=File.Create(target)){
      int n;long total=0;var b=new byte[131072];DateTime t=DateTime.MinValue;
      while((n=stream.Read(b,0,b.Length))>0){
       ct.ThrowIfCancellationRequested();total+=n;if(total>600L*MB)throw new IOException("运行时过大");f.Write(b,0,n);
       if((DateTime.Now-t).TotalMilliseconds>500){log(name+" · "+total/MB+" MB "+(res.ContentLength>0?" · "+100*total/res.ContentLength+"%":""));t=DateTime.Now;}
      }
     }
    }
    if(!Is(Sum(target),hash))throw new IOException(name+" 下载文件校验不符，已停止安装");
    return;
   }catch(Exception e){ct.ThrowIfCancellationRequested();err=e;}
  }throw new IOException(name+" 下载失败："+err.Message);
 }
 static string Need(string exe,Action<string> log,CancellationToken ct){
  string found=Tool(exe);if(found!=null&&(exe!="java.exe"||File.Exists(Path.Combine(Path.GetDirectoryName(found),"javac.exe"))))return found;
  installLock.Wait(ct);
  try{
   Directory.CreateDirectory(Runtime);
   if(Managed(exe)!=null)return Managed(exe);
   string key,hash;string[] urls;
   if(exe=="uv.exe"){
    key="uv";hash="48A12390421F91AF8A8993CF15C38297C0BB121936046286E287975B2FBF1789";
    var file="/packages/af/14/0f07d0b2e561548b4e3006208480a5fce8cdaae5247d85efbfb56e8e596b/uv-0.9.5-py3-none-win_amd64.whl";
    urls=new[]{"https://mirrors.aliyun.com/pypi"+file,"https://files.pythonhosted.org"+file};
   }else if(exe=="java.exe"){
    key="jdk";hash="364901796B376C427B4A0FF1CAEBC7ED37C0B055D6A1846B2E2258FC3B166683";
    urls=new[]{"https://aka.ms/download-jdk/microsoft-jdk-17-windows-x64.zip"};
   }else if(exe=="mvn.cmd"){
    key="maven";hash="4EC3F26FB1A692473AEA0235C300BD20F0F9FE741947C82C1234CEFD76AC3A3C";
    var file="/org/apache/maven/apache-maven/3.9.9/apache-maven-3.9.9-bin.zip";
    urls=new[]{"https://maven.aliyun.com/repository/central"+file,"https://repo.maven.apache.org/maven2"+file};
   }else if(exe=="node.exe"){
    key="node";hash="21C2D9735C80B8F86DAB19305AA6A9F6F59BBC808F68DE3EEF09D5832E3BFBBD";
    urls=new[]{"https://nodejs.org/dist/v22.16.0/node-v22.16.0-win-x64.zip","https://npmmirror.com/mirrors/node/v22.16.0/node-v22.16.0-win-x64.zip"};
   }else throw new IOException("需要 "+exe);
   string temp=Path.Combine(Runtime,Guid.NewGuid().ToString("N")),zip=temp+".zip";
   try{
    FetchRuntime(zip,key,urls,hash,log,ct);log("解压并检查 "+key);Directory.CreateDirectory(temp);
    if(key=="uv"){
     using(var z=ZipFile.OpenRead(zip))z.Entries.Single(x=>x.Name=="uv.exe").ExtractToFile(Path.Combine(temp,exe));
    }else Unpack(new Project(),zip,temp,ct);
    if(!Directory.GetFiles(temp,exe,SearchOption.AllDirectories).Any())throw new IOException("运行时入口不存在");
    Directory.Move(temp,Path.Combine(Runtime,key));
   }finally{if(File.Exists(zip))File.Delete(zip);if(Directory.Exists(temp))Directory.Delete(temp,true);}
   return Managed(exe);
  }finally{installLock.Release();}
 }
 static void Driver(string root,Action<string> log,CancellationToken ct){
  string dir=Path.Combine(root,"SourcePackages","chrome"),exe=Path.Combine(dir,"chromedriver.exe");
  string chrome=new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}.Select(r=>Path.Combine(r,@"Google\Chrome\Application\chrome.exe")).FirstOrDefault(File.Exists);
  if(chrome==null)throw new IOException("需要 Chrome 浏览器，请从环境管理安装后重试");
  int major=FileVersionInfo.GetVersionInfo(chrome).FileMajorPart;
  Directory.CreateDirectory(dir);
  if(major!=159){
   string meta="https://googlechromelabs.github.io/chrome-for-testing/latest-versions-per-milestone-with-downloads.json";
   var web=new WebClient();var data=Json().DeserializeObject(web.DownloadString(meta)) as Dictionary<string,object>;
   var ms=(Dictionary<string,object>)data["milestones"];string v=(string)((Dictionary<string,object>)ms[major.ToString()])["version"];
   if(!Regex.IsMatch(v,@"^\d+\.\d+\.\d+\.\d+$"))throw new IOException("未找到对应驱动");
   string file=Path.Combine(dir,"driver-"+v+".zip");
   log("从 Google 获取匹配驱动 "+v);
   using(ct.Register(web.CancelAsync))web.DownloadFileTaskAsync(new Uri("https://storage.googleapis.com/chrome-for-testing-public/"+v+"/win64/chromedriver-win64.zip"),file).GetAwaiter().GetResult();
   using(var z=ZipFile.OpenRead(file))z.GetEntry("chromedriver-win64/chromedriver.exe").ExtractToFile(exe,true);
   File.Delete(file);return;
  }
  var zip=Path.Combine(dir,"driver.zip");
  var suffix="/159.0.8154.112/win64/chromedriver-win64.zip";
  FetchRuntime(zip,"ChromeDriver",new[]{"https://cdn.npmmirror.com/binaries/chrome-for-testing"+suffix,"https://storage.googleapis.com/chrome-for-testing-public"+suffix},"5FDD353DE54A18EB904C0C5DF5D98184E7DB6725CC95BBFD1848CB2E6BF8C269",log,ct);
  using(var z=ZipFile.OpenRead(zip))z.GetEntry("chromedriver-win64/chromedriver.exe").ExtractToFile(exe,true);
  File.Delete(zip);
 }
 static bool Special(Project p,string name){return Is(p.source,name);}
 static string ReadyFile(Project p,string entry){
  string type=Is(Short(entry),"pom.xml")?"maven":Is(Short(entry),"package.json")?"npm":Ext(entry)==".ipynb"?"jupyter":"python";
  return Path.Combine(Store,p.id,"studio-"+type+".ready");
 }
 static bool IsPython(string entry){return Ext(entry)==".py"||Ext(entry)==".ipynb";}
 static bool Buildable(string e){return IsPython(e)||Is(Short(e),"package.json")||Is(Short(e),"pom.xml");}
 static void Setup(Project p,string entry,Action<string> log,CancellationToken ct){
  var root=Dir(p);string cwd=Path.GetDirectoryName(Inside(root,entry));string mark=ReadyFile(p,entry);
  if(File.Exists(mark))File.Delete(mark);
  if(IsPython(entry)){
   var uv=Need("uv.exe",log,ct);var py=Venv(p);
   if(!File.Exists(py)){
    log("获取 Python 3.12，创建项目环境");
    Step(uv,"venv --python 3.12 "+Quote(Path.GetDirectoryName(Path.GetDirectoryName(py))),RuntimeDir(),log,ct);
   }
   string args="";
   if(Special(p,"TechXueXi/TechXueXi"))args="requests==2.32.5 lxml colorama beautifulsoup4 selenium==3.141.0 pyhocon pyzbar pillow pyTelegramBotAPI gunicorn PySocks urllib3==1.26.20 itsdangerous Flask==2.2.5 Flask_SQLAlchemy==2.5.1 "+Quote("SQLAlchemy<2")+" "+Quote("Werkzeug<3")+" Flask_Cors qrcode "+Quote("setuptools<81");
   else if(Special(p,"LnYo-Cly/ChaoXingAutoSign"))args="pycryptodome requests lxml";
   else if(Special(p,"bear-zd/ChaoXingReserveSeat"))args="requests cryptography";
   else if(Special(p,"xiaotudui/pytorch-tutorial"))args="torch torchvision tensorboard pillow";
   else if(p.requires!=null)args="-r "+Quote(Inside(root,p.requires));
   else if(File.Exists(Path.Combine(root,"pyproject.toml")))args=".";
   if(Ext(entry)==".ipynb")args+=" notebook";
   if(args.Length>0){
    var cmd="pip install --python "+Quote(py)+" ";
    try{Step(uv,cmd+"--default-index https://mirrors.aliyun.com/pypi/simple "+args,root,log,ct);}
    catch(IOException){ct.ThrowIfCancellationRequested();log("切换至 PyPI");Step(uv,cmd+args,root,log,ct);}
   }
   Step(uv,"pip check --python "+Quote(py),root,log,ct);
   if(Special(p,"TechXueXi/TechXueXi"))Driver(root,log,ct);
  }else if(Is(Short(entry),"pom.xml")){
   string java=Need("java.exe",log,ct),mvn=Need("mvn.cmd",log,ct);
   string file="pom.xml";
   if(Special(p,"Dainoar/SuperAutoStudy")){
    string xml=File.ReadAllText(Path.Combine(cwd,file));file="studio-pom.xml";
    xml=Regex.Replace(xml,"<bootclasspath>.*?</bootclasspath>","");
    xml=xml.Insert(xml.LastIndexOf("</dependencies>",StringComparison.Ordinal),"<dependency><groupId>com.h2database</groupId><artifactId>h2</artifactId><scope>runtime</scope></dependency>");
    File.WriteAllText(Path.Combine(cwd,file),xml,new UTF8Encoding(false));
    File.Copy(Path.Combine(AppDir,"studio-schema.sql"),Path.Combine(cwd,"studio-schema.sql"),true);
   }
   var settings=Path.Combine(RuntimeDir(),"settings.xml");
   if(!File.Exists(settings))File.WriteAllText(settings,"<settings><mirrors><mirror><id>public</id><mirrorOf>*</mirrorOf><url>https://maven.aliyun.com/repository/public</url></mirror></mirrors></settings>");
   string opts=" -B -s "+Quote(settings)+" "+Quote("-Dmaven.repo.local="+Path.Combine(Runtime,"m2"))+" -DskipTests -f "+file+" package";
   Step(Path.Combine(Environment.SystemDirectory,"cmd.exe"),"/d /s /c \""+Quote(mvn)+opts+"\"",cwd,log,ct);
  }else if(Is(Short(entry),"package.json")){Need("node.exe",log,ct);Prepare(p,entry,log,ct);}
  else if(Ext(entry)==".jar")Need("java.exe",log,ct);
  else if(new[]{".js",".cjs",".mjs"}.Contains(Ext(entry)))Need("node.exe",log,ct);
  if(Buildable(entry))File.WriteAllText(mark,"1.3");
 }
 static string RuntimeDir(){Directory.CreateDirectory(Runtime);return Runtime;}
}
