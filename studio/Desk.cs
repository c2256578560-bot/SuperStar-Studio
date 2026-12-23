using System;
using System.IO;
using System.Net;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using Dict=System.Collections.Generic.Dictionary<string,object>;
public static partial class Projects{
 static readonly Dictionary<string,int> ports=new Dictionary<string,int>();
 static readonly Dictionary<string,Dict> accounts=new Dictionary<string,Dict>();
 static readonly Dictionary<string,Form> pages=new Dictionary<string,Form>();
 static void Signal(string id,string text){Notify("desk",new{id,data=new{text}});}
 static async Task DeskPipe(string id,StreamReader pipe,bool java){
  string line;
  while((line=await pipe.ReadLineAsync())!=null){
   if(java){
    if(line.Contains("Started SuperAutoApplication")||Regex.IsMatch(line,@"Started \w+Application in "))Notify("desk",new{id,data=new{text="本机服务已就绪，请登录",ready=true}});
    else if(line.Contains("Start completed"))Signal(id,"已连接本机临时数据库");
    else if(line.Contains("Tomcat initialized"))Signal(id,"正在初始化本机服务");
    else if(line.Contains("APPLICATION FAILED")||line.Contains(" ERROR "))Signal(id,"服务报告异常，请检查端口、依赖或平台响应");
   }else if(line.StartsWith("@desk ")){
    try{Notify("desk",new{id,data=Json().Deserialize<Dict>(line.Substring(6))});}catch{Signal(id,"无法读取项目反馈");}
   }else if(registry.ContainsKey(id)&&Special(registry[id],"xiaotudui/pytorch-tutorial"))Notify("output",new{id,text=line+"\n"});
  }
 }
 static Dict PostLocal(int port,int pid,bool start,string body){
  using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"netstat.exe"),"-ano -p TCP"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){
   if(!Regex.IsMatch(p.StandardOutput.ReadToEnd(),@"(?m)^\s*TCP\s+127\.0\.0\.1:"+port+@"\s+0\.0\.0\.0:0\s+\S+\s+"+pid+@"\s*$"))throw new IOException();
  }
  var req=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:"+port+"/chaoxing"+(start?"":"/course"));
  req.Proxy=null;req.AllowAutoRedirect=false;req.Method="POST";req.Timeout=req.ReadWriteTimeout=45000;
  req.ContentType="application/json;charset=utf-8";
  var b=Encoding.UTF8.GetBytes(body);req.ContentLength=b.Length;
  using(var stream=req.GetRequestStream())stream.Write(b,0,b.Length);
  using(var res=req.GetResponse())using(var r=new StreamReader(res.GetResponseStream()))return Json().Deserialize<Dict>(r.ReadToEnd());
 }
 static async Task JavaAction(string id,string cmd,string args){
  Process proc;
  if(!active.TryGetValue(id,out proc)||!ports.ContainsKey(id))return;
  int port=ports[id],pid=proc.Id;bool start=cmd=="javaStart";
  try{
   Dict user=start?accounts[id]:Json().Deserialize<Dict>(args);
   var account=user["user"];var password=user["password"];string body;
   if(start){
    var course=(Dict)((object[])user["list"])[int.Parse(args)];
    body=Json().Serialize(new{loginAccount=account,password,courseName=course["title"],courseId=course["courseId"]});
   }else body=Json().Serialize(new{account,password});
   Signal(id,start?"正在提交课程任务":"正在获取课程列表");
   var result=await Task.Run(()=>PostLocal(port,pid,start,body));
   if(!active.ContainsKey(id)||active[id]!=proc)return;
   if(result["code"].ToString()!="200")throw new IOException();
   if(start){
    accounts.Remove(id);Notify("desk",new{id,data=new{text="服务已接受任务，平台完成度请在官网核对",accepted=true}});
   }else{
    var items=((System.Collections.IEnumerable)result["data"]).Cast<object>().ToArray();
    if(items.Length==0)throw new IOException();
    user["list"]=items;accounts[id]=user;
    Notify("desk",new{id,data=new{text="已登录，请选择课程",courses=items.Cast<Dict>().Select(x=>x["title"]).ToArray()}});
   }
  }catch{Notify("desk",new{id,data=new{text=start?"未确认任务结果，请先在官网核对，避免重复操作":"未取得课程，请检查账号、服务和网络",error=true}});}
 }
 static dynamic Browser(Form win){return win.GetType().GetField("web",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(win);}
 static void OpenActivity(string id,string pair){
  if(!Regex.IsMatch(pair,@"^\d{1,20},\d{1,20}$"))return;
  var parts=pair.Split(',');
  Browser(pages[id]).CoreWebView2.Navigate("https://mobilelearn.chaoxing.com/widget/pcpick/stu/index?courseId="+parts[0]+"&jclassId="+parts[1]);
  pages[id].Activate();
 }
 static void DeskPage(Project p,string page,string zoom){
  bool sign=Special(p,"LnYo-Cly/ChaoXingAutoSign");
  if(!sign&&!Special(p,"lifegpc/fuckchaoxing"))return;
  string id=p.id,url=page=="courses"?"https://mooc1-2.chaoxing.com/visit/courses":"https://i.chaoxing.com/";
  var t=hub.GetType().Assembly.GetType("StudyWindow");
  var win=(Form)Activator.CreateInstance(t,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{new[]{p.name,url,sign?"":Path.GetDirectoryName(Inside(Dir(p),"manifest.json")),sign?"":p.access??""},id},null);
  var timer=new Timer{Interval=1500};string last=null;bool busy=false;
  double scale=Math.Max(75,Math.Min(150,int.Parse(zoom)))/100.0;
  timer.Tick+=async(s,e)=>{
   if(busy)return;
   busy=true;
   try{
    dynamic web=Browser(win);
    if(web==null||web.CoreWebView2==null)return;
    web.ZoomFactor=scale;
    var u=new Uri((string)web.CoreWebView2.Source);
    if(u.Scheme!="https"||!u.Host.EndsWith(".chaoxing.com"))return;
    string status=u.Host.StartsWith("passport")?"等待官网登录":u.Host=="mobilelearn.chaoxing.com"?"活动页面 · 请在官网确认":"已打开 "+u.Host;
    string data="[]";
    if(sign&&u.Host=="mooc1-2.chaoxing.com"){
     data=await web.ExecuteScriptAsync(@"Array.from(document.querySelectorAll('li.courseItem')).map(x=>{let a=x.querySelector('a[href]'),q=new URL(a?.href||location.href).searchParams;return [x.querySelector('h3')?.innerText||'课程',(q.get('courseid')||x.querySelector('[name=courseId]')?.value)+','+(q.get('clazzid')||x.querySelector('[name=classId]')?.value)]}).filter(x=>/^\d+,\d+$/.test(x[1])).slice(0,200)");
    }
    if(sign&&u.Host=="mobilelearn.chaoxing.com"){
     string count=await web.ExecuteScriptAsync("document.evaluate('count(/html/body/div[2]/div[2]/div/div/div/@onclick)',document,null,1,null).numberValue");
     status+=" · 检出活动 "+count+" 项";
    }
    if(!sign&&(bool)t.GetField("loaded").GetValue(win))status+=" · 扩展已加载";
    if(last!=status+data&&!win.IsDisposed){
     last=status+data;
     Notify("desk",new{id,data=new{text=status,links=Json().DeserializeObject(data)}});
    }
   }catch{}finally{busy=false;}
  };
  win.FormClosed+=(s,e)=>{timer.Dispose();pages.Remove(id);Notify("live",new{id,pid=0,text="官网窗口已关闭"});};
  win.Show(hub);pages[id]=win;timer.Start();Notify("live",new{id,pid=-1,text="正在打开内置官网窗口"});
 }
}
