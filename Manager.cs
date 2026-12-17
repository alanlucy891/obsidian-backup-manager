using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Runtime.InteropServices;

class Manager {
 const string Name="Obsidian-LearningNotes-Upload";
 static readonly string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LearningNotesSync");
 static readonly string LogFile=Path.Combine(Dir,"status.txt");
 static readonly XNamespace Ns="http://schemas.microsoft.com/windows/2004/02/mit/task";
 dynamic service,folder;
 Window w;
 ComboBox mins;
 int current=-1;
 bool enabled,running;
 DateTime waitUntil;
 Button B(string n){return (Button)w.FindName(n);}
 TextBlock T(string n){return (TextBlock)w.FindName(n);}
 Brush Color(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 void Status(string text,string detail,string color){
  T("State").Text=text;T("State").Foreground=Color(color);T("Detail").Text=detail;
 }
 static string Stamp(DateTime d){return d.Year<2000?"暂无":d.ToString("MM-dd  HH:mm:ss");}
 static XElement Trigger(XDocument x){
  var t=x.Root.Element(Ns+"Triggers").Elements().Single();
  if(t.Name!=Ns+"TimeTrigger"||t.Descendants(Ns+"Interval").Count()!=1)throw new Exception("触发器已改变，请检查任务计划程序。");
  return t;
 }
 static int Interval(XDocument x){return (int)XmlConvert.ToTimeSpan(Trigger(x).Descendants(Ns+"Interval").Single().Value).TotalMinutes;}
 dynamic Task(){
  if(folder==null){
   service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));service.Connect();folder=service.GetFolder("\\");
  }
  return folder.GetTask(Name);
 }
 void Refresh(){
  try{
   dynamic t=Task();
   var xml=XDocument.Parse((string)t.Xml);
   var val=Interval(xml);
   if(current!=val){current=val;mins.Text=val.ToString();}
   enabled=t.Enabled;
   int state=t.State;
   running=state==4||state==2||DateTime.Now<waitUntil;
   T("Last").Text=Stamp((DateTime)t.LastRunTime);
   T("Next").Text=enabled?Stamp((DateTime)t.NextRunTime):"已暂停";
   T("Mode").Text=enabled?"已开启":"已暂停";
   B("Switch").Background=Color(enabled?"#633ED3":"#9396AC");
   B("Switch").HorizontalContentAlignment=enabled?HorizontalAlignment.Right:HorizontalAlignment.Left;
   B("Switch").IsEnabled=B("Save").IsEnabled=mins.IsEnabled=!running;
   B("Run").IsEnabled=enabled&&!running;
   B("Run").Content=running?"备份中…":"立即备份";
   T("Hint").Text="当前每 "+val+" 分钟一次，可输入 1–1440。"+(enabled?"":"开启后可立即备份。");
   int result=t.LastTaskResult;
   string log=File.Exists(LogFile)?File.ReadAllText(LogFile).Trim():"";
   var match=Regex.Match(log,@"OK - (\d+) notes committed, (\d+) commits uploaded");
   if(running)Status("正在备份","正在检查笔记与 GitHub 仓库","#633ED3");
   else if(result==267011&&match.Success){Status("最近记录成功","计划已更新，等待下次运行。","#107354");T("Last").Text=log.Substring(5,14).Replace("T","  ");}
   else if(result!=0||!match.Success)Status("请检查备份","任务返回 "+result+"，请查看最近日志。","#B34320");
   else Status("上次备份成功",match.Groups[1].Value=="0"&&match.Groups[2].Value=="0"?"没有需要上传的改动":"已提交 "+match.Groups[1].Value+" 篇笔记，上传 "+match.Groups[2].Value+" 次提交","#107354");
   Marshal.ReleaseComObject(t);
  }catch(Exception e){
   folder=null;
   Status("无法读取备份任务",e.Message,"#B34320");
   B("Switch").IsEnabled=B("Run").IsEnabled=B("Save").IsEnabled=false;
   T("Mode").Text="未知";T("Last").Text=T("Next").Text="—";T("Hint").Text="请使用配置备份时的 Windows 账户。";
  }
 }
 void Save(){
  int m;
  if(!int.TryParse(mins.Text,out m)||m<1||m>1440)throw new Exception("请输入 1 到 1440 之间的整数分钟数。");
  dynamic t=Task();
  var x=XDocument.Parse((string)t.Xml);
  if(Interval(x)!=current)throw new Exception("任务已在别处修改，请重新确认间隔。");
  if(m==current){mins.Text=m.ToString();return;}
  var trigger=Trigger(x);
  trigger.Element(Ns+"StartBoundary").Value=DateTimeOffset.Now.AddMinutes(m).ToString("yyyy-MM-ddTHH:mm:sszzz");
  trigger.Descendants(Ns+"Interval").Single().Value=XmlConvert.ToString(TimeSpan.FromMinutes(m));
  var desc=x.Descendants(Ns+"Description").FirstOrDefault();
  if(desc!=null)desc.Value=Regex.Replace(desc.Value,@"every \d+ minutes","every "+m+" minutes");
  bool wasOn=t.Enabled;
  folder.RegisterTask(Name,x.ToString(),4,null,null,3,null);
  dynamic updated=Task();
  if(Interval(XDocument.Parse((string)updated.Xml))!=m||(bool)updated.Enabled!=wasOn)throw new Exception("保存后核对未通过，请检查计划任务。");
 }
 void Toggle(){
  dynamic t=Task();
  t.Enabled=!enabled;
  if((bool)Task().Enabled==enabled)throw new Exception("无法切换备份开关。");
 }
 void Run(){
  dynamic t=Task();
  if((int)t.State!=3)throw new Exception("任务未就绪，请检查自动备份开关。");
  t.Run(null);waitUntil=DateTime.Now.AddSeconds(2);
 }
 void Bind(string name,Action action){
  B(name).Click+=delegate{
   try{action();Refresh();if(name=="Save")T("Hint").Text="已保存，每 "+current+" 分钟备份一次。";}
   catch(Exception e){MessageBox.Show(w,e.Message,"笔记备份管理",MessageBoxButton.OK,MessageBoxImage.Warning);Refresh();}
  };
 }
 Manager(){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(stream);
  mins=(ComboBox)w.FindName("Minutes");mins.ItemsSource=new string[]{"1","5","10","15","30","60","120","360","720","1440"};
  Bind("Save",Save);Bind("Switch",Toggle);Bind("Run",Run);
  Bind("Log",delegate{MessageBox.Show(w,File.Exists(LogFile)?File.ReadAllText(LogFile):"暂无记录","最近一次备份日志");});
  Bind("Local",delegate{Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"learning-notes"));});
  Bind("Remote",delegate{Process.Start("https://github.com/alanlucy891/learning-notes");});
 }
 [STAThread]static void Main(string[] args){
  try{
   var a=new Manager();
   a.Refresh();
   if(args.Length==1&&args[0]=="check"){
    
    Console.WriteLine(a.T("State").Text+" "+a.T("Detail").Text+" "+a.T("Mode").Text+" "+a.mins.Text+" "+a.T("Next").Text);
    if(a.current<0)Environment.ExitCode=1;return;
   }
   var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
   timer.Tick+=delegate{a.Refresh();};timer.Start();
   a.w.ShowDialog();timer.Stop();
  }catch(Exception e){if(args.Length>0){Console.WriteLine(e);Environment.ExitCode=1;}else MessageBox.Show(e.Message,"笔记备份管理");}
 }
}


