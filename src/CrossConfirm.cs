using System;
using System.Linq;
using System.Net;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Collections.Generic;
namespace Meter {
internal static partial class Monitor {
 internal const string NRPage="https://nextreset.org/", CRPage="https://codex-reset.com/";
 internal const string WebConfirmed="cross-confirmed";
 static readonly RegexOptions PageFlags=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.Singleline;
 static Match PageMatch(string s,string pattern){return Regex.Match(s??"",pattern,PageFlags,TimeSpan.FromMilliseconds(200));}
 static long PageTime(string s,long now){
  DateTimeOffset d;
  if(!PageMatch(s,@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d+)?(?:Z|[+-]\d\d:\d\d)$").Success||
    !DateTimeOffset.TryParse(s,CultureInfo.InvariantCulture,DateTimeStyles.None,out d))return 0;
  long at=(long)(d.UtcDateTime-Zero).TotalSeconds; return at>0&&at<=now?at:0;
 }
 internal static string ReadPage(string url){
  if(url!=NRPage&&url!=CRPage)throw new ArgumentException();
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.Timeout=5000;req.ReadWriteTimeout=5000;req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;
  req.UserAgent="CodexMeter/0.6.14 (+https://github.com/Red-Nova-Inc/CodexMeter)";req.Accept="text/html";
  using(var response=req.GetResponse())using(var stream=response.GetResponseStream())using(var ms=new MemoryStream()){
   int n;byte[] buf=new byte[8192];while((n=stream.Read(buf,0,buf.Length))>0){if(ms.Length+n>1048576)throw new IOException("Page too large");ms.Write(buf,0,n);}
   return Encoding.UTF8.GetString(ms.ToArray());
  }
 }
 // Use only the visible latest-completed card. Never infer a completion from a scheduled date,
 // an expired API event, a tweet's keyword, or the site's calendar in its display time zone.
 internal static Tuple<string,long> ParseNextPage(string h,long now){
  var card=PageMatch(h,@"<section\b[^>]*\baria-labelledby\s*=\s*[""']last-title[""'][^>]*>(?<body>.*?)</section>");
  if(!card.Success)return null;string body=card.Groups["body"].Value;
  if(!PageMatch(body,@"\bCompletion reported\b").Success||!PageMatch(body,@"\bglobal reset is recorded as complete\b").Success)return null;
  var time=PageMatch(body,@"<time\b[^>]*\bdatetime\s*=\s*[""'](?<at>[^""']+)[""']");
  var href=PageMatch(body,@"<a\b[^>]*\bhref\s*=\s*[""']https://x\.com/thsottiaux/status/(?<id>\d{12,24})[""']");
  if(!time.Success||!href.Success)return null;long at=PageTime(time.Groups["at"].Value,now);
  return at>0?Tuple.Create(href.Groups["id"].Value,at):null;
 }
 internal static long ParseBackupPage(string h,long now){
  var card=PageMatch(h,@"<div\b[^>]*\bid\s*=\s*[""']reset-since[""'][^>]*\bdata-reset-at\s*=\s*[""'](?<at>[^""']+)[""'][^>]*>");
  if(!card.Success)return 0;
  // Restrict validation to the immediate hero block, not a historical calendar or article.
  string part=h.Substring(card.Index,Math.Min(4000,h.Length-card.Index));
  var time=PageMatch(part,@"<time\b[^>]*\bid\s*=\s*[""']reset-since-abs[""'][^>]*\bdatetime\s*=\s*[""'](?<at>[^""']+)[""']");
  if(!time.Success||!PageMatch(part,@"\blatest verified global reset\b").Success)return 0;
  long a=PageTime(card.Groups["at"].Value,now), b=PageTime(time.Groups["at"].Value,now);
  return a==b?a:0;
 }
 internal static void CrossConfirm(Bulletin result,Book previous,long now,Func<string,string> getPage){
  if(getPage==null||result==null||!result.Primary)return;
  long latest=result.Items.Where(p=>p.Kind==Timeline.Report).Select(p=>p.At).DefaultIfEmpty(0).Max();
  var candidates=result.RolloutEvidence.Values.Where(p=>!result.Denied.Contains(p.Id)&&!result.Withdrawn.Contains(p.EventId)&&p.At>latest&&p.At>=now-7*86400L&&p.At<=now&&
   !Timeline.Events(previous).Any(old=>old.Kind==Timeline.Report&&old.Precision==WebConfirmed&&old.Id==p.Id&&old.At==p.At&&old.EventId==p.EventId)).ToList();
  if(candidates.Count==0)return;
  try{
   var a=ParseNextPage(getPage(NRPage),now);if(a==null)return;
   var matches=candidates.Where(p=>p.Id==a.Item1&&p.At==a.Item2).ToArray();
   if(matches.Length!=1||ParseBackupPage(getPage(CRPage),now)!=a.Item2)return;
   var p2=matches[0];result.Items.RemoveAll(x=>x.EventId==p2.EventId&&x.Kind!=Timeline.Report);
   result.Items.Add(new Post{Id=p2.Id,Link=p2.Link,At=p2.At,Kind=Timeline.Report,Precision=WebConfirmed,Provider=NR,EventId=p2.EventId,Revision=p2.Revision,Scope=p2.Scope});
   result.Provider=NR+" + "+CR;
  }catch(Exception){/* A page outage or changed layout never turns a candidate into a confirmation. */}
 }
 static void RetainCrossConfirmations(Bulletin src,List<Post> previous,List<Post> rows){
  foreach(var p in previous.Where(x=>x.Kind==Timeline.Report&&x.Precision==WebConfirmed)){
   if(src.Denied.Contains(p.Id)||src.Withdrawn.Contains(p.EventId)||rows.Any(x=>x.Kind==Timeline.Report&&x.EventId==p.EventId))continue;
   Post current;bool unchanged=src.RolloutEvidence.TryGetValue(p.EventId,out current)&&current.Id==p.Id&&current.At==p.At;
   // A revised event without the same rollout evidence is a correction, not a transient outage.
   if(!unchanged&&src.Revisions.ContainsKey(p.EventId))continue;
   rows.RemoveAll(x=>x.EventId==p.EventId&&x.Kind!=Timeline.Report);
   rows.Add(p);if(src.Provider==NR)src.Provider=NR+" + "+CR;
  }
 }
}
}