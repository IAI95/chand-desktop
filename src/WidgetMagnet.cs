using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ChandDesk {
public static class WidgetMagnet {
 [StructLayout(LayoutKind.Sequential)] public struct Rect {
 public int Left,Top,Right,Bottom;
 public int Width {get{return Right-Left;}} public int Height {get{return Bottom-Top;}}
 public void Move(int x,int y){int w=Width,h=Height;Left=x;Top=y;Right=x+w;Bottom=y+h;}
 }
 public struct Choice {public Rect Position;public int Index;public bool Vertical;public double Score;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Auto)] struct MonitorInfo {
 public int Size;public Rect Monitor,Work;public uint Flags;
 }
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
 [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref Rect rect,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Auto)] static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
 static IntPtr Handle(Window w){return new WindowInteropHelper(w).Handle;}
 public static double Scale(Window w){try{uint dpi=GetDpiForWindow(Handle(w));return dpi>0?dpi/96.0:1;}catch{return 1;}}
 public static bool Bounds(Window w,out Rect r){r=new Rect();var h=Handle(w);return h!=IntPtr.Zero&&GetWindowRect(h,out r);}
 static Rect Work(Rect r){
 var m=MonitorFromRect(ref r,2);var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
 return GetMonitorInfo(m,ref info)?info.Work:r;
 }
 static int Gap(int a,int b,int c,int d){return Math.Max(0,Math.Max(c-b,a-d));}
 // Select the closest of the four adjacent positions. Coordinates are physical pixels.
 public static Choice? Choose(Rect r,Rect[] neighbors,double scale){
 int gap=(int)Math.Round(6*scale);double limit=48*scale,cross=72*scale;
 Choice? best=null;
 for(int i=0;i<neighbors.Length;i++){
 var q=neighbors[i];
 var targets=new[]{new[]{q.Left-gap-r.Width,q.Top},new[]{q.Right+gap,q.Top},
 new[]{q.Left,q.Top-gap-r.Height},new[]{q.Left,q.Bottom+gap}};
 for(int side=0;side<4;side++){
 bool vertical=side>=2;int x=targets[side][0],y=targets[side][1];
 double dx=Math.Abs((double)r.Left-x),dy=Math.Abs((double)r.Top-y);
 if((vertical?dy:dx)>limit||(vertical?dx:dy)>cross)continue;
 double score=dx*dx+dy*dy;
 if(!best.HasValue||score<best.Value.Score){
 var pos=r;pos.Move(x,y);best=new Choice{Position=pos,Index=i,Vertical=vertical,Score=score};
 }
 }
 }return best;
 }
 public static void Snap(SquareWidget self,ref Rect r,IEnumerable<SquareWidget> windows){
 var rects=new List<Rect>();foreach(var w in windows){Rect q;if(w!=self&&Bounds(w,out q))rects.Add(q);}
 var choice=Choose(r,rects.ToArray(),Scale(self));if(!choice.HasValue)return;
 var p=choice.Value.Position;var work=Work(p);
 if(p.Left>=work.Left&&p.Right<=work.Right&&p.Top>=work.Top&&p.Bottom<=work.Bottom)r=p;
 }
 public static int[] RowPositions(int[] widths,int anchor,int anchorLeft,int gap,int workLeft,int workRight){
 if(widths==null||widths.Length==0||anchor<0||anchor>=widths.Length||gap<0||widths.Any(w=>w<=0))return null;
 int total=widths.Sum()+gap*(widths.Length-1);if(total>workRight-workLeft)return null;
 int x=anchorLeft;for(int i=0;i<anchor;i++)x-=widths[i]+gap;
 x=Math.Max(workLeft,Math.Min(workRight-total,x));var positions=new int[widths.Length];
 for(int i=0;i<widths.Length;i++){positions[i]=x;x+=widths[i]+gap;}return positions;
 }
 public static void Finish(SquareWidget self,IEnumerable<SquareWidget> all,bool newWidget=false){
 var windows=all.Where(w=>w!=self).ToList();Rect r;if(!Bounds(self,out r))return;
 var valid=new List<SquareWidget>();var rects=new List<Rect>();
 foreach(var w in windows){Rect q;if(Bounds(w,out q)){valid.Add(w);rects.Add(q);}}
 if(valid.Count==0)return;
 double scale=Scale(self);var choice=Choose(r,rects.ToArray(),scale);
 int index=newWidget?0:choice.HasValue?choice.Value.Index:-1;if(index<0)return;
 bool vertical=!newWidget&&choice.Value.Vertical;var near=valid[index];var q0=rects[index];
 var group=new List<int>{index};int tolerance=(int)Math.Ceiling(36*scale),align=(int)Math.Ceiling(4*scale);
 bool added;
 do{added=false;for(int i=0;i<valid.Count;i++){
 if(group.Contains(i))continue;var v=rects[i];
 if(Math.Abs(vertical?v.Left-q0.Left:v.Top-q0.Top)>align)continue;
 if(group.Any(j=>vertical?Gap(v.Top,v.Bottom,rects[j].Top,rects[j].Bottom)<=tolerance:
 Gap(v.Left,v.Right,rects[j].Left,rects[j].Right)<=tolerance)){group.Add(i);added=true;}
 }}while(added);
 int gap=(int)Math.Round(6*scale);var work=Work(q0);
 if(newWidget){r.Move(q0.Right+gap,q0.Top);if(r.Right>work.Right)r.Move(q0.Left-gap-r.Width,q0.Top);}
 var entries=group.Select(i=>new {Window=valid[i],Rect=rects[i]}).ToList();
 entries.Add(new {Window=self,Rect=r});
 entries=entries.OrderBy(e=>vertical?(long)e.Rect.Top+e.Rect.Bottom:(long)e.Rect.Left+e.Rect.Right).ToList();
 int anchor=entries.FindIndex(e=>e.Window==near);
 var positions=RowPositions(entries.Select(e=>vertical?e.Rect.Height:e.Rect.Width).ToArray(),anchor,
 vertical?q0.Top:q0.Left,gap,vertical?work.Top:work.Left,vertical?work.Bottom:work.Right);
 if(positions==null)return;
 int cross=vertical?Math.Max(work.Left,Math.Min(work.Right-entries.Max(e=>e.Rect.Width),q0.Left)):
 Math.Max(work.Top,Math.Min(work.Bottom-entries.Max(e=>e.Rect.Height),q0.Top));
 for(int i=0;i<entries.Count;i++)SetWindowPos(Handle(entries[i].Window),IntPtr.Zero,
 vertical?cross:positions[i],vertical?positions[i]:cross,0,0,0x0001|0x0004|0x0010);
 foreach(var e in entries)e.Window.RememberPosition();
 }
 }
}
