using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace ChandSetup {
static class Setup {
 public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","ChandDesktop");
 public static string App=Path.Combine(Folder,"ChandDesktop.exe");
 public static string Uninstall=Path.Combine(Folder,"ChandUninstall.exe");
 public static string StartLink=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Chand Desktop.lnk");
 public static string DesktopLink=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Chand Desktop.lnk");
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string UnKey=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ChandDesktop";
 [STAThread] static void Main(string[] args){
 Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
 bool remove=Path.GetFileName(Assembly.GetExecutingAssembly().Location).Equals("ChandUninstall.exe",StringComparison.OrdinalIgnoreCase);
 if(args.Length>0&&args[0]=="--remove"){
 if(args.Length>1){int pid;if(Int32.TryParse(args[1],out pid))try{using(var p=Process.GetProcessById(pid))p.WaitForExit(10000);}catch{}}
 Application.Run(new Wizard(true));return;
 }
 if(remove){
 string temp=Path.Combine(Path.GetTempPath(),"ChandRemove-"+Guid.NewGuid().ToString("N")+".exe");
 try{File.Copy(Assembly.GetExecutingAssembly().Location,temp);Process.Start(new ProcessStartInfo(temp,"--remove "+Process.GetCurrentProcess().Id){UseShellExecute=true});}
 catch(Exception e){MessageBox.Show(e.Message,"Chand",MessageBoxButtons.OK,MessageBoxIcon.Error);}return;
 }
 Application.Run(new Wizard(false));
 }
 public static bool Running(){
 foreach(var p in Process.GetProcessesByName("ChandDesktop")){p.Dispose();return true;}return false;
 }
 static void Shortcut(string link,string target){
 var type=Type.GetTypeFromProgID("WScript.Shell");object shell=Activator.CreateInstance(type);
 object shortcut=type.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{link});
 var t=shortcut.GetType();
 foreach(var item in new[]{new[]{"TargetPath",target},new[]{"WorkingDirectory",Folder},new[]{"IconLocation",target+",0"}})
 t.InvokeMember(item[0],BindingFlags.SetProperty,null,shortcut,new object[]{item[1]});
 t.InvokeMember("Save",BindingFlags.InvokeMethod,null,shortcut,null);
 Marshal.FinalReleaseComObject(shortcut);Marshal.FinalReleaseComObject(shell);
 }
 public static void Install(bool startup,bool desktop){
 if(Running())throw new Exception("ابتدا با گزینه خروج در برنامه چند را به‌طور کامل ببندید.");
 Directory.CreateDirectory(Folder);
 using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("ChandApp"))
 using(var output=File.Create(App)){if(input==null)throw new Exception("فایل برنامه در نصب‌کننده یافت نشد.");input.CopyTo(output);}
 File.Copy(Assembly.GetExecutingAssembly().Location,Uninstall,true);
 Shortcut(StartLink,App);if(desktop)Shortcut(DesktopLink,App);
 using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
 if(startup)key.SetValue("ChandDesktop","\""+App+"\" --startup");else key.DeleteValue("ChandDesktop",false);
 }
 using(var key=Registry.CurrentUser.CreateSubKey(UnKey)){
 key.SetValue("DisplayName","Chand Desktop");key.SetValue("DisplayVersion","1.0");
 key.SetValue("Publisher","Chand Desktop");key.SetValue("InstallLocation",Folder);
 key.SetValue("DisplayIcon",App+",0");key.SetValue("UninstallString","\""+Uninstall+"\"");
 key.SetValue("NoModify",1,RegistryValueKind.DWord);key.SetValue("NoRepair",1,RegistryValueKind.DWord);
 }
 }
 public static void Remove(){
 if(Running())throw new Exception("ابتدا با گزینه خروج در برنامه چند را به‌طور کامل ببندید.");
 using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
 var value=Convert.ToString(key.GetValue("ChandDesktop"));
 if(value.Contains(App))key.DeleteValue("ChandDesktop",false);
 }
 Registry.CurrentUser.DeleteSubKeyTree(UnKey,false);
 foreach(var file in new[]{StartLink,DesktopLink,App,Uninstall})if(File.Exists(file))File.Delete(file);
 if(Directory.Exists(Folder)&&Directory.GetFileSystemEntries(Folder).Length==0)Directory.Delete(Folder);
 }
 public static void InitialLanguage(bool english){
 string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ChandDesk");
 string file=Path.Combine(dir,"settings.json");
 if(!File.Exists(file)){Directory.CreateDirectory(dir);File.WriteAllText(file,english?"{\"Language\":\"en\",\"ThemeMode\":\"system\"}":"{\"Language\":\"fa\",\"ThemeMode\":\"system\"}");}
 }
}
class Wizard:Form {
 bool remove,english; CheckBox startup,desktop,launch; Button go,cancel; Label info,title; ComboBox language;
 public Wizard(bool remove){
 this.remove=remove;AutoScaleMode=AutoScaleMode.Dpi;Font=new Font("Segoe UI",14,FontStyle.Regular);
 Text=remove?"حذف چند":"نصب چند برای ویندوز";ClientSize=new Size(680,430);
 FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
 RightToLeft=RightToLeft.Yes;RightToLeftLayout=true;BackColor=Color.FromArgb(246,248,251);
 try{Icon=Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);}catch{}
 title=new Label{Text=remove?"حذف Chand Desktop":"نصب Chand Desktop",Font=new Font("Segoe UI",24,FontStyle.Bold),AutoSize=true,Location=new Point(32,22),ForeColor=Color.FromArgb(30,48,68)};Controls.Add(title);
 info=new Label{Text=remove?"برنامه حذف می‌شود. تنظیمات شخصی حفظ خواهند شد.":"نصب برای حساب کاربری فعلی ویندوز انجام می‌شود.",Font=new Font("Segoe UI",14),AutoSize=true,Location=new Point(32,88)};Controls.Add(info);
 startup=new CheckBox{Text="اجرای خودکار هنگام ورود به ویندوز",Checked=true,AutoSize=true,Location=new Point(34,137)};
 desktop=new CheckBox{Text="ساخت میانبر روی دسکتاپ",Checked=true,AutoSize=true,Location=new Point(34,180)};
 launch=new CheckBox{Text="اجرای برنامه پس از نصب",Checked=true,AutoSize=true,Location=new Point(34,223)};
 if(!remove){Controls.Add(startup);Controls.Add(desktop);Controls.Add(launch);}
 language=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Size=new Size(175,38),Location=new Point(34,273)};
 language.Items.Add("فارسی");language.Items.Add("English");
 go=new Button{Text=remove?"حذف برنامه":"نصب برنامه",Size=new Size(170,50),Location=new Point(32,352),BackColor=Color.FromArgb(34,110,94),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
 cancel=new Button{Text="انصراف",Size=new Size(120,50),Location=new Point(218,352)};
 Controls.Add(go);Controls.Add(cancel);cancel.Click+=(s,e)=>Close();go.Click+=(s,e)=>Execute();AcceptButton=go;CancelButton=cancel;
 Controls.Add(language);language.SelectedIndex=0;language.SelectedIndexChanged+=(s,e)=>SetLanguage(language.SelectedIndex==1);
 }
 void SetLanguage(bool en){
 english=en;RightToLeft=en?RightToLeft.No:RightToLeft.Yes;RightToLeftLayout=!en;
 Text=en?(remove?"Uninstall Chand":"Install Chand for Windows"):(remove?"حذف چند":"نصب چند برای ویندوز");
 title.Text=en?(remove?"Uninstall Chand Desktop":"Install Chand Desktop"):(remove?"حذف Chand Desktop":"نصب Chand Desktop");
 info.Text=en?(remove?"The app will be removed. Your settings will be kept.":"Install for the current Windows account."):(remove?"برنامه حذف می‌شود. تنظیمات شخصی حفظ خواهند شد.":"نصب برای حساب کاربری فعلی ویندوز انجام می‌شود.");
 startup.Text=en?"Start when I sign in to Windows":"اجرای خودکار هنگام ورود به ویندوز";
 desktop.Text=en?"Create a desktop shortcut":"ساخت میانبر روی دسکتاپ";
 launch.Text=en?"Launch after installation":"اجرای برنامه پس از نصب";
 go.Text=en?(remove?"Uninstall":"Install"):(remove?"حذف برنامه":"نصب برنامه");cancel.Text=en?"Cancel":"انصراف";
 }
 string ErrorText(string message){
 if(!english)return message;
 if(message.Contains("ابتدا با گزینه خروج"))return "Exit Chand completely using the Exit command first.";
 if(message.Contains("فایل برنامه"))return "The application payload is missing.";
 return message;
 }
 void Execute(){
 try{
 go.Enabled=false;
 if(remove){Setup.Remove();MessageBox.Show(english?"Chand was removed.":"برنامه حذف شد.","Chand",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 else{Setup.Install(startup.Checked,desktop.Checked);Setup.InitialLanguage(english);if(launch.Checked)Process.Start(new ProcessStartInfo(Setup.App){UseShellExecute=true});MessageBox.Show(english?"Installation completed.":"نصب با موفقیت انجام شد.","Chand",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 Close();
 }catch(Exception e){MessageBox.Show(ErrorText(e.Message),"Chand",MessageBoxButtons.OK,MessageBoxIcon.Warning);go.Enabled=true;}
 }
}
}

