using System;using System.Collections.Generic;using System.Linq;using System.Globalization;
namespace Meter{internal static class ResetCopy{
public static string Title{get{return Ui.English?"Tibo reset monitor:":"Tibo重置监控：";}}
public static string Disclaimer{get{return Ui.English?"Public times are Tibo post times or a tracker’s confirmation, not your account’s refill time.":"发帖指 Tibo 发帖时间；第三方确认不等于本账号到账。";}}
static string DateLabel(Post p){if(p.Precision=="day"&&!string.IsNullOrEmpty(p.DayLabel))return !Ui.English&&p.DayLabel.EndsWith(" PT",StringComparison.Ordinal)?p.DayLabel.Substring(0,p.DayLabel.Length-3)+"（太平洋时间）":p.DayLabel;return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(Timeline.Time(p)).ToLocalTime().ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture);}
internal static string Line(Post p,long now){string date=DateLabel(p);if(p.Kind==Timeline.Report&&p.Precision=="provider-confirmed")return Ui.English?"Last Tibo reset: "+date+" (NextReset)":"上一次Tibo重置于："+date+"（NextReset确认）";if(p.Kind==Timeline.Report)return Ui.English?"Last Tibo reset: "+date+(p.Scope=="Plus"?" (Plus, reported)":" (reported)"):"上一次Tibo重置于："+date+(p.Scope=="Plus"?"（Plus，发帖）":"（发帖）");
if(p.Due<=now)return Ui.English?"Last Tibo reset: "+date+" (scheduled, unconfirmed)":"上一次Tibo重置于："+date+"（原定，未确认）";
bool by=p.Precision=="by"||string.IsNullOrEmpty(p.Precision);return Ui.English?"Will reset: "+(by?"by ":"")+date:"将重置于："+date+(by?" 前":"");}
internal static string[] Lines(Book b,long now){var list=Timeline.Select(b,now);var rows=list.Select(p=>Line(p,now)).ToList();if(!list.Any(x=>Timeline.Time(x)<=now))rows.Add(Ui.English?"Last Tibo reset: no record yet":"上一次Tibo重置于：暂无记录");rows.Add(ActualReset.Line(b));return rows.ToArray();}
public static string Alert(Post p){return Title+" · "+Line(p,Engine.Now)+". "+Disclaimer;}
internal static string DockTitle(Book b,string feed){return Title+(feed!=null&&(feed.Contains("离线")||feed.Contains("offline"))?(Ui.English?" Cached":"缓存"):b.NewsProvider==Monitor.CR?(Ui.English?" Backup":"备源"):"");}
internal static string Provider(Book b){return b.NewsProvider??(Ui.English?"Awaiting update":"待更新");}
public static string[] Rows(Book b,string feed,bool demo){var rows=new List<string>{Title};rows.AddRange(Lines(b,Engine.Now));string src=Ui.English?"Source: Tibo (@thsottiaux)":"来源：Tibo（@thsottiaux）";bool offline=feed!=null&&(feed.Contains("离线")||feed.IndexOf("offline",StringComparison.OrdinalIgnoreCase)>=0);src+=" · "+Provider(b);src+=demo?(Ui.English?" · Demo":" · 演示"):offline?(Ui.English?" · Cached":" · 缓存"):string.Empty;rows.Add(src);rows.Add(Disclaimer);rows.Add(ActualReset.Detail(b));return rows.ToArray();}
}}
