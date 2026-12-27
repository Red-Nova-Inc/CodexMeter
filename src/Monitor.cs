using System;
using System.Linq;
using System.Net;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
namespace Meter {
internal sealed class Bulletin {
 public List<Post> Items=new List<Post>(); public HashSet<string> Known=new HashSet<string>(), Denied=new HashSet<string>();
 public HashSet<string> Supplemental=new HashSet<string>(); public Dictionary<string,int> Revisions=new Dictionary<string,int>(); public string Provider; public bool Primary,Cached; public long AsOf;
}
internal static class Monitor {
 internal const string NR="NextReset", CR="codex-reset.com", Events="https://nextreset.org/api/v1/events.json", Fallback="https://codex-reset.com/api/feed";
 static readonly DateTime Zero=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
 static object Get(object x,string k){var d=x as Dictionary<string,object>;object o;return d!=null&&d.TryGetValue(k,out o)?o:null;}
 static string S(object x,string k){return Convert.ToString(Get(x,k),CultureInfo.InvariantCulture);}
 static object[] Arr(object x,string k){var a=Get(x,k) as object[];if(a==null)throw new InvalidDataException("Invalid "+k);return a;}
 static long Epoch(object x,string k){string str=S(x,k);DateTimeOffset d;if(str.Length<16||!Regex.IsMatch(str,@"(?:Z|[+-]\d\d:\d\d)$")||!DateTimeOffset.TryParse(str,CultureInfo.InvariantCulture,DateTimeStyles.None,out d))return 0;return (long)(d.UtcDateTime-Zero).TotalSeconds;}
 static string Id(object x){var m=Regex.Match(S(x,"sourceUrl"),@"^https://x\.com/thsottiaux/status/(\d{12,24})$");return m.Success?m.Groups[1].Value:null;}
 internal static object ReadJson(string url){if(url!=Events&&url!=Fallback)throw new ArgumentException();ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
 var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=8000;req.ReadWriteTimeout=8000;req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;req.UserAgent="CodexMeter/0.6.11-alpha (+https://github.com/Red-Nova-Inc/CodexMeter)";req.Accept="application/json";using(var response=req.GetResponse())using(var stream=response.GetResponseStream())using(var ms=new MemoryStream()){int n;byte[] buf=new byte[8192];while((n=stream.Read(buf,0,buf.Length))>0){if(ms.Length+n>2097152)throw new IOException("Feed too large");ms.Write(buf,0,n);}return Engine.Json().DeserializeObject(Encoding.UTF8.GetString(ms.ToArray()));}}
 static void Fresh(long at,long now){if(at==0||at>now+120||now-at>86400)throw new IOException("Stale or invalid snapshot");}
 internal static Bulletin Parse(object json,long now){if(S(json,"schemaVersion")!="1.0")throw new InvalidDataException("Unsupported schema");long asof=Epoch(json,"dataAsOf");Fresh(asof,now);
 var outp=new Bulletin{Primary=true,Provider=NR,AsOf=asof};var a=Arr(json,"events");var groups=new Dictionary<string,object>();var revisions=new Dictionary<string,int>();
 foreach(object e in a){string key=S(e,"eventId");int rev;if(key.Length==0||key.Length>128||!int.TryParse(S(e,"revision"),out rev)||rev<1)throw new InvalidDataException("Invalid event identity");
 if(!revisions.ContainsKey(key)||rev>revisions[key]){groups[key]=e;revisions[key]=rev;}}
 outp.Revisions=revisions;foreach(object e in groups.Values){if(S(e,"resetType")!="automatic_global")continue;string key=S(e,"eventId"),life=S(e,"lifecycle"),check=S(e,"verificationStatus");
 var evidence=Arr(e,"evidence");string linkId=Id(e);var ids=evidence.Select(Id).Where(x=>x!=null).ToList();if(linkId!=null)ids.Add(linkId);outp.Known.UnionWith(ids);
 if(life=="retracted"||life=="cancelled"||life=="canceled"||check=="retracted"||check=="disputed"){outp.Denied.UnionWith(ids);continue;}
 if(check=="primary_verified"&&(life=="scheduled"||life=="expired_unconfirmed"))foreach(var x in evidence.Where(q=>S(q,"tier")=="primary"&&S(q,"role")=="announcement"&&S(q,"verificationStatus")=="primary_verified"&&Id(q)!=null&&Epoch(q,"publishedAt")>=now-7*86400&&Epoch(q,"publishedAt")<=now+120))outp.Supplemental.Add(Id(x));
 if(check!="primary_verified"||!(life=="scheduled"||life=="confirmed"))continue;
 bool done=life=="confirmed";long at=Epoch(e,done?"confirmedAt":"announcementAt"),due=Epoch(e,"expectedAt");if(at<=0||at>now+120||(!done&&(due<=now||due<at)))continue;
 var ev=evidence.Where(x=>S(x,"tier")=="primary"&&S(x,"verificationStatus")=="primary_verified"&&S(x,"role")==(done?"confirmation":"announcement")&&Id(x)!=null&&Epoch(x,"publishedAt")>0&&Epoch(x,"publishedAt")<=now+120).OrderByDescending(x=>Epoch(x,"publishedAt")).FirstOrDefault();if(ev==null)continue;
 string window=S(e,"targetWindowText"),precision=Regex.IsMatch(window,@"\b(by|before|EOD)\b",RegexOptions.IgnoreCase)?"by":"at";
 var plans=Get(e,"affectedPlans") as object[];var p=new Post{Provider=NR,EventId=key,Revision=revisions[key],Scope=plans!=null&&plans.Length==1&&string.Equals(Convert.ToString(plans[0]),"Plus",StringComparison.OrdinalIgnoreCase)?"Plus":null,Id=Id(ev),Link=S(ev,"sourceUrl"),Kind=done?Timeline.Report:Timeline.Plan,At=at,Due=done?0:due,Precision=done?"reported":precision};
 if(!done&&!Regex.IsMatch(window,@"\d|noon|midnight|EOD",RegexOptions.IgnoreCase)){string day=S(e,"targetDay");if(!Regex.IsMatch(day,@"^\d{4}-\d{2}-\d{2}$"))continue;p.Precision="day";p.DayLabel=day;}
 outp.Items.Add(p);
 }return outp;}
 static List<Post> Backup(object j,long now){Fresh(Epoch(j,"fetched_at"),now);if(!(Get(j,"tweets") is object[]))throw new InvalidDataException("Invalid timeline");var list=Sources.ParseEvents(j,now);foreach(var p in list)p.Provider=CR;return list;}
 internal static Bulletin Fetch(Book b,long now,Func<string,object> get){if(b.NewsChecked>0&&now>=b.NewsChecked&&now-b.NewsChecked<300)return new Bulletin{Cached=true,Provider=b.NewsProvider};
 Bulletin result;try{result=Parse(get(Events),now);if(result.AsOf<b.NextAsOf||Older(b,result))throw new IOException("Regressive snapshot");}
 catch(Exception){var old=Backup(get(Fallback),now);return new Bulletin{Provider=CR,Items=old};}
 // A scheduled record can also confirm a previous plan in the very same post.
 // Supplement ONLY that distinct confirmation from matching primary evidence, not another source's schedule.
 var candidates=new HashSet<string>(result.Supplemental);candidates.ExceptWith(result.Denied);
 candidates.ExceptWith(result.Items.Where(p=>p.Kind==Timeline.Report).Select(p=>p.Id));
 if(candidates.Count>0)try{foreach(var p in Backup(get(Fallback),now))if(p.Kind==Timeline.Report&&candidates.Contains(p.Id)&&!result.Denied.Contains(p.Id)){result.Items.Add(p);result.Provider=NR+" + "+CR;}}catch(Exception){/* independent primary signal remains usable */}
 return result;}
 static bool Older(Book b,Bulletin src){return b.PrimaryRevisions!=null&&src.Revisions.Any(x=>b.PrimaryRevisions.ContainsKey(x.Key)&&b.PrimaryRevisions[x.Key]>x.Value);}
 internal static void Apply(Book b,Bulletin src,long now){if(src.Cached)return;var old=Timeline.Events(b);List<Post> rows;
 if(src.Primary){if(src.AsOf<b.NextAsOf||Older(b,src))return;if(b.PrimaryRevisions==null)b.PrimaryRevisions=new Dictionary<string,int>();foreach(var kv in src.Revisions)b.PrimaryRevisions[kv.Key]=kv.Value;b.NextAsOf=src.AsOf;b.PrimaryKnown=src.Known.ToList();b.PrimaryDenied=(b.PrimaryDenied??new List<string>()).Where(id=>!src.Known.Contains(id)).Concat(src.Denied).Distinct().ToList();
 // Keep sourced supplemental historical confirmations across polls; primary snapshot supersedes plans.
 rows=src.Items.Concat(old.Where(p=>(p.Provider==CR||p.Provider==NR&&!src.Known.Contains(p.Id))&&p.Kind==Timeline.Report&&!b.PrimaryDenied.Contains(p.Id)&&!src.Items.Any(q=>q.Kind==Timeline.Report&&q.Id==p.Id))).ToList();}
 else{var ban=new HashSet<string>(b.PrimaryDenied??new List<string>());var known=new HashSet<string>(b.PrimaryKnown??new List<string>());var fresh=src.Items.Where(p=>!ban.Contains(p.Id)&&!(known.Contains(p.Id)&&p.Kind==Timeline.Plan)).ToList();
 rows=old.Where(p=>!fresh.Any(q=>q.Id==p.Id&&q.Kind==p.Kind&&p.Provider!=NR)).Concat(fresh).ToList();}
 b.ResetEvents=Timeline.Dedup(rows);b.Notice=b.ResetEvents.OrderByDescending(p=>p.At).ThenByDescending(p=>p.Due).FirstOrDefault();b.NewsProvider=src.Provider;b.NewsChecked=now;
 }
}}
