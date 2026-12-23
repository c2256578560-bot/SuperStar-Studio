using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

public sealed class Project {
 public string id,name,source,hash,kind,hint,readme,config,home,access,root,requires;
 public List<string> files=new List<string>();
 public List<string> entries=new List<string>();
}
public static partial class Projects {
 const int MB=1024*1024;
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=8*MB};}
 static readonly string Store=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SuperStar","Projects");
 static string Dir(Project p){return Path.Combine(Store,p.id,"files");}
 static bool Repo(string r){return Regex.IsMatch(r,@"^[A-Za-z0-9_-]+/[A-Za-z0-9_.-]+$")&& !r.Contains("..")&&r.Length<180;}
 static bool Is(string x,string y){return string.Equals(x,y,StringComparison.OrdinalIgnoreCase);}
 static string Short(string n){return Path.GetFileName(n);}
 static string Ext(string n){return Path.GetExtension(n).ToLowerInvariant();}
 static string Inside(string root,string rel){
  rel=rel.Replace('/','\\');
  if(rel.Split('\\').Any(s=>s==""||s=="."||s==".."||s.Trim()!=s||s.EndsWith(".")||s.IndexOfAny(Path.GetInvalidFileNameChars())>=0||Regex.IsMatch(s,@"(?i)^(con|prn|aux|nul|com[0-9]|lpt[0-9])(\.|$)")))throw new IOException("包内路径无效，请检查文件名");
  string path=Path.GetFullPath(Path.Combine(root,rel));
  if(!path.StartsWith(Path.GetFullPath(root)+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("包内路径越界");
  return path;
 }
 static string Sum(string file){using(var s=File.OpenRead(file))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
 static void Download(string url,string file,Action<string> log,CancellationToken ct){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var request=(HttpWebRequest)WebRequest.Create(url);
  request.Timeout=24000;request.ReadWriteTimeout=30000;request.UserAgent="SuperStar-Studio/1.2";
  using(ct.Register(request.Abort))
  using(var res=(HttpWebResponse)request.GetResponse()){
   var host=res.ResponseUri.Host;
   if(res.ResponseUri.Scheme!="https"||!(host=="github.com"||host.EndsWith(".github.com")||host.EndsWith(".githubusercontent.com")))throw new IOException("下载跳转目标不在 GitHub");
   if(res.ContentLength>256L*MB)throw new IOException("超过 256 MB，请使用本地导入");
   using(var input=res.GetResponseStream())using(var output=File.Create(file)){
    byte[] b=new byte[65536];int n;long total=0;var stamp=DateTime.MinValue;
    while((n=input.Read(b,0,b.Length))>0){
     total+=n;ct.ThrowIfCancellationRequested();
     if(total>256L*MB)throw new IOException("超过 256 MB 在线上限");
     output.Write(b,0,n);
     if((DateTime.UtcNow-stamp).TotalMilliseconds>400){stamp=DateTime.UtcNow;log("下载中 "+(total/1048576.0).ToString("F1")+" MB"+(res.ContentLength>0?"  ·  "+total*100/res.ContentLength+"%":""));}
    }
    if(total==0||res.ContentLength>0&&total!=res.ContentLength)throw new IOException("下载不完整");
   }
  }
 }
 static long ZipStart(Stream s){
  var r=new BinaryReader(s);uint magic=r.ReadUInt32();
  if(magic!=0x34327243)return 0;
  uint v=r.ReadUInt32();long n=r.ReadUInt32();
  if(v==2)n+=16L+r.ReadUInt32();else if(v==3)n+=12;else throw new IOException("无法识别的 CRX 版本");
  if(n>=s.Length||n>16*MB)throw new IOException("CRX 头无效");return n;
 }
 static void Unpack(Project p,string src,string dir,CancellationToken ct){
  using(var f=File.OpenRead(src)){
   long skip=ZipStart(f);f.Position=skip;
   using(var stream=new MemoryStream()){
    if(skip>0)f.CopyTo(stream);
    stream.Position=0;
    using(var zip=new ZipArchive(skip==0?(Stream)f:stream,ZipArchiveMode.Read)){
     if(zip.Entries.Count>14000)throw new IOException("文件数超过 14000");
     var entries=zip.Entries.Where(x=>x.Name.Length>0).ToArray();
     if(entries.Length==0)throw new IOException("压缩包为空");
     string prefix=entries[0].FullName.Split('/')[0]+"/";
     if(!entries.All(x=>x.FullName.StartsWith(prefix,StringComparison.Ordinal))||prefix=="../"||prefix=="./"||prefix=="/"||prefix.Contains(":")||prefix.Contains("\\"))prefix="";
     long bytes=0;byte[] b=new byte[65536];
     foreach(var e in entries){
      ct.ThrowIfCancellationRequested();
      if(((e.ExternalAttributes>>16)&0xf000)==0xa000)throw new IOException("压缩包包含符号链接");
      string rel=e.FullName.Substring(prefix.Length).Replace('/','\\'),dst=Inside(dir,rel);
      if(e.Length>512L*MB||bytes+e.Length>1024L*MB)throw new IOException("解压内容超过安全上限");
      Directory.CreateDirectory(Path.GetDirectoryName(dst));
      using(var input=e.Open())using(var output=new FileStream(dst,FileMode.CreateNew,FileAccess.Write)){
       int n;while((n=input.Read(b,0,b.Length))>0){bytes+=n;if(bytes>1024L*MB)throw new IOException("展开过大");output.Write(b,0,n);}
      }
      p.files.Add(rel);
     }
    }
   }
  }
 }
 static string Small(string dir,string file){
  var path=Inside(dir,file);if(new FileInfo(path).Length>2*MB)throw new IOException("描述文件过大");return File.ReadAllText(path);
 }
 static string[] Strings(object value){return ((System.Collections.IEnumerable)value).Cast<object>().Select(x=>Convert.ToString(x)).ToArray();}
 static bool Extension(Project p,string dir,string manifest){
  var j=Json();var m=j.Deserialize<Dictionary<string,object>>(Small(dir,manifest));
  if(m==null||!m.ContainsKey("manifest_version")||!m.ContainsKey("content_scripts"))return false;
  var path=Path.GetDirectoryName(Inside(dir,manifest));
  var scopes=new HashSet<string>();int version=Convert.ToInt32(m["manifest_version"]);
  if(version!=2&&version!=3)return false;
  foreach(Dictionary<string,object> cs in (System.Collections.IEnumerable)m["content_scripts"]){
   foreach(string k in new[]{"js","css"})if(cs.ContainsKey(k))foreach(var f in Strings(cs[k]))if(!File.Exists(Inside(path,f)))throw new IOException("扩展缺少 "+f+"，可改选发布包");
   foreach(var s in Strings(cs["matches"]))scopes.Add(s);
  }
  if(scopes.Count==0)return false;
  p.access=string.Join("  ",scopes).Substring(0,Math.Min(string.Join("  ",scopes).Length,1600));
  p.home=scopes.Any(x=>x.Contains("chaoxing.com"))?"https://i.chaoxing.com/":scopes.Any(x=>x.Contains("sflep.com"))?"https://welearn.sflep.com/":"";
  if(version==2){
   var next=new Dictionary<string,object>();
   foreach(string key in new[]{"name","version","description","content_scripts","icons","default_locale"})if(m.ContainsKey(key))next[key]=m[key];
   next["manifest_version"]=3;next["permissions"]=new[]{"storage"};
   File.Copy(Inside(dir,manifest),Inside(dir,manifest)+".original");
   File.WriteAllText(Inside(dir,manifest),j.Serialize(next),new UTF8Encoding(false));
   p.hint="旧扩展已生成 V3 内容脚本版。后台、通知、设置页和依赖后台的功能未移植。";
  }else p.hint="独立扩展窗口，需核对站点与权限。";
  p.kind=version==2?"MV2 内容脚本迁移":"Manifest V3";
  p.entries.Add(manifest);return true;
 }
 static void Inspect(Project p,string dir){
  var all=p.files.OrderBy(x=>x.Split('\\').Length).ThenBy(x=>x.Length).ToList();
  Func<string,string> find=n=>all.FirstOrDefault(x=>Is(Short(x),n));
  p.readme=all.FirstOrDefault(x=>Regex.IsMatch(Short(x),@"(?i)^readme(\.md|\.txt|\.rst)?$"));
  p.config=all.FirstOrDefault(x=>!x.StartsWith(".github\\",StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(Short(x),@"(?i)^(default_template\.conf|config(_template)?\.(json|ini|ya?ml)|application\.(properties|ya?ml)|\.env\.example|settings\.json)$"));
  p.requires=find("requirements.txt");
  p.root="";
  foreach(var m in all.Where(x=>Is(Short(x),"manifest.json")).Take(8)){
   try{if(Extension(p,dir,m))return;}catch(Exception e){p.hint=e.Message;break;}
  }
  var scripts=all.Where(x=>x.EndsWith(".user.js",StringComparison.OrdinalIgnoreCase)).ToList();
  if(scripts.Count>0){
   string file=scripts[0],text=Small(dir,file);
   var matches=Regex.Matches(text,@"(?m)^\s*//\s*@match\s+(\S+)").Cast<Match>().Select(x=>x.Groups[1].Value).ToArray();
   if(matches.Length>0&&!Regex.IsMatch(text,@"(?m)^\s*//\s*@(require|resource|connect|grant\s+(?!none\b))")){
    string dest="studio-"+Guid.NewGuid().ToString("N")+"\\manifest.json";var d=Path.GetDirectoryName(Inside(dir,dest));Directory.CreateDirectory(d);
    File.Copy(Inside(dir,file),Path.Combine(d,"user.js"));
    File.WriteAllText(Inside(dir,dest),Json().Serialize(new{manifest_version=3,name=Short(file),version="1.0",content_scripts=new[]{new{matches,js=new[]{"user.js"}}}}));
    if(Extension(p,dir,dest)){p.kind="用户脚本";return;}
   }
   p.hint="脚本需要 GM 权限或外部依赖，请用脚本管理器导入。";
  }
  var order=new[]{"main.py","app.py","run.py","start.py","pandalearning.py","AutoSign.py","__main__.py","index.html","server.js","index.js","app.js"};
  var candidates=all.Where(x=>!x.Split('\\').Any(y=>new[]{"node_modules",".git",".venv","__pycache__","vendor"}.Contains(y))&&
   (new[]{".exe",".jar",".ipynb"}.Contains(Ext(x))||order.Any(y=>Is(y,Short(x)))||Is(Short(x),"pom.xml")||Is(Short(x),"package.json")||Regex.IsMatch(Short(x),@"(?i)^(docker-)?compose\.ya?ml$")||x.IndexOf('\\')<0&&new[]{".py",".html",".htm",".js",".mjs",".cjs",".md"}.Contains(Ext(x)))).ToList();
  Func<string,int> score=x=>{
   string n=Short(x).ToLowerInvariant();
   if(n=="pandalearning.py"||n=="autosign.py")return 0;
   if(n=="main.py"||n=="pom.xml"||n=="package.json"&&!x.Contains("\\"))return 1;
   if(Ext(n)==".exe"||Ext(n)==".jar")return 2;
   if(n=="app.py"||n=="run.py"||n=="start.py"||n=="__main__.py")return 3;
   if(Ext(n)==".md")return 90;
   return x.Contains("\\")?8:5;
  };
  p.entries=candidates.OrderBy(score).Take(90).ToList();
  if(!p.entries.Any(x=>Ext(x)==".py"))p.entries.AddRange(all.Where(x=>Ext(x)==".py"&&Short(x)!="__init__.py").Take(8));
  if(p.entries.Count==0&&p.readme!=null)p.entries.Add(p.readme);
  if(p.hint!=null&&p.hint.StartsWith("扩展缺少")){p.kind="扩展缺少资源";p.entries.Clear();return;}
  string first=p.entries.FirstOrDefault()??"",type=Ext(first);
  p.kind=type==".py"?"Python":type==".exe"?"Windows 应用":type==".jar"?"Java JAR":Is(Short(first),"pom.xml")?"Java · Maven":Is(Short(first),"package.json")||new[]{".js",".mjs",".cjs"}.Contains(type)?"Node.js":type==".ipynb"?"Jupyter":type==".html"||type==".htm"?"HTML":type==".yaml"||type==".yml"?"Docker Compose":p.readme!=null?"资料与源码":"项目文件";
  if(p.hint==null)p.hint=p.kind=="Java · Maven"?"需要 JDK、Maven。启动服务前检查数据库与应用配置。":p.kind=="Python"?"可创建独立虚拟环境。依赖安装与启动需信任该项目。":p.entries.Count==0?"未识别启动入口，已保留全部文件。":"选择入口后打开，按项目说明完成配置。";
 }
 static string Page(string url,CancellationToken ct,out string final){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create(url);req.UserAgent="SuperStar-Studio/1.2";req.Timeout=17000;req.ReadWriteTimeout=16000;
  using(ct.Register(req.Abort))using(var r=(HttpWebResponse)req.GetResponse())using(var sr=new StreamReader(r.GetResponseStream())){
   if(r.ResponseUri.Host!="github.com"||r.ResponseUri.Scheme!="https")throw new IOException("GitHub 地址无效");
   final=r.ResponseUri.AbsoluteUri;var buf=new char[4*MB];int n=sr.ReadBlock(buf,0,buf.Length);return new string(buf,0,n);
  }
 }
 public static string[] Releases(string repo,CancellationToken ct){
  if(!Repo(repo))throw new IOException("仓库名无效");
  string url;Page("https://github.com/"+repo+"/releases/latest",ct,out url);
  if(!url.Contains("/releases/tag/"))throw new IOException("未找到最新发布，仍可下载源码");
  string html=Page(url.Replace("/releases/tag/","/releases/expanded_assets/"),ct,out url);
  return Regex.Matches(html,"href=\"([^\"]+/releases/download/[^\"]+)\"").Cast<Match>().Select(m=>m.Groups[1].Value).Where(x=>x.StartsWith("/"+repo+"/",StringComparison.OrdinalIgnoreCase)&&new[]{".exe",".jar",".zip",".crx",".py",".js",".html",".ipynb"}.Contains(Ext(x))).Distinct().Take(50).Select(x=>"https://github.com"+x).ToArray();
 }
 static void Tutorial(Project p,string dir,Action<string> log,CancellationToken ct){
  string raw="https://raw.githubusercontent.com/xiaotudui/pytorch-tutorial/master/";
  Download(raw+"README.md",Path.Combine(dir,"README.md"),x=>{},ct);p.files.Add("README.md");
  string final;string page=Page("https://github.com/xiaotudui/pytorch-tutorial/tree/master/src",ct,out final);
  var names=Regex.Matches(page,"\"path\":\"src/([a-zA-Z0-9_.-]+\\.py)\"").Cast<Match>().Select(m=>m.Groups[1].Value).Distinct().Take(80).ToArray();
  if(names.Length==0)throw new IOException("无法读取教程目录，可下载完整仓库");
  Directory.CreateDirectory(Path.Combine(dir,"src"));int done=0;
  Parallel.ForEach(names,new ParallelOptions{MaxDegreeOfParallelism=4,CancellationToken=ct},name=>{
   Download(raw+"src/"+name,Inside(dir,"src\\"+name),x=>{},ct);
   log("下载示例 "+Interlocked.Increment(ref done)+" / "+names.Length);
  });
  p.files.AddRange(names.Select(n=>"src\\"+n));Inspect(p,dir);
  p.entries=new[]{"README.md"}.Concat(names.Select(n=>"src\\"+n)).ToList();p.kind="PyTorch 教程";
  p.hint="已收录说明和 "+names.Length+" 个 Python 示例，不含权重、数据集和 PyTorch 环境。";
 }
 public static Project Import(string source,string local,string store,Action<string> log,CancellationToken ct){
  var p=new Project{id=Guid.NewGuid().ToString("N"),source=source,name=local!=null?Short(local):source};
  string root=Path.Combine(store,p.id),dir=Path.Combine(root,"files");
  Directory.CreateDirectory(dir);
  string temp=Path.Combine(root,"input.tmp");
  try{
   if(local==null&&Is(source,"xiaotudui/pytorch-tutorial")){
    log("读取教程目录");Tutorial(p,dir,log,ct);p.files.Clear();File.WriteAllText(Path.Combine(root,"project.json"),Json().Serialize(p));return p;
   }
   string name="source.zip";string url="";
   if(local!=null){name=Short(local);File.Copy(local,temp);}
   else{
    if(Repo(source)){
     url="https://codeload.github.com/"+source+"/zip/HEAD";
     if(Is(source,"lifegpc/fuckchaoxing")){name="chaoxingxxt.crx";url="https://github.com/lifegpc/fuckchaoxing/releases/download/v1.1.6/"+name;}
    }else{
     Uri u;
     if(!Uri.TryCreate(source,UriKind.Absolute,out u)||u.Scheme!="https"||u.UserInfo!=""||!u.IsDefaultPort||!(u.Host=="github.com"&&u.AbsolutePath.Contains("/releases/download/")||u.Host=="raw.githubusercontent.com"))throw new IOException("请提供仓库名、GitHub 发布文件或 Raw 链接");
     name=Short(Uri.UnescapeDataString(u.AbsolutePath));url=source;p.name=name;
    }
    log("正在连接 GitHub");Download(url,temp,log,ct);
   }
   ct.ThrowIfCancellationRequested();log("校验文件与目录");p.hash=Sum(temp);
   if(Is(source,"lifegpc/fuckchaoxing")&&p.hash!="AB66C10604E82CC466D06F6F51BD4F6340287C8EEE2CE1C627F6C5F08FE0338B")throw new IOException("发布包已变化，需重新核对");
   if(Ext(name)==".zip"||Ext(name)==".crx")Unpack(p,temp,dir,ct);
   else{
    if(!new[]{".exe",".jar",".py",".js",".html",".htm",".ipynb",".md",".mjs",".cjs"}.Contains(Ext(name)))throw new IOException("此单文件格式不能打开，请选择 ZIP 或源码入口");
    File.Copy(temp,Inside(dir,name));p.files.Add(name);
   }
   log("识别入口与依赖");Inspect(p,dir);
   if(Is(source,"TechXueXi/TechXueXi"))p.hint="已定位 SourcePackages 下的 Python 入口。请先检查浏览器驱动与账号配置。";
   if(Is(source,"LnYo-Cly/ChaoXingAutoSign"))p.hint="原项目依赖外部环境变量。请先阅读配置说明，Studio 不会传入平台账号。";
   if(Is(source,"bear-zd/ChaoXingReserveSeat"))p.hint="请先检查 config.json 与作者说明。需本人处理验证。";
   p.files.Clear();File.WriteAllText(Path.Combine(root,"project.json"),Json().Serialize(p));
   return p;
  }finally{if(File.Exists(temp))File.Delete(temp);if(!File.Exists(Path.Combine(root,"project.json"))&&Directory.Exists(root))Directory.Delete(root,true);}
 }
}
