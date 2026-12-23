using System;
namespace Meter{internal static class ResetCopy{
public static string Title{get{return Ui.English?"Tibo · Quota Reset Announcements":"Tibo 额度重置公告";}}
public static string Disclaimer{get{return Ui.English?"A public announcement does not confirm a reset for your account.":"公开公告不代表你的账号已经重置。";}}
static string Status(Post p){return p==null?(Ui.English?"None recently":"暂无近期公告"):p.Kind=="公开跟进"?(Ui.English?"Reset notice":"重置通告"):(Ui.English?"Reset heads-up":"重置预告");}
static bool Offline(string s){return s!=null&&(s.Contains("离线")||s.IndexOf("offline",StringComparison.OrdinalIgnoreCase)>=0);}
public static string Brief(Post p,string feed){return (Ui.English?"Tibo · Reset announcements: ":"Tibo 额度重置公告：")+(Offline(feed)?(Ui.English?"Cached":"缓存"):Status(p));}
public static string Alert(Post p){return Title+(Ui.English?": ":"：")+Status(p)+(Ui.English?". ":"。")+Disclaimer;}
public static string[] Rows(Book b,string feed,bool demo){var p=b.Notice;string one=Status(p);if(p!=null)one+="  ·  "+Engine.Local(p.At)+(p.Due>0?(Ui.English?"  ·  Expected by ":"  ·  预计截至 ")+Engine.Local(p.Due):"");string src=Ui.English?"Source: Tibo (@thsottiaux)":"来源：Tibo（@thsottiaux）";src+=demo?(Ui.English?"  ·  Demo data":"  ·  演示数据"):Offline(feed)?(Ui.English?"  ·  Source offline; showing cached notices":"  ·  来源离线，仅显示缓存"):Ui.English?"  ·  Third-party index":"  ·  第三方索引";return new[]{Title,src,one,Disclaimer,(Ui.English?"Your account: ":"本账号实测：")+Ui.Text(b.Own)+(b.OwnAt>0?"  "+Engine.Local(b.OwnAt):"")};}}}