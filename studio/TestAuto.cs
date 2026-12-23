using System;
using System.IO;
using System.Threading;
public static partial class Projects {
 static int Main(string[] args){
  try{return RunTest(args);}catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.Message);return 1;}
 }
 static int RunTest(string[] args){
  var dir=Path.Combine(Path.GetTempPath(),"StudioAuto-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  Console.WriteLine(dir);
  var ct=CancellationToken.None;
  var fixture=KnownAuto();
  var record=Json().Serialize(new{tag_name=fixture.tag,assets=new[]{new{name=AutoFile,size=fixture.size,digest="sha256:"+fixture.sha,browser_download_url=AutoOrigin+fixture.tag+"/"+AutoFile}}});
  if(ParseAuto(record).sha!=AutoHash)throw new Exception("metadata");
  foreach(var invalid in new[]{record.Replace(AutoHash,new string('0',64)),record.Replace("github.com","example.com"),record.Replace("sha256:","invalid:")}){
   try{ParseAuto(invalid);throw new Exception("invalid metadata accepted");}catch(IOException){}
  }
  var stub=Path.Combine(Environment.SystemDirectory,"where.exe");
  var spec=new AutoVersion{tag="v0.0-test",size=new FileInfo(stub).Length,sha=Sum(stub).ToLowerInvariant()};
  using(var p=LaunchAuto(stub,spec,ct)){if(!p.WaitForExit(5000))throw new Exception("launch");}
  spec.sha=new string('1',64);
  try{LaunchAuto(stub,spec,ct);throw new Exception("tamper launched");}catch(IOException){}
  Console.WriteLine("PASS manifest checks, launch fixture and pre-launch tamper rejection");
  if(args.Length>1&&args[0]=="--bundle"){
   string resolved;
   var bundle=Path.GetFullPath(args[1]);
   var v=LocalAuto(dir,bundle,out resolved);
   if(v==null||v.sha!=AutoHash||resolved!=bundle)throw new Exception("bundled file unavailable");
   File.WriteAllText(Path.Combine(dir,AutoFile),"broken");
   File.WriteAllText(Path.Combine(dir,"installed.json"),Json().Serialize(v));
   if(LocalAuto(dir,bundle,out resolved)==null||resolved!=bundle)throw new Exception("no fallback");
   if(LocalAuto(dir,Path.Combine(dir,AutoFile),out resolved)!=null)throw new Exception("accepted corrupt bundle");
   File.Delete(Path.Combine(dir,AutoFile));File.Delete(Path.Combine(dir,"installed.json"));Directory.Delete(dir);
   Console.WriteLine("PASS clean profile, bundled SHA-256, corrupt update fallback and bad bundle rejection");return 0;
  }
  if(args.Length>0&&args[0]=="--offline"){Directory.Delete(dir);return 0;}
  AutoVersion release;
  release=GetAuto(ct);
  Console.WriteLine(release.tag+" "+release.size+" "+release.sha);
  int events=0;long last=0;
  long first=-1;
  if(args.Length>0)File.Copy(args[0],Path.Combine(dir,release.sha+".part"));
  FetchAuto(dir,release,n=>{if(events==0)first=n;events++;last=n;},ct);
  if(args.Length>0&&first!=new FileInfo(args[0]).Length)throw new Exception("no resume");
  Console.WriteLine("resume offset "+first);
  var file=Path.Combine(dir,AutoFile);
  if(events==0||last!=release.size||!AutoMatches(file,ReadAuto(dir)))throw new Exception("download mismatch");
  Console.WriteLine("verified "+events+" progress events");
  var temp=Path.Combine(dir,"bad.part");File.WriteAllText(temp,"bad");
  try{CommitAuto(dir,temp,release,ct);throw new Exception("accepted bad file");}catch(IOException){}
  if(!AutoMatches(file,release))throw new Exception("rollback failed");
  var cts=new CancellationTokenSource();cts.Cancel();
  try{FetchAuto(dir,release,n=>{},cts.Token);throw new Exception("ignored cancellation");}catch(OperationCanceledException){}
  if(Directory.GetFiles(dir,"*.part").Length!=1)throw new Exception("temporary file leak");
  File.Delete(temp);
  File.AppendAllText(file,"tamper");
  if(AutoMatches(file,ReadAuto(dir)))throw new Exception("accepted tampered file");
  File.Delete(file);File.Delete(Path.Combine(dir,"installed.json"));Directory.Delete(dir);
  Console.WriteLine("PASS rejection, rollback, cancellation and tamper check");return 0;
 }
}
