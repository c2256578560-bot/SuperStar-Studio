using System;
using System.Net;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using System.Security.Cryptography;

public static class ModelStore {
 public const long Size=1117320736;
 const string Hash="6A1A2EB6D15622BF3C96857206351BA97E1AF16C30D7A74EE38970E434E9407E";
 const string Name="qwen25-1.5b-6a1a2eb6.gguf";
 const string FileName="qwen2.5-1.5b-instruct-q4_k_m.gguf";
 static readonly string[] Urls={
  "https://modelscope.cn/models/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/master/"+FileName,
  "https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/main/"+FileName};
 static string ready;
 static bool Valid(string path) {
  if(!File.Exists(path)||new FileInfo(path).Length!=Size)return false;
  using(var f=File.OpenRead(path))using(var sha=SHA256.Create())
   return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")==Hash;
 }
 static long Bytes(string path){return File.Exists(path)?new FileInfo(path).Length:0;}
 static void Transfer(string url,string part,CancellationToken ct,Action<string,long> report){
  long n=Bytes(part);
  if(n>Size){File.Delete(part);n=0;}
  if(n==Size)return;
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.Timeout=20000;req.ReadWriteTimeout=30000;req.UserAgent="SuperStar-Studio/1.0";req.AllowAutoRedirect=true;
  if(n>0)req.AddRange(n);
  string src=url.Contains("modelscope")?"ModelScope":"Hugging Face";
  report("连接 "+src,n);
  using(ct.Register(req.Abort))
  using(var res=(HttpWebResponse)req.GetResponse()){
   if(res.ResponseUri.Scheme!="https")throw new IOException("下载地址不安全");
   if(res.StatusCode==HttpStatusCode.OK)n=0;
   else if(res.StatusCode!=HttpStatusCode.PartialContent||res.Headers["Content-Range"]!="bytes "+n+"-"+(Size-1)+"/"+Size)throw new IOException("分段响应异常");
   if(res.ContentLength>=0 && res.ContentLength!=Size-n)throw new IOException("文件大小不符");
   using(var stream=res.GetResponseStream())
   using(var dst=new FileStream(part,n>0?FileMode.Append:FileMode.Create,FileAccess.Write,FileShare.Read)){
    byte[] b=new byte[131072];int r;long last=0;
    while((r=stream.Read(b,0,b.Length))>0){
     ct.ThrowIfCancellationRequested();n+=r;
     if(n>Size)throw new InvalidDataException();
     dst.Write(b,0,r);
     long now=DateTime.UtcNow.Ticks;
     if(now-last>2000000){report("正在下载 · "+src,n);last=now;}
    }
    if(n!=Size)throw new EndOfStreamException();
   }
  }
 }
 public static string Fetch(string dir,CancellationToken ct,Action<string,long> report){
  Directory.CreateDirectory(dir);ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  string path=Path.Combine(dir,Name),part=path+".partial";
  using(var guard=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,1,FileOptions.DeleteOnClose)){
   if(Valid(path))return path;
   Exception last=null;
   for(int i=0;i<4;i++){
    ct.ThrowIfCancellationRequested();
    try{
     Transfer(Urls[i%2],part,ct,report);
     report("正在校验 SHA-256",Size);
     if(!Valid(part)){File.Delete(part);throw new InvalidDataException("文件校验失败");}
     ct.ThrowIfCancellationRequested();
     if(File.Exists(path))File.Replace(part,path,null);else File.Move(part,path);
     return path;
    }catch(Exception e){
     ct.ThrowIfCancellationRequested();last=e;
     if(i<3)report("正在切换下载源",Bytes(part));
    }
   }
   throw new IOException("请检查网络和磁盘空间，或关闭其他下载窗口。",last);
  }
 }
 public static string Get(string dir){
  string path=Path.Combine(dir,Name);
  if(ready==path&&Bytes(path)==Size)return ready;
  if(Valid(path))return ready=path;
  using(var dialog=new Form()){
   dialog.Text="SuperStar Studio · 首次使用";dialog.ClientSize=new Size(480,218);
   dialog.StartPosition=FormStartPosition.CenterScreen;dialog.FormBorderStyle=FormBorderStyle.FixedDialog;
   dialog.MaximizeBox=false;dialog.Font=new Font("Microsoft YaHei UI",10);dialog.BackColor=Color.FromArgb(17,26,48);dialog.ForeColor=Color.White;
   var title=new Label{Text="正在准备本地答题模型",Location=new Point(22,18),AutoSize=true,Font=new Font(dialog.Font.FontFamily,14,FontStyle.Bold)};
   var note=new Label{Text="Qwen 2.5 · 1.12 GB　仅首次下载，之后可离线使用。",Location=new Point(22,61),AutoSize=true};
   var bar=new ProgressBar{Location=new Point(24,99),Size=new Size(430,12),Maximum=1000};
   var detail=new Label{Text="正在检查缓存…",Location=new Point(22,123),Size=new Size(440,32)};
   var cancel=new Button{Text="稍后下载",Location=new Point(342,163),Size=new Size(112,36),ForeColor=Color.Black,BackColor=Color.White};
   dialog.Controls.AddRange(new Control[]{title,note,bar,detail,cancel});
   bool busy=true;
   using(var cts=new CancellationTokenSource()){
    cancel.Click+=(s,e)=>dialog.Close();
    dialog.FormClosing+=(s,e)=>{if(busy){e.Cancel=true;cancel.Enabled=false;detail.Text="正在保存下载进度…";cts.Cancel();}};
    dialog.Shown+=async (s,e)=>{
     try{
      ready=await Task.Run(()=>Fetch(dir,cts.Token,(label,n)=>dialog.BeginInvoke(new Action(()=>{
       if(cts.IsCancellationRequested)return;
       bar.Value=(int)Math.Min(1000,n*1000/Size);
       detail.Text=label+"   "+(100.0*n/Size).ToString("F1")+"%   "+n/1000000+" / 1117 MB";
      }))));
     }catch(OperationCanceledException){}
     catch(Exception){MessageBox.Show(dialog,"模型尚未就绪。请检查网络和磁盘空间，关闭其他下载窗口，再点击「继续填答」重试。","下载未完成");}
     finally{busy=false;dialog.Close();}
    };
    dialog.ShowDialog();
   }
  }
  if(ready!=path)throw new OperationCanceledException();
  return ready;
 }
}
