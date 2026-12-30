using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace Meter {internal static partial class Monitor {
 static bool IsPlanState(string life){return life=="scheduled"||life=="announced";}
 static object Evidence(object[] evidence,string role,long now){return evidence.Where(q=>S(q,"tier")=="primary"&&S(q,"role")==role&&S(q,"verificationStatus")=="primary_verified"&&Id(q)!=null&&Epoch(q,"publishedAt")>0&&Epoch(q,"publishedAt")<=now+120).OrderByDescending(q=>Epoch(q,"publishedAt")).FirstOrDefault();}
 static Post PublicPost(object e,object ev,string key,int rev,string kind){var plans=Get(e,"affectedPlans") as object[];
 return new Post{Kind=kind,Id=Id(ev),Link=S(ev,"sourceUrl"),At=Epoch(ev,"publishedAt"),Provider=NR,EventId=key,Revision=rev,Scope=plans!=null&&plans.Length==1&&String.Equals(Convert.ToString(plans[0]),"Plus",StringComparison.OrdinalIgnoreCase)?"Plus":null};}
 static Post Rollout(object e,object[] evidence,string key,int rev,long now){var ev=Evidence(evidence,"rollout",now);if(ev==null||Epoch(ev,"publishedAt")<Epoch(e,"announcementAt"))return null;var p=PublicPost(e,ev,key,rev,Timeline.Roll);p.Precision="rollout";
 // expectedAt and targetWindowText describe the initial schedule, NOT necessarily the rollout deadline.
 return p;}
 static Post Announcement(object e,object[] evidence,string key,int rev,long now){var ev=Evidence(evidence,"announcement",now);if(ev==null)return null;var p=PublicPost(e,ev,key,rev,Timeline.Plan);
 string w=S(e,"targetWindowText").Trim(),day=S(e,"targetDay");long due=Epoch(e,"expectedAt");DateTime calendarDay;var ci=CultureInfo.InvariantCulture;
 bool dayOnly=!Regex.IsMatch(w,@"\d{1,2}\s*(?::\d\d|[ap]m)|\b(?:noon|midnight|EOD)\b",RegexOptions.IgnoreCase);
 if(dayOnly&&w!=""){var pac=TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");if(!DateTime.TryParseExact(day,"yyyy-MM-dd",ci,DateTimeStyles.None,out calendarDay)){
 if(!String.Equals(w,"tomorrow",StringComparison.OrdinalIgnoreCase)&&!String.Equals(w,"today",StringComparison.OrdinalIgnoreCase))calendarDay=DateTime.MinValue;
 else calendarDay=TimeZoneInfo.ConvertTimeFromUtc(Zero.AddSeconds(p.At),pac).Date.AddDays(String.Equals(w,"tomorrow",StringComparison.OrdinalIgnoreCase)?1:0);}
 if(calendarDay!=DateTime.MinValue){var end=DateTime.SpecifyKind(calendarDay.Date.AddDays(1),DateTimeKind.Unspecified);p.Due=(long)(TimeZoneInfo.ConvertTimeToUtc(end,pac)-Zero).TotalSeconds-1;p.Precision="day";p.DayLabel=calendarDay.ToString("yyyy-MM-dd",ci)+" PT";return p.Due>now?p:null;}}
 if(due>0){if(due<=now||due<p.At)return null;p.Due=due;p.Precision=Regex.IsMatch(w,@"\b(?:by|before|EOD)\b",RegexOptions.IgnoreCase)?"by":"at";return p;}
 if(now-p.At>=86400)return null;p.Precision="pending";return p;}
 // Optional enrichment requires a fresh backup, identical post ID, permalink and timestamp, a live
 // global reset event (not an operator backfill), and an explicit, plausible structured deadline.
 static void EnrichRolloutEstimates(Bulletin bulletin,object secondary){var events=Get(secondary,"events") as object[];if(events==null)return;
 foreach(var p in bulletin.Items.Where(p=>p.Kind==Timeline.Roll)){var times=new HashSet<long>();foreach(var r in events){if(S(r,"id")!=p.Id||S(r,"url")!=p.Link||S(r,"scope")!="global"||S(r,"type")!="reset"||S(r,"group")!="reset"||S(r,"source")!="live"||Epoch(r,"announced_at")!=p.At)continue; var window=Get(r,"official_window");long end=Epoch(window,"end_at");if(end>p.At&&end<=p.At+86400)times.Add(end);}if(times.Count==1)p.Due=times.First();}}
}}
