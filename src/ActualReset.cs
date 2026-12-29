using System;using System.Collections.Generic;using System.Globalization;using System.Linq;
namespace Meter {
// The window that matters here is weekly. A scheduled boundary, public post, or a short-window rebound alone is never a local observation.
internal static class ActualReset {
 const long Week=7*86400L, MaxGap=2*3600L, Echo=30*60L;
 internal static bool SameIdentity(Sample a,Sample b){return a!=null&&b!=null&&!String.IsNullOrEmpty(a.AccountTag)&&a.AccountTag==b.AccountTag&&a.Plan==b.Plan&&a.Windows==b.Windows;}
 static bool Valid(Sample s){return s!=null&&!s.AppHistorical&&Windows.W(s)&&(s.Invalid&2)==0&&s.Week>=0&&s.Week<=100&&s.At>0&&s.WeekEnd>=s.At-120&&s.WeekEnd<=s.At+Week+600;}
 internal static bool Candidate(Sample a,Sample b){if(!Valid(a)||!Valid(b)||a.Plan!=b.Plan||a.Windows!=b.Windows||a.At>=b.At||b.At-a.At>MaxGap||b.WeekEnd<=b.At||b.Week<=a.Week||a.WeekEnd<=a.At-120)return false;
 bool due=a.WeekEnd<=b.At+5&&a.WeekEnd>=a.At-5;
 // A simultaneous new week end backs a near-full rebound even if consumption has already resumed.
 bool newWeek=b.WeekEnd>=b.At+Week-MaxGap-180&&b.WeekEnd>a.WeekEnd+120;
 return due?newWeek&&(b.Week>=95||b.Week-a.Week>=5):
   (a.WeekEnd>b.At+5&&((newWeek&&b.Week>=95&&b.Week-a.Week>=2)||(Math.Abs(a.WeekEnd-b.WeekEnd)<=120&&b.Week>=99&&b.Week-a.Week>=5)));
 }
 static void Clear(Book b){b.ActualFrom=b.ActualTo=0;b.ActualLegacy=false;b.PendingLo=b.PendingHi=null;}
 static void Put(Book b,Sample a,Sample s,bool legacy){if(b.ActualTo>0&&s.At-b.ActualTo<=Echo)return;b.ActualFrom=a.At;b.ActualTo=s.At;b.ActualLegacy=legacy;}
 static bool LegacyTail(Sample old,Sample s){return Valid(old)&&Valid(s)&&old.At<=s.At&&s.At-old.At<=MaxGap&&String.IsNullOrEmpty(old.AccountTag)&&s.Plan==old.Plan&&s.Windows==old.Windows&&Math.Abs(old.WeekEnd-s.WeekEnd)<=180&&Math.Abs(old.Week-s.Week)<=3;}
 internal static void Accept(Book b,Sample a,Sample s){if(s==null||String.IsNullOrEmpty(s.AccountTag)){b.ActualHidden=true;b.PendingLo=b.PendingHi=null;return;}
 b.ActualHidden=false;if(b.ActualOwner!=s.AccountTag||b.ActualPlan!=s.Plan){Clear(b);b.ActualOwner=s.AccountTag;b.ActualPlan=s.Plan;
 if(!b.LegacyChecked&&LegacyTail(a,s)){BackfillLegacy(b,s);}
 b.LegacyChecked=true;}
 if(!Valid(s)){b.PendingLo=b.PendingHi=null;return;}
 if(SameIdentity(a,s))Observe(b,a,s,false);else b.PendingLo=b.PendingHi=null;
 }
 static void Observe(Book b,Sample a,Sample s,bool legacy){
 if(b.PendingHi!=null){var hi=b.PendingHi;var lo=b.PendingLo;
 if(s.At<=hi.At||s.At-hi.At>15*60||s.Plan!=hi.Plan||s.AccountTag!=hi.AccountTag){b.PendingLo=b.PendingHi=null;}
 else if(s.Week>=Math.Max(lo.Week+1,hi.Week-4)&&Math.Abs(s.WeekEnd-hi.WeekEnd)<=s.At-hi.At+120){Put(b,lo,hi,legacy);b.PendingLo=b.PendingHi=null;return;}}
 if(b.PendingHi==null&&Candidate(a,s)){b.PendingLo=a;b.PendingHi=s;}
 }
 static void BackfillLegacy(Book b,Sample s){
 // No identity in old releases. Label matches as unverified until they are superseded by tagged live readings.
 var hist=b.History;int start=hist.Count;while(start>0){Sample p=hist[start-1];if(!Valid(p)||!String.IsNullOrEmpty(p.AccountTag)||p.Plan!=s.Plan||p.Windows!=s.Windows||s.At-p.At>2*86400L||start<hist.Count&&(hist[start].At<=p.At||hist[start].At-p.At>MaxGap))break;start--;}
 for(int i=start+1;i<hist.Count;i++)Observe(b,hist[i-1],hist[i],true);b.PendingLo=b.PendingHi=null;
 }
 static string Time(long t,string fmt){return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(t).ToLocalTime().ToString(fmt,CultureInfo.InvariantCulture);}
 internal static string Line(Book b){string prefix=Ui.English?"Last actual reset: ":"上一次实际重置于：";if(b.ActualHidden||b.ActualTo<=0)return prefix+(Ui.English?"not observed":"尚未观测到");return prefix+(Ui.English?"~":"约")+Time(b.ActualTo,"MM-dd HH:mm")+(b.ActualLegacy?(Ui.English?" (unverified)":"（旧记录，账号未核）"):"");}
 internal static string Detail(Book b){if(b.ActualHidden||b.ActualTo<=0)return Ui.English?"Account time comes from a weekly quota refill, not a Tibo post.":"实际时间只看周额度回升，不取公告或5小时倒计时。";
 string range=Time(b.ActualFrom,"MM-dd HH:mm:ss")+" – "+Time(b.ActualTo,"MM-dd HH:mm:ss");return (Ui.English?"Weekly balance rose (local time): ":"本地时间，周额度回升区间：")+range+(b.ActualLegacy?(Ui.English?" · legacy device readings, account not verified":" · 旧版本机记录，账号未核验"):"")+(Ui.English?"; cause unknown.":"；原因未知。");}
}}
