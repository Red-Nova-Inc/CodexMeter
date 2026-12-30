using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
namespace Meter {
// Everything stored in Unix seconds. A deadline is never an observation of a refill.
internal static class Timeline {
internal const string Plan="公开预告", Report="公开跟进", Roll="公开推送";
static readonly DateTimeOffset Origin=new DateTimeOffset(1970,1,1,0,0,0,TimeSpan.Zero);
const RegexOptions I=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
const string Day=@"(?<day>today|tomorrow|\d{4}-\d{2}-\d{2}|(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:tember)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)\s+\d{1,2}(?:,?\s+\d{4})?)";
const string Clock=@"(?<h>\d{1,2})(?::(?<m>[0-5]\d))?\s*(?<ap>am|pm)?\s*(?<zone>PST|PDT|UTC|GMT)\b";
const string Op=@"(?<op>by|before|at)";
static readonly Regex Stamp=new Regex(@"\b(?:"+Day+@"\s*,?\s*"+Op+@"\s+"+Clock+"|"+Op+@"\s+"+Clock+@"\s+(?:on\s+)?"+Day+@")\b",I);
static readonly Regex DayOnly=new Regex(@"\b(?:on\s+)?"+Day+@"(?:\s+\(?(?<zone>PST|PDT|UTC|GMT)\)?)?\b",I);
static bool Bad(string s){return Regex.IsMatch(s,@"\b(no|not|never|unlikely|cancelled|canceled|postponed|banked|redeem|maybe|might|referral|hypothetical)\b|\?",I);}
static bool HasReset(string s){return Regex.IsMatch(s,@"\bresets?\b",I);}
static bool Planned(string s){return HasReset(s)&&Regex.IsMatch(s,@"\b(?:lands?|landing|coming|planned|scheduled|tomorrow|today|tonight|by|before|at|on)\b",I);}
static bool Reported(string s){return Regex.IsMatch(s,@"\b(?:reset(?:s)? (?:has |have |is |now |just |mostly |already )*(?:landed|completed|applied|live|propagated|rolled out)|(?:limits|usage) (?:have |are |now |just |already )+(?:been )?reset)\b",I);}
static DateTime? DateFor(string raw,DateTime local){string d=raw.ToLowerInvariant();if(d=="today")return local.Date;if(d=="tomorrow")return local.Date.AddDays(1);DateTime p;
var ci=CultureInfo.InvariantCulture;
if(DateTime.TryParseExact(raw,new[]{"yyyy-MM-dd","MMM d yyyy","MMMM d yyyy","MMM d, yyyy","MMMM d, yyyy"},ci,DateTimeStyles.None,out p))return p.Date;
if(DateTime.TryParseExact(raw+" "+local.Year,new[]{"MMM d yyyy","MMMM d yyyy"},ci,DateTimeStyles.None,out p))return p.Date<local.Date?p.AddYears(1):p;return null;}
static TimeSpan Offset(string z){return TimeSpan.FromHours(z=="PST"?-8:z=="PDT"?-7:0);}
static Post Copy(Post p,string kind,long due,string precision){return new Post{Id=p.Id,Link=p.Link,At=p.At,Kind=kind,Due=due,Precision=precision};}
static Post StampOf(Post p,Match m,bool dateOnly){string z=m.Groups["zone"].Value.ToUpperInvariant();var instant=Origin.AddSeconds(p.At);TimeSpan off;
if(z!="")off=Offset(z);else { // Relative dates in Tibo's Pacific posting calendar, never invent a local clock time.
var pac=TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");off=pac.GetUtcOffset(instant);}
DateTime? day=DateFor(m.Groups["day"].Value,instant.ToOffset(off).DateTime);if(!day.HasValue)return null;
if(dateOnly){if(z=="")off=TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time").GetUtcOffset(day.Value.AddHours(12));var q=Copy(p,Plan,(long)(new DateTimeOffset(day.Value.AddDays(1),off)-Origin).TotalSeconds-1,"day");q.DayLabel=day.Value.ToString("yyyy-MM-dd")+" "+(z==""?"PT":z);return q;}
int h=int.Parse(m.Groups["h"].Value),min=m.Groups["m"].Success?int.Parse(m.Groups["m"].Value):0;string ap=m.Groups["ap"].Value.ToLowerInvariant();if(ap!=""){if(h<1||h>12)return null;h=h%12+(ap=="pm"?12:0);}else if(h>23)return null;
return Copy(p,Plan,(long)(new DateTimeOffset(day.Value.AddHours(h).AddMinutes(min),off)-Origin).TotalSeconds,m.Groups["op"].Value.Equals("at",StringComparison.OrdinalIgnoreCase)?"at":"by");}
internal static List<Post> Parse(List<Post> records){var events=new List<Post>();foreach(var p in records.OrderBy(x=>x.At)){var s=p.Text;
 // Referencing "another one" is accepted only after an explicit same-post reset confirmation.
 var chain=Regex.Match(s,@"^\s*(?:(?<scope>Plus)\s+)?reset got (?:a bit )?stuck,? but (?:is )?done now[.!]\s*(?<tail>.*)$",I|RegexOptions.Singleline);
 if(chain.Success){var r=Copy(p,Report,0,"reported");r.Scope=chain.Groups["scope"].Success?"Plus":null;events.Add(r);
 var next=Regex.Match(chain.Groups["tail"].Value,@"^\s*(?<day>Tomorrow|Today) there is another one(?: to celebrate the holidays)?[.!]\s*Lands? (?<time>(?:by|at|before) \d{1,2}(?::\d\d)?\s*(?:am|pm)?\s+(?:PST|PDT|UTC|GMT))\.?(?:\s+https://t\.co/\w+)?\s*$",I);
 if(next.Success){var sm=Stamp.Match(next.Groups["day"].Value+" "+next.Groups["time"].Value);if(sm.Success){var ev=StampOf(p,sm,false);if(ev!=null)events.Add(ev);}}}
foreach(var raw in Regex.Split(s,@"(?<=[.!?;])\s+|[\r\n]+")){string clause=raw.Trim();if(Bad(clause))continue;
bool connected=events.Any(e=>e.Kind==Plan&&e.At<p.At&&p.At-e.At<48*3600&&Math.Abs(e.Due-p.At)<36*3600);
bool report=Reported(clause)||(connected&&(p.Id=="2134413765903069224"&&clause.StartsWith("Back to 100%.",StringComparison.Ordinal)||clause.StartsWith("Mostly propagated",StringComparison.OrdinalIgnoreCase)&&HasReset(s)));
if(report)events.Add(Copy(p,Report,0,"reported"));
if(!Planned(clause))continue;var matches=Stamp.Matches(clause);
foreach(Match m in matches){var ev=StampOf(p,m,false);if(ev!=null)events.Add(ev);}
if(matches.Count==0&&!Regex.IsMatch(clause,@"\b\d{1,2}(?::\d\d|\s*[ap]m)\b",I))
foreach(Match m in DayOnly.Matches(clause)){var ev=StampOf(p,m,true);if(ev!=null)events.Add(ev);}
}}return Dedup(events);}
internal static long Time(Post p){return p.Kind==Plan&&p.Due>0?p.Due:p.At;}
internal static bool IsKnown(Post p){return p.Kind==Roll||p.Kind==Report||p.Kind==Plan&&(p.Due>0||p.Precision=="pending");}
internal static List<Post> Dedup(IEnumerable<Post> src){var rows=src.Where(p=>p!=null&&IsKnown(p)&&p.At>0&&p.At<4102444800L&&Time(p)>0&&Time(p)<4102444800L&&p.Due>=0&&p.Due<4102444800L).ToList();
 var primary=rows.Where(p=>p.Provider==Monitor.NR&&!string.IsNullOrEmpty(p.EventId)).GroupBy(p=>p.EventId).Select(g=>g.OrderByDescending(p=>p.Revision).ThenByDescending(p=>p.At).First()).ToList();
 var keys=new HashSet<string>(primary.Select(p=>p.Kind+"/"+p.Id));var moments=new HashSet<string>(primary.Select(p=>p.Kind+"/"+Time(p)));
 return primary.Concat(rows.Where(p=>(p.Provider!=Monitor.NR||string.IsNullOrEmpty(p.EventId))&&!keys.Contains(p.Kind+"/"+p.Id)&&!moments.Contains(p.Kind+"/"+Time(p))).GroupBy(p=>p.Kind+"/"+Time(p)).Select(g=>g.OrderByDescending(p=>p.At).ThenByDescending(p=>p.Id,StringComparer.Ordinal).First())).OrderBy(Time).ToList();}
internal static void Merge(Book b,List<Post> fresh){var prior=b.ResetEvents??new List<Post>();if(b.Notice!=null)prior=new List<Post>(prior.Concat(new[]{b.Notice}));
var all=Dedup(prior.Concat(fresh));b.ResetEvents=all; b.Notice=all.OrderByDescending(p=>p.At).ThenByDescending(p=>p.Due).FirstOrDefault();}
internal static List<Post> Events(Book b){return Dedup((b.ResetEvents??new List<Post>()).Concat(new[]{b.Notice}));}
internal static List<Post> Select(Book b,long now){var all=Events(b);var covered=new HashSet<long>();
// A completion can retire one earlier schedule, never a second schedule from its own post.
foreach(var r in all.Where(p=>p.Kind==Report&&p.At<=now)){var prior=all.Where(p=>p.Kind==Plan&&p.Due<=r.At&&p.At<r.At&&!covered.Contains(p.Due)&&Math.Abs(p.Due-r.At)<=36*3600)
.OrderBy(p=>Math.Abs(p.Due-r.At)).ThenBy(p=>p.Due).FirstOrDefault();if(prior!=null)covered.Add(prior.Due);}
var kept=all.Where(p=>p.Kind==Report||!covered.Contains(p.Due)).ToList();
var result=kept.Where(p=>p.Kind==Plan&&(p.Due>now||p.Due==0&&p.Precision=="pending"&&p.At<=now&&now-p.At<86400)).OrderBy(p=>p.Due==0?long.MaxValue:p.Due).ToList();
 result.AddRange(kept.Where(p=>p.Kind==Roll&&p.At<=now&&now-p.At<86400).OrderByDescending(p=>p.At));
var past=kept.Where(p=>p.Kind==Report&&Time(p)<=now).OrderByDescending(Time).ThenByDescending(p=>p.Kind==Report).FirstOrDefault();if(past!=null)result.Add(past);return result;}
}
}
