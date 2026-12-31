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
 public Dictionary<string,Post> RolloutEvidence=new Dictionary<string,Post>(); public List<Post> Items=new List<Post>(); public HashSet<string> Known=new HashSet<string>(), Denied=new HashSet<string>();
 public Dictionary<string,long> LaterAnnouncements=new Dictionary<string,long>(); public HashSet<string> Supplemental=new HashSet<string>(); public Dictionary<string,int> Revisions=new Dictionary<string,int>(); public Dictionary<string,List<string>> Aliases=new Dictionary<string,List<string>>(); public HashSet<string> Withdrawn=new HashSet<string>(); public string Provider; public bool Primary,Cached; public long AsOf,LastEvidence;
}
internal static partial class Monitor {
 internal const string NR="NextReset", CR="codex-reset.com", Events="https://nextreset.org/api/v1/events.json", Fallback="https://codex-reset.com/api/feed";
 static readonly DateTime Zero=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
 static object Get(object x,string k){var d=x as Dictionary<string,object>;object o;return d!=null&&d.TryGetValue(k,out o)?o:null;}
 static string S(object x,string k){return Convert.ToString(Get(x,k),CultureInfo.InvariantCulture);}
 static object[] Arr(object x,string k){var a=Get(x,k) as object[];if(a==null)throw new InvalidDataException("Invalid "+k);return a;}
 static long Epoch(object x,string k){string str=S(x,k);DateTimeOffset d;if(str.Length<16||!Regex.IsMatch(str,@"(?:Z|[+-]\d\d:\d\d)$")||!DateTimeOffset.TryParse(str,CultureInfo.InvariantCulture,DateTimeStyles.None,out d))return 0;return (long)(d.UtcDateTime-Zero).TotalSeconds;}
 static string Id(object x){var m=Regex.Match(S(x,"sourceUrl"),@"^https://x\.com/thsottiaux/status/(\d{12,24})$");return m.Success?m.Groups[1].Value:null;}
 // A provider confirmation is not a Tibo post. Validate exact same-origin evidence path and independently linked announcement.
 static string SiteEvidence(object q,long at){if(at<=0)return null;string date=Zero.AddSeconds(at).ToString("yyyyMMdd",CultureInfo.InvariantCulture);return S(q,"sourceUrl")=="https://nextreset.org/codex-reset-"+date+".txt"?"nr:"+date:null;}
 internal static bool SafeLink(Post p){return p!=null&&p.Id!=null&&(Regex.IsMatch(p.Id,@"^\d{12,24}$")&&p.Link=="https://x.com/thsottiaux/status/"+p.Id||p.Precision=="provider-confirmed"&&Regex.IsMatch(p.Id,@"^nr:\d{8}$")&&p.Link=="https://nextreset.org/codex-reset-"+p.Id.Substring(3)+".txt");}
 internal static object ReadJson(string url){if(url!=Events&&url!=Fallback)throw new ArgumentException();ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
 var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=8000;req.ReadWriteTimeout=8000;req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;req.UserAgent="CodexMeter/0.6.14 (+https://github.com/Red-Nova-Inc/CodexMeter)";req.Accept="application/json";using(var response=req.GetResponse())using(var stream=response.GetResponseStream())using(var ms=new MemoryStream()){int n;byte[] buf=new byte[8192];while((n=stream.Read(buf,0,buf.Length))>0){if(ms.Length+n>2097152)throw new IOException("Feed too large");ms.Write(buf,0,n);}return Engine.Json().DeserializeObject(Encoding.UTF8.GetString(ms.ToArray()));}}
 static void Fresh(long at,long now){if(at==0||at>now+120||now-at>86400)throw new IOException("Stale or invalid snapshot");}
 internal static Bulletin Parse(object json,long now){if(S(json,"schemaVersion")!="1.0")throw new InvalidDataException("Unsupported schema");long asof=Epoch(json,"dataAsOf");Fresh(asof,now);
 var outp=new Bulletin{Primary=true,Provider=NR,AsOf=asof};var a=Arr(json,"events");var groups=new Dictionary<string,object>();var revisions=new Dictionary<string,int>();
 foreach(object e in a){string key=S(e,"eventId");int rev;if(key.Length==0||key.Length>128||!int.TryParse(S(e,"revision"),out rev)||rev<1)throw new InvalidDataException("Invalid event identity");
 if(!revisions.ContainsKey(key)||rev>revisions[key]){groups[key]=e;revisions[key]=rev;}}
 outp.Revisions=revisions;foreach(object e in groups.Values){string key=S(e,"eventId"),life=S(e,"lifecycle"),check=S(e,"verificationStatus");
 var evidence=Arr(e,"evidence");string linkId=Id(e);var ids=evidence.Select(Id).Where(x=>x!=null).ToList();if(linkId!=null)ids.Add(linkId);foreach(var q in evidence){string site=SiteEvidence(q,Epoch(q,"publishedAt"));if(site!=null)ids.Add(site);}outp.Aliases[key]=ids.Distinct().ToList();outp.Known.UnionWith(ids);if(S(e,"resetType")!="automatic_global")continue;foreach(var q in evidence){long stamp=Epoch(q,"publishedAt");if(Id(q)!=null&&S(q,"tier")=="primary"&&S(q,"verificationStatus")=="primary_verified"&&stamp<=now+120)outp.LastEvidence=Math.Max(outp.LastEvidence,stamp);}
 if(life=="retracted"||life=="cancelled"||life=="canceled"||check=="retracted"||check=="disputed"){outp.Withdrawn.Add(key);outp.Denied.UnionWith(ids);continue;}
 if(check=="primary_verified"&&(IsPlanState(life)||life=="expired_unconfirmed"||life=="rolling_out"||life=="confirmed"))foreach(var x in evidence.Where(q=>S(q,"tier")=="primary"&&S(q,"role")=="announcement"&&S(q,"verificationStatus")=="primary_verified"&&Id(q)!=null&&Epoch(q,"publishedAt")>=now-7*86400&&Epoch(q,"publishedAt")<=now+120)){outp.Supplemental.Add(Id(x));if(life=="confirmed"&&Epoch(e,"confirmedAt")>0&&Epoch(x,"publishedAt")>Epoch(e,"confirmedAt"))outp.LaterAnnouncements[Id(x)]=Epoch(e,"confirmedAt");}
 if(check!="primary_verified")continue; if(life=="rolling_out"||life=="expired_unconfirmed"||life=="confirmed"){var candidate=Rollout(e,evidence,key,revisions[key],now);if(candidate!=null)outp.RolloutEvidence[key]=candidate;}
 if(life=="rolling_out"){var roll=Rollout(e,evidence,key,revisions[key],now);if(roll!=null)outp.Items.Add(roll);continue;}
 if(IsPlanState(life)){var plan=Announcement(e,evidence,key,revisions[key],now);if(plan!=null)outp.Items.Add(plan);continue;}
 if(life!="confirmed")continue;
 long at=Epoch(e,"confirmedAt");if(at<=0||at>now+120)continue;
 var ev=evidence.FirstOrDefault(x=>S(x,"tier")=="primary"&&S(x,"verificationStatus")=="primary_verified"&&S(x,"role")=="confirmation"&&Id(x)!=null&&Epoch(x,"publishedAt")==at);
 bool siteConfirmed=false;if(ev==null&&evidence.Any(x=>S(x,"tier")=="primary"&&S(x,"role")=="announcement"&&S(x,"verificationStatus")=="primary_verified"&&Id(x)!=null&&Epoch(x,"publishedAt")>0&&Epoch(x,"publishedAt")<=at)){ev=evidence.FirstOrDefault(x=>S(x,"tier")=="primary"&&S(x,"role")=="confirmation"&&S(x,"verificationStatus")=="primary_verified"&&Epoch(x,"publishedAt")==at&&SiteEvidence(x,at)!=null&&S(x,"sourceUrl")==S(e,"sourceUrl"));siteConfirmed=ev!=null;}if(ev==null)continue;
 var p=PublicPost(e,ev,key,revisions[key],Timeline.Report);p.Precision=siteConfirmed?"provider-confirmed":"reported";if(siteConfirmed)p.Id=SiteEvidence(ev,at);
 outp.Items.Add(p);
 }return outp;}
 static List<Post> Backup(object j,long now){Fresh(Epoch(j,"fetched_at"),now);if(!(Get(j,"tweets") is object[]))throw new InvalidDataException("Invalid timeline");var list=Sources.ParseEvents(j,now);foreach(var p in list)p.Provider=CR;return list;}
 internal static bool ShouldPoll(long last,long now,bool requested){return last==0||now<last||now-last>=300;}
 internal static Bulletin Fetch(Book b,long now,Func<string,object> get,bool force=false,Func<string,string> getPage=null){if(!force&&b.NewsChecked>0&&now>=b.NewsChecked&&now-b.NewsChecked<300)return new Bulletin{Cached=true,Provider=b.NewsProvider};
 Bulletin result;try{result=Parse(get(Events),now);if(result.AsOf<b.NextAsOf||Older(b,result))throw new IOException("Regressive snapshot");}
 catch(Exception){var old=Backup(get(Fallback),now);return new Bulletin{Provider=CR,Items=old};}
 // A scheduled record can also confirm a previous plan in the very same post.
 // Supplement ONLY that distinct confirmation from matching primary evidence, not another source's schedule.
 foreach(var k in result.Withdrawn){List<string> oldIds;if(b.PrimaryAliases!=null&&b.PrimaryAliases.TryGetValue(k,out oldIds)&&oldIds!=null)result.Denied.UnionWith(oldIds);}var candidates=new HashSet<string>(result.Supplemental);candidates.ExceptWith(result.Denied);
 candidates.ExceptWith(result.Items.Where(p=>p.Kind==Timeline.Report).Select(p=>p.Id));
 try{var secondary=get(Fallback);var parsed=Backup(secondary,now);EnrichRolloutEstimates(result,secondary);foreach(var p in parsed)if(!result.Denied.Contains(p.Id)&&((candidates.Contains(p.Id)&&(p.Kind==Timeline.Report||p.Kind==Timeline.Plan&&p.Precision=="day"&&p.Due>now&&result.LaterAnnouncements.ContainsKey(p.Id)&&p.At>result.LaterAnnouncements[p.Id]))||(!result.Known.Contains(p.Id)&&!(b.PrimaryDenied??new List<string>()).Contains(p.Id)&&p.At>Math.Max(result.LastEvidence,now-3*86400L)&&p.At<=now&&(p.Kind==Timeline.Report||p.Kind==Timeline.Plan&&p.Due>now)))){result.Items.Add(p);result.Provider=NR+" + "+CR;}}catch(Exception){/* independent primary signal remains usable */}
 CrossConfirm(result,b,now,getPage);return result;}
 static bool Older(Book b,Bulletin src){return b.PrimaryRevisions!=null&&src.Revisions.Any(x=>b.PrimaryRevisions.ContainsKey(x.Key)&&b.PrimaryRevisions[x.Key]>x.Value);}
 internal static void Apply(Book b,Bulletin src,long now){if(src.Cached)return;var old=Timeline.Events(b);List<Post> rows;
 if(src.Primary){if(src.AsOf<b.NextAsOf||Older(b,src))return;if(b.PrimaryRevisions==null)b.PrimaryRevisions=new Dictionary<string,int>();foreach(var kv in src.Revisions)b.PrimaryRevisions[kv.Key]=kv.Value;b.NextAsOf=src.AsOf;if(b.PrimaryAliases==null)b.PrimaryAliases=new Dictionary<string,List<string>>();foreach(var kv in src.Aliases){List<string> past;if(!b.PrimaryAliases.TryGetValue(kv.Key,out past)||past==null)past=new List<string>();var merged=past.Concat(kv.Value).Distinct().ToList();b.PrimaryAliases[kv.Key]=merged;src.Known.UnionWith(merged);if(src.Withdrawn.Contains(kv.Key))src.Denied.UnionWith(merged);}foreach(var row in old.Where(x=>!string.IsNullOrEmpty(x.EventId)&&src.Withdrawn.Contains(x.EventId))){src.Denied.Add(row.Id);src.Known.Add(row.Id);}b.PrimaryKnown=src.Known.ToList();b.PrimaryDenied=(b.PrimaryDenied??new List<string>()).Where(id=>!src.Known.Contains(id)).Concat(src.Denied).Distinct().ToList();
 // Keep sourced supplemental historical confirmations across polls; primary snapshot supersedes plans.
 rows=src.Items.Where(p=>!src.Denied.Contains(p.Id)).Concat(old.Where(p=>(p.Provider==CR||p.Provider==NR&&!src.Known.Contains(p.Id)&&!src.Revisions.ContainsKey(p.EventId??""))&&p.Kind==Timeline.Report&&!b.PrimaryDenied.Contains(p.Id)&&!(p.Provider==CR&&src.Known.Contains(p.Id)&&!src.Supplemental.Contains(p.Id))&&!src.Items.Any(q=>q.Kind==Timeline.Report&&q.Id==p.Id))).ToList();}
 else{var ban=new HashSet<string>(b.PrimaryDenied??new List<string>());var known=new HashSet<string>(b.PrimaryKnown??new List<string>());var fresh=src.Items.Where(p=>!ban.Contains(p.Id)&&!known.Contains(p.Id)).ToList();
 rows=old.Where(p=>!fresh.Any(q=>q.Id==p.Id&&q.Kind==p.Kind&&p.Provider!=NR)).Concat(fresh).ToList();}
 if(src.Primary)RetainCrossConfirmations(src,old,rows);b.ResetEvents=Timeline.Dedup(rows);b.Notice=b.ResetEvents.OrderByDescending(p=>p.At).ThenByDescending(p=>p.Due).FirstOrDefault();b.NewsProvider=src.Provider;b.NewsChecked=now;
 }
}}
