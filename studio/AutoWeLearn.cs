using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Text;
public static partial class Projects {
 const string AutoFile="WeLearn.Helper.exe";
 const string AutoApi="https://api.github.com/repos/jhl337/Auto_WeLearn/releases/latest";
 const string AutoOrigin="https://github.com/jhl337/Auto_WeLearn/releases/download/";
 const string AutoHash="d35b6d260cc56b3a9ae406311cb8946ffb437caeaff89f4ba05c1e72672cc11b";
 static readonly string AutoRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SuperStar","Community","Auto_WeLearn");
 static Process autoProcess;
 static CancellationTokenSource autoJob;
 public sealed class AutoAsset {public string name,digest,browser_download_url;public long size;}
 public sealed class AutoRelease {public string tag_name;public AutoAsset[] assets;public bool draft,prerelease;}
 public sealed class AutoVersion {
  public string tag,sha;public long size;
  public bool Valid(){
   return tag!=null&&Regex.IsMatch(tag,@"\A[vV]?[0-9][a-zA-Z0-9._-]{0,60}\z")&&sha!=null&&Regex.IsMatch(sha,@"\A[0-9a-f]{64}\z")&&size>0&&size<=256*MB&&(!Is(tag,"v1.0b")||(sha==AutoHash&&size==32061859));
  }
 }
 static AutoVersion KnownAuto(){return new AutoVersion{tag="v1.0b",sha=AutoHash,size=32061859};}
 static AutoVersion ParseAuto(string raw){
  var release=Json().Deserialize<AutoRelease>(raw);
  if(release==null||release.draft||release.prerelease||release.assets==null)throw new IOException("未找到正式发行版");
  var a=release.assets.SingleOrDefault(x=>x.name==AutoFile);
  if(a==null||a.browser_download_url!=AutoOrigin+release.tag_name+"/"+AutoFile||a.digest==null||!a.digest.StartsWith("sha256:"))throw new IOException("上游文件名、地址或校验信息已变更，已阻止下载");
  var v=new AutoVersion{tag=release.tag_name,size=a.size,sha=a.digest.Substring(7)};
  if(!v.Valid())throw new IOException("版本、大小或 SHA-256 异常，已阻止下载");
  return v;
 }
 static HttpWebRequest AutoRequest(string url){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var r=(HttpWebRequest)WebRequest.Create(url);
  r.UserAgent="SuperStar-Studio/1.4.2";r.Timeout=url==AutoApi?12000:45000;r.ReadWriteTimeout=45000;
  r.AllowAutoRedirect=false;
  return r;
 }
 static AutoVersion GetAuto(CancellationToken ct){
  try{return AutoMetadata(ct);}
  catch(WebException e){
   if(e.Response!=null)e.Response.Dispose();
   ct.ThrowIfCancellationRequested();
   var req=AutoRequest("https://github.com/jhl337/Auto_WeLearn/releases/latest");
   req.Method="HEAD";req.Timeout=12000;
   using(ct.Register(req.Abort))
   using(var res=(HttpWebResponse)req.GetResponse()){
    if(res.Headers["Location"]=="https://github.com/jhl337/Auto_WeLearn/releases/tag/v1.0b")return KnownAuto();
    throw new IOException("发行页已变更，暂未取得新版本校验值。请稍后再检查更新");
   }
  }
 }
 static AutoVersion AutoMetadata(CancellationToken ct){
  var req=AutoRequest(AutoApi);
  using(ct.Register(req.Abort))
  using(var res=(HttpWebResponse)req.GetResponse())
  using(var reader=new StreamReader(res.GetResponseStream())){
   if(res.StatusCode!=HttpStatusCode.OK)throw new IOException("无法查询发行版");
   return ParseAuto(reader.ReadToEnd());
  }
 }
 static AutoVersion ReadAuto(string dir){
  try{
   var meta=Json().Deserialize<AutoVersion>(File.ReadAllText(Path.Combine(dir,"installed.json")));
   if(meta!=null&&meta.Valid()&&File.Exists(Path.Combine(dir,AutoFile)))return meta;
  }catch{}
  return null;
 }
 static bool AutoMatches(string path,AutoVersion v){
  return v!=null&&v.Valid()&&File.Exists(path)&&new FileInfo(path).Length==v.size&&Is(Sum(path),v.sha);
 }
 static void CommitAuto(string dir,string temp,AutoVersion v,CancellationToken ct){
  if(!AutoMatches(temp,v))throw new IOException("SHA-256 或大小不匹配，已丢弃下载文件");
  ct.ThrowIfCancellationRequested();
  var file=Path.Combine(dir,AutoFile);var meta=Path.Combine(dir,"installed.json");
  var info=temp+".json";var backup=temp+".old";
  try{
   File.WriteAllText(info,Json().Serialize(v));
   if(File.Exists(file))File.Replace(temp,file,backup);else File.Move(temp,file);
   try{if(File.Exists(meta))File.Replace(info,meta,null);else File.Move(info,meta);}
   catch{if(File.Exists(backup))File.Replace(backup,file,null);else File.Delete(file);throw;}
   if(File.Exists(backup))File.Delete(backup);
  }finally{if(File.Exists(info))File.Delete(info);}
 }
 static void FetchAuto(string dir,AutoVersion v,Action<long> progress,CancellationToken ct){
  if(!v.Valid())throw new IOException("无效版本");
  Directory.CreateDirectory(dir);
  var temp=Path.Combine(dir,v.sha+".part");
  try{
   for(int attempt=1;attempt<=3;attempt++){
    ct.ThrowIfCancellationRequested();
    try{
     if(!File.Exists(temp)||new FileInfo(temp).Length<v.size)
      AutoTransfer(temp,v,progress,ct);
     if(new FileInfo(temp).Length<v.size)throw new EndOfStreamException("下载中断，请重试续传");
     break;
    }catch(Exception e){
     ct.ThrowIfCancellationRequested();
     if(attempt==3||!(e is WebException||e is IOException))throw;
     if(e is WebException&&((WebException)e).Response!=null)((WebException)e).Response.Dispose();
     ct.WaitHandle.WaitOne(800*attempt);
    }
   }
   try{CommitAuto(dir,temp,v,ct);}
   catch{if(File.Exists(temp))File.Delete(temp);throw;}
  }finally{if(ct.IsCancellationRequested&&File.Exists(temp))File.Delete(temp);}
 }
 static void AutoTransfer(string temp,AutoVersion v,Action<long> progress,CancellationToken ct){
   long offset=File.Exists(temp)?new FileInfo(temp).Length:0;
   var url=new Uri(AutoOrigin+v.tag+"/"+AutoFile);
   for(int hop=0;hop<5;hop++){
    ct.ThrowIfCancellationRequested();
    if(url.Scheme!="https"||!url.IsDefaultPort||url.UserInfo!=""||!(url.Host=="github.com"||url.Host=="release-assets.githubusercontent.com"||url.Host=="objects.githubusercontent.com"))throw new IOException("下载来源不在 GitHub 发行服务中");
    var req=AutoRequest(url.AbsoluteUri);
    if(offset>0)req.AddRange(offset);
    using(ct.Register(req.Abort))
    using(var res=(HttpWebResponse)req.GetResponse()){
     if((int)res.StatusCode>=300&&(int)res.StatusCode<400){url=new Uri(url,res.Headers["Location"]);continue;}
     if(res.StatusCode==HttpStatusCode.OK)offset=0;
     else if(res.StatusCode!=HttpStatusCode.PartialContent||res.Headers["Content-Range"]!="bytes "+offset+"-"+(v.size-1)+"/"+v.size)throw new IOException("续传响应范围不匹配");
     if(res.ContentLength>=0&&res.ContentLength!=v.size-offset)throw new IOException("下载文件长度异常");
     long received=offset,windowStart=offset;var watch=Stopwatch.StartNew();var watchSlow=Stopwatch.StartNew();progress(offset);
     using(var src=res.GetResponseStream())using(var dest=new FileStream(temp,offset>0?FileMode.Append:FileMode.Create,FileAccess.Write,FileShare.None)){
      var buf=new byte[65536];int n;
      while((n=src.Read(buf,0,buf.Length))>0){
       ct.ThrowIfCancellationRequested();received+=n;
       if(received>v.size)throw new IOException("超出上游声明的文件大小");
       dest.Write(buf,0,n);
       if(watch.ElapsedMilliseconds>160||received==v.size){progress(received);watch.Restart();}
       if(received==v.size)break;
       if(watchSlow.ElapsedMilliseconds>30000){
        if(received-windowStart<128*1024)throw new IOException("网络过慢，请稍后重试续传");
        windowStart=received;watchSlow.Restart();
       }
      }
     }
     return;
    }
   }
   throw new IOException("GitHub 重定向次数过多");
 }
 static bool AutoRunning(){return autoProcess!=null&&!autoProcess.HasExited;}
 static string BundledAuto{get{return Path.Combine(AppDir,"plugins","Auto_WeLearn",AutoFile);}}
 static AutoVersion LocalAuto(string dir,string bundle,out string path){
  var installed=ReadAuto(dir);
  path=Path.Combine(dir,AutoFile);
  if(AutoMatches(path,installed))return installed;
  var builtin=KnownAuto();
  path=bundle;
  return AutoMatches(path,builtin)?builtin:null;
 }
 static AutoVersion autoLocal;
 static Process LaunchAuto(string path,AutoVersion target,CancellationToken ct){
  using(var hold=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
   if(!AutoMatches(path,target))throw new IOException("启动前文件校验失败");
   ct.ThrowIfCancellationRequested();
   return Process.Start(new ProcessStartInfo(path){WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=false,CreateNoWindow=true});
  }
 }
 static void AutoState(string text,bool busy,AutoVersion remote=null,long received=-1){
  Notify("autowe",new{text,busy,running=AutoRunning(),local=autoLocal,remote,received});
 }
 static async void AutoCommand(string action){
  if(action=="cancel"){if(autoJob!=null)autoJob.Cancel();return;}
  if(action=="source"){Process.Start(new ProcessStartInfo("https://github.com/jhl337/Auto_WeLearn/releases"){UseShellExecute=true});return;}
  if(autoJob!=null||!(action=="local"||action=="check"||action=="run"||action=="update"))return;
  var job=autoJob=new CancellationTokenSource();var ct=job.Token;
  AutoVersion remote=null;
  try{
   if(AutoRunning()){AutoState("程序正在运行，请在独立窗口中操作",false);return;}
   var dir=AutoRoot;string path=null;
   var local=autoLocal=await Task.Run(()=>LocalAuto(dir,BundledAuto,out path));
   ct.ThrowIfCancellationRequested();
   if(action=="local"){
    AutoState(local==null?"内置文件缺失或校验失败，请在线修复":"已就绪 · SHA-256 校验通过",false);return;
   }
   if(action=="check"||action=="update"){
    AutoState("正在检查 GitHub 正式发行版",true);
    try{remote=await Task.Run(()=>GetAuto(ct));}
    catch(WebException){
     ct.ThrowIfCancellationRequested();
     if(action=="check"||local!=null)throw;
     remote=KnownAuto();
    }
    ct.ThrowIfCancellationRequested();
   }
   if(action=="check"){
    AutoState(local==null?"内置文件校验失败，请在线修复":local.sha==remote.sha?"已是最新版本 · 校验通过":"发现新版本，可更新后启动",false,remote);
    return;
   }
   Directory.CreateDirectory(dir);
   using(var guard=new FileStream(Path.Combine(dir,"install.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
    var target=action=="update"?remote:local;
    if(target==null)throw new IOException("没有通过校验的本地文件，请选择在线修复");
    AutoState("正在核对文件大小和 SHA-256",true,target);
    if(action=="update"&&(local==null||local.sha!=target.sha)){
     path=Path.Combine(dir,AutoFile);
     AutoState("连接 GitHub 下载服务",true,target,0);
     await Task.Run(()=>FetchAuto(dir,target,n=>Notify("autobytes",new{received=n,total=target.size}),ct));
     autoLocal=target;
    }
    ct.ThrowIfCancellationRequested();
    autoProcess=LaunchAuto(path,target,ct);
    var p=autoProcess;
    AutoState("校验通过 · 已启动独立窗口",false,target);
    await Task.Run(()=>p.WaitForExit());
    autoProcess=null;
    AutoState("程序已退出 · 退出码 "+p.ExitCode,false,target);p.Dispose();
   }
  }catch(Exception e){
   AutoState(ct.IsCancellationRequested?"已取消，未完成的下载已清理":e is WebException?"无法连接 GitHub，请检查网络或稍后重试":e.Message,false,remote);
  }finally{autoJob=null;job.Dispose();}
 }
}
