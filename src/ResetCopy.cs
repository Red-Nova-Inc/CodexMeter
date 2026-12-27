using System;using System.Collections.Generic;using System.Linq;using System.Globalization;
namespace Meter{internal static class ResetCopy{
public static string Title{get{return Ui.English?"Tibo reset monitor:":"Tibo重置监控：";}}
public static string Disclaimer{get{return Ui.English?"Reported time = Tibo post time; public timing is not an account refill confirmation.":"发帖＝Tibo 发帖时间，公开时间非本账号到账时间。";}}
static string DateLabel(Post p){if(p.Precision=="day"&&!string.IsNullOrEmpty(p.DayLabel))return p.DayLabel;return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(Timeline.Time(p)).ToLocalTime().ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture);}
internal static string Line(Post p,long now){string date=DateLabel(p);if(p.Kind==Timeline.Report)return Ui.English?"Last reset: "+date+(p.Scope=="Plus"?" (Plus, reported)":" (reported)"):"上一次重置于："+date+(p.Scope=="Plus"?"（Plus，发帖）":"（发帖）");
if(p.Due<=now)return Ui.English?"Last reset: "+date+" (scheduled, unconfirmed)":"上一次重置于："+date+"（原定，未确认）";
bool by=p.Precision=="by"||string.IsNullOrEmpty(p.Precision);return Ui.English?"Will reset: "+(by?"by ":"")+date:"将重置于："+date+(by?" 前":"");}
internal static string[] Lines(Book b,long now){var list=Timeline.Select(b,now);var rows=list.Select(p=>Line(p,now)).ToList();if(!list.Any(x=>Timeline.Time(x)<=now))rows.Add(Ui.English?"Last reset: no record yet":"上一次重置于：暂无记录");return rows.ToArray();}
public static string Alert(Post p){return Title+" · "+Line(p,Engine.Now)+". "+Disclaimer;}
internal static string DockTitle(Book b,string feed){return Title+(feed!=null&&(feed.Contains("离线")||feed.Contains("offline"))?(Ui.English?" Cached":"缓存"):b.NewsProvider==Monitor.CR?(Ui.English?" Backup":"备源"):"");}
internal static string Provider(Book b){return b.NewsProvider??(Ui.English?"Awaiting update":"待更新");}
public static string[] Rows(Book b,string feed,bool demo){var rows=new List<string>{Title};rows.AddRange(Lines(b,Engine.Now));string src=Ui.English?"Source: Tibo (@thsottiaux)":"来源：Tibo（@thsottiaux）";bool offline=feed!=null&&(feed.Contains("离线")||feed.IndexOf("offline",StringComparison.OrdinalIgnoreCase)>=0);src+=" · "+Provider(b);src+=demo?(Ui.English?" · Demo":" · 演示"):offline?(Ui.English?" · Cached":" · 缓存"):string.Empty;rows.Add(src);rows.Add(Disclaimer);rows.Add((Ui.English?"Your account: ":"本账号实测：")+Ui.Text(b.Own)+(b.OwnAt>0?"  "+Engine.Local(b.OwnAt):""));return rows.ToArray();}
}}
