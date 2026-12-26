using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace ChandDesk {
public static class WindowFade {
 public static void ConfigureResources(Application app){
  if(SystemParameters.ClientAreaAnimation){
   app.Resources[SystemParameters.MenuPopupAnimationKey]=PopupAnimation.Fade;
   app.Resources[SystemParameters.ComboBoxPopupAnimationKey]=PopupAnimation.Fade;
  }
 }
 public static void ShowDialog(Window window){
  if(SystemParameters.ClientAreaAnimation){
   bool closing=false;
   window.Closed+=(s,e)=>closing=true;
   window.Opacity=0;
   window.ContentRendered+=(s,e)=>window.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(160)));
   window.Closing+=(s,e)=>{
    if(closing)return;
    e.Cancel=true;
    var fade=new DoubleAnimation(window.Opacity,0,TimeSpan.FromMilliseconds(140));
    fade.Completed+=(a,b)=>{if(closing)return;closing=true;window.BeginAnimation(UIElement.OpacityProperty,null);window.Opacity=0;window.Close();};
    window.BeginAnimation(UIElement.OpacityProperty,fade);
   };
  }
  window.ShowDialog();
 }
}

public sealed class FadingMenu {
 sealed class Entry {
  public Func<string> Label;public Action Run;public Func<bool> Checked;
 }
 readonly List<Entry> entries=new List<Entry>();
 Popup popup;
 public void Add(Func<string> label,Action action,Func<bool> check=null){
  entries.Add(new Entry{Label=label,Run=action,Checked=check});
 }
 public void Attach(UIElement owner){
  owner.PreviewMouseRightButtonUp+=(s,e)=>{
   e.Handled=true;Open(owner);
  };
 }
 void Open(UIElement owner){
  if(popup!=null&&popup.IsOpen)popup.IsOpen=false;
  popup=BuildPopup(owner);popup.IsOpen=true;
 }
 Popup BuildPopup(UIElement owner){
  var panel=new StackPanel();
  var border=new Border{Background=Theme.B(Theme.Panel),BorderBrush=Theme.B(Theme.Border),
   BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(5),Child=panel};
  var style=new Style(typeof(Button));
  style.Setters.Add(new Setter(Control.BackgroundProperty,Brushes.Transparent));
  style.Setters.Add(new Setter(Control.ForegroundProperty,Theme.B(Theme.Text)));
  style.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(0)));
  style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Left));
  style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(12,8,12,8)));
  style.Setters.Add(new Setter(Control.TemplateProperty,XamlReader.Parse(
   "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'><ContentPresenter/></Border></ControlTemplate>")));
  var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};
  hover.Setters.Add(new Setter(Control.BackgroundProperty,Theme.B(Theme.Raised)));style.Triggers.Add(hover);
  var current=new Popup{PlacementTarget=owner,Placement=PlacementMode.MousePoint,AllowsTransparency=true,
   StaysOpen=false,PopupAnimation=SystemParameters.ClientAreaAnimation?PopupAnimation.Fade:PopupAnimation.None,Child=border};
  foreach(var item in entries){
   var entry=item;
   string mark=entry.Checked==null?"":entry.Checked()?"✓  ":"    ";
   var button=new Button{Content=mark+entry.Label(),Style=style,FontSize=14,
    FlowDirection=Appearance.English?FlowDirection.LeftToRight:FlowDirection.RightToLeft};
   button.Click+=(s,e)=>{
    current.IsOpen=false;
    if(SystemParameters.ClientAreaAnimation)
     owner.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>entry.Run()));
    else entry.Run();
   };
   panel.Children.Add(button);
  }
  border.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){current.IsOpen=false;e.Handled=true;}};
  return current;
 }
}
}
