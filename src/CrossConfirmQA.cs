using System;using System.Linq;using System.Collections.Generic;
namespace Meter {internal static class CrossConfirmQA {
 static void OK(bool b,string why){if(!b)throw new Exception("cross-confirm: "+why);}
 static long At(string s){return (long)(DateTimeOffset.Parse(s).UtcDateTime-new DateTime(1970,1,1)).TotalSeconds;}
 const string id="2138086935554113935",published="2026-12-30T01:37:03.000Z",nowTxt="2026-12-31T04:30:41.452Z",url="https://x.com/thsottiaux/status/"+id;
 static object Snapshot(string state,int revision=3){return Engine.Json().DeserializeObject(Engine.Json().Serialize(new{schemaVersion="1.0",dataAsOf=nowTxt,events=new[]{new{eventId="event-one",revision=revision,resetType="automatic_global",lifecycle=state,verificationStatus="primary_verified",announcementAt="2026-12-29T00:58:05Z",sourceUrl=url,evidence=new[]{new {tier="primary",role="rollout",verificationStatus="primary_verified",publishedAt=published,sourceUrl=url}}}}}));}
 static string Next(string date,string source){return "<section aria-labelledby='last-title'><time datetime='"+date+"'>5:37 PM</time><span>Original post time · Completion reported</span><a href='"+source+"'>Original source</a><p>The global reset is recorded as complete based on the confirmation received.</p></section>";}
 static string Backup(string date){return "<div id='reset-since' data-reset-at='"+date+"'><p>The latest verified global reset was 27 hours ago.</p><time id='reset-since-abs' datetime='"+date+"'>UTC</time></div>";}
 internal static void Run(){long now=At(nowTxt);var b=new Book();var expired=Monitor.Parse(Snapshot("expired_unconfirmed"),now);
 OK(expired.Items.Count==0&&expired.RolloutEvidence.Count==1,"API expiry not completion");
 Func<string,string> page=u=>u==Monitor.NRPage?Next(published,url):Backup(published);
 Monitor.CrossConfirm(expired,b,now,page);Monitor.Apply(b,expired,now);
 var record=Timeline.Select(b,now).Single();OK(record.Id==id&&record.At==At(published)&&record.Precision==Monitor.WebConfirmed,"two pages same UTC time and primary rollout identity");
 OK(record.At==At("2026-12-30T09:37:03+08:00"),"Beijing date");
 var old=b;Monitor.Apply(old,Monitor.Parse(Snapshot("expired_unconfirmed"),now),now);OK(Timeline.Select(old,now).Single().Id==id,"transient page outage retains validated confirmation");
 var rolled=Monitor.Parse(Snapshot("rolling_out",4),now);Monitor.Apply(old,rolled,now);OK(Timeline.Select(old,now).Single().Kind==Timeline.Report,"rolling state does not regress known confirmation");
 var retract=Monitor.Parse(Snapshot("retracted",5),now);Monitor.CrossConfirm(retract,old,now,page);Monitor.Apply(old,retract,now);OK(Timeline.Select(old,now).Count==0,"explicit retraction wins");
 foreach(var bad in new Func<string,string>[] {u=>u==Monitor.NRPage?Next(published,url):Backup("2026-12-29T00:00:00Z"),u=>u==Monitor.NRPage?Next(published,"https://x.com/thsottiaux/status/2137714741552595054"):Backup(published),u=>u==Monitor.NRPage?Next(published,url).Replace("Completion reported","Announced"):Backup(published),u=>u==Monitor.NRPage?Next(published,url):"",u=>{throw new System.IO.IOException();}}){
 var candidate=Monitor.Parse(Snapshot("expired_unconfirmed"),now);Monitor.CrossConfirm(candidate,new Book(),now,bad);OK(candidate.Items.Count==0,"mismatch / outage cannot promote");
 }
 OK(Monitor.ParseNextPage(Next("2027-01-01T00:00:00Z",url),now)==null,"future timestamp rejected");
 OK(Monitor.ParseBackupPage(Backup(published).Replace("latest verified global reset","next forecast"),now)==0,"forecast rejected");
 Console.WriteLine("PASS 13 cross-confirm assertions");}
}}