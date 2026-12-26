using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace ChandDesk {
public static class ChartEffects {
 public static void Transition(TextBlock block,string text){
  if(block.Text==text)return;
  block.Text=text;
  if(SystemParameters.ClientAreaAnimation)
   block.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(85)));
 }
}
public sealed class ChartLoadingIndicator : Border {
 readonly TextBlock message;
 public ChartLoadingIndicator(){
  message=new TextBlock{Text=Appearance.L("در حال بروزرسانی"),FontSize=28,FontWeight=FontWeights.SemiBold,
   Foreground=Theme.B(Theme.Muted),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
  Child=message;
  Loaded+=(s,e)=>{
   if(SystemParameters.ClientAreaAnimation){
    var pulse=new DoubleAnimation(.35,1,TimeSpan.FromSeconds(2.5)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever};
    message.BeginAnimation(UIElement.OpacityProperty,pulse);
   }
  };
  Unloaded+=(s,e)=>message.BeginAnimation(UIElement.OpacityProperty,null);
 }
}
}
