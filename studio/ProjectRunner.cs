using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text;
using System.Runtime.InteropServices;
public static partial class Projects{
 static readonly Dictionary<string,Process> active=new Dictionary<string,Process>();
 static async Task ReadPipe(string id,StreamReader r){
  char[] chars=new char[1800];int n;
  while((n=await r.ReadAsync(chars,0,chars.Length))>0)Notify("output",new{id,text=new string(chars,0,n)});
 }
 static async void ManagedRun(Project p,string entry,string options=null){
  var id=p.id;string file=Inside(Dir(p),entry),dir=Path.GetDirectoryName(file);
  try{
   string exe=Venv(p),args="";
   if(Is(Short(file),"pom.xml")){
    exe=Tool("java.exe");
    if(Special(p,"Dainoar/SuperAutoStudy")){
     args=File.ReadAllText(Path.Combine(AppDir,"studio-java.args")).Trim();
     if(options!=null){
      int port=int.Parse(Json().Deserialize<Dictionary<string,string>>(options)["port"]);
      if(port<1024||port>65535)throw new IOException("端口范围 1024–65535");
      ports[id]=port;
      args=args.Replace("--server.port=18367","--server.port="+port);
     }
    }
    else{
     var jar=Directory.GetFiles(Path.Combine(dir,"target"),"*.jar").FirstOrDefault(f=>!f.Contains("-sources")&&!f.Contains("-javadoc"));
     if(jar==null)throw new IOException("未找到可运行的 JAR");
     args="-jar "+Quote(jar);
    }
   }else if(Ext(file)==".ipynb")args="-m notebook "+Quote(file);
   else if(Ext(file)==".jar"){exe=Tool("java.exe");args="-jar "+Quote(file);}
   else if(Is(Short(file),"package.json")){
    var pack=Json().Deserialize<Dictionary<string,object>>(Small(Dir(p),entry));
    if(!pack.ContainsKey("scripts"))throw new IOException("项目未定义启动脚本");
    var dict=(Dictionary<string,object>)pack["scripts"];
    var name=new[]{"start","dev","serve"}.FirstOrDefault(dict.ContainsKey);
    if(name==null)throw new IOException("请选择 JS 入口文件");
    exe=Tool("node.exe");args=Npm(exe)+" run "+name;
   }else if(Ext(file)==".py"){
    string mode=Special(p,"lispringing/SuperStar")?"study":Special(p,"LnYo-Cly/ChaoXingAutoSign")?"sign":Special(p,"bear-zd/ChaoXingReserveSeat")?"seat":"simple";
    args="-I -u -X utf8 "+Quote(Path.Combine(AppDir,"studio_console.py"))+" "+mode+" "+Quote(file);
    if(options!=null){
     if(Special(p,"TechXueXi/TechXueXi"))mode="tech";
     if(Special(p,"xiaotudui/pytorch-tutorial"))mode="torch";
     args="-I -u -X utf8 "+Quote(Path.Combine(AppDir,"studio_desk.py"))+" "+mode+" "+Quote(file);
    }
   }else{exe=Tool("node.exe");args=Quote(file);}
   var info=new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=dir,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   info.EnvironmentVariables["PATH"]=Path.GetDirectoryName(exe)+";"+info.EnvironmentVariables["PATH"];
   info.EnvironmentVariables["PYTHONUTF8"]="1";
   using(var proc=new Process{StartInfo=info}){
    proc.Start();active[id]=proc;
    Notify("live",new{id,pid=proc.Id,text="已启动 · "+entry});
    try{
     var stdout=options==null?ReadPipe(id,proc.StandardOutput):DeskPipe(id,proc.StandardOutput,ports.ContainsKey(id));
     var stderr=options==null?ReadPipe(id,proc.StandardError):DeskPipe(id,proc.StandardError,ports.ContainsKey(id));
     if(options!=null&&!ports.ContainsKey(id))ControlRun("input",id,new[]{"","","",options});
     options=null;
     await Task.Run(()=>proc.WaitForExit());await Task.WhenAll(stdout,stderr);
     Notify("live",new{id,pid=0,text="进程已结束 · 退出码 "+proc.ExitCode});
    }finally{active.Remove(id);ports.Remove(id);accounts.Remove(id);}
   }
  }catch(Exception e){Notify("live",new{id,pid=0,text="启动失败 · "+e.GetBaseException().Message});}
 }
 static void ControlRun(string cmd,string id,string[] a){
  Process proc;if(!active.TryGetValue(id,out proc)||proc.HasExited)return;
  if(cmd=="input"){
   byte[] bytes=Encoding.UTF8.GetBytes(a[3]+"\n");
   proc.StandardInput.BaseStream.Write(bytes,0,bytes.Length);proc.StandardInput.BaseStream.Flush();
  }else{
   var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"taskkill.exe"),"/PID "+proc.Id+" /T /F"){UseShellExecute=false,CreateNoWindow=true};
   Process.Start(psi).Dispose();
  }
 }
 static void EnvironmentSetup(string name,Action<string> log,CancellationToken ct){
  if(name=="java"){Need("java.exe",log,ct);Need("mvn.cmd",log,ct);}
  else if(name=="node")Need("node.exe",log,ct);
  else if(name=="python"){var uv=Need("uv.exe",log,ct);Step(uv,"python install 3.12",RuntimeDir(),log,ct);}
  else if(name=="docker"||name=="chrome"){
   var winget=Tool("winget.exe");
   if(winget==null)throw new IOException("请在 Microsoft Store 中安装应用安装程序");
   Step(winget,"install -e --source winget --id "+(name=="docker"?"Docker.DockerDesktop":"Google.Chrome")+" --interactive",RuntimeDir(),log,ct);
  }
 }
}
