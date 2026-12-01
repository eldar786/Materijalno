using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Materijalno.Model.EntityModels;
using Materijalno.Model.Services;
using Materijalno.ViewModel;
using Microsoft.EntityFrameworkCore;

// Real new/next/edit transfer saves. All test writes ALWAYS roll back.
public static class TransferDateChecks
{
    static string work;static int checks;static readonly List<object> cases=new List<object>();
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static void Save(string file,object value)=>File.WriteAllText(Path.Combine(work,file),new JavaScriptSerializer().Serialize(value));
    static DataTable Read(DbConnection c,DbTransaction tx,string sql){using(var cmd=c.CreateCommand()){cmd.Transaction=tx;cmd.CommandText=sql;cmd.CommandTimeout=90;using(var r=cmd.ExecuteReader()){var t=new DataTable();t.Load(r);return t;}}}
    static Dictionary<string,string> Hashes(){
        var result=new Dictionary<string,string>();using(var db=new materijalno_knjigovodstvoContext()){
            var c=db.Database.GetDbConnection();c.Open();
            foreach(string table in new[]{"mat","inv","nalmat","material_document","document_counter","app_settings","financial_batch","financial_export_log","year_close","tabela_materijala","sifarnik_skladista","sifarnik_konta","sifarnik_materijal_skladiste_konto"}){
                string order=table=="document_counter"?"name,book_year":table=="app_settings"?"key_name":"id";
                var value=Read(c,null,"SELECT CONVERT(nvarchar(max),(SELECT * FROM dbo.["+table+"] ORDER BY "+order+" FOR XML RAW,BINARY BASE64))").Rows[0][0];
                using(var sha=SHA256.Create())result[table]=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value==DBNull.Value?"":(string)value))).Replace("-","");
            }
        }return result;
    }
    static Func<materijalno_knjigovodstvoContext> Factory(DbConnection c,DbTransaction tx)=>()=>{
        var db=new materijalno_knjigovodstvoContext(new DbContextOptionsBuilder<materijalno_knjigovodstvoContext>().UseSqlServer(c).Options);db.Database.UseTransaction(tx);return db;
    };
    static Mat Input(MaterialPostingService service,int from,int to,DateTime day,DateTime? datnar,string number=null,int line=1){
        var row=MaterialPostingService.CreateTransferDraft();row.Ident="13";row.Kljnaz=from;row.Kljnaz1=to;row.Datun=day;row.Datnar=datnar;
        row.Brfak=number??service.ReserveDocumentNumber("M",service.ActiveYear());row.Brdok="DATNAR TEST";row.Kolic=1;row.Redbr=line;return row;
    }
    static List<Mat> Pair(Func<materijalno_knjigovodstvoContext> create,Mat saved,DateTime expected,string name){
        using(var db=create()){
            var pair=db.Mat.AsNoTracking().Where(m=>m.TransferPairId==saved.TransferPairId).OrderBy(m=>m.Id).ToList();
            Check(pair.Count==2,"Both transfer records saved");
            foreach(var row in pair){Check(row.Datun==expected.Date,"DATUN keeps the selected date");Check(row.Datnar==row.Datun,"DATNAR equals DATUN in SQL "+name);}
            Check(pair.Sum(m=>m.Kolic)==0&&pair.Sum(m=>m.Vrijed)==0,"Date normalization keeps quantity/value pair balanced");
            Check(pair[0].Nc==pair[1].Nc,"Both transfer sides keep the same NC");
            cases.Add(new{Name=name,Date=expected.ToString("yyyy-MM-dd"),Rows=pair.Select(m=>new{m.Id,m.Kljnaz,m.Medus,Datun=m.Datun.Value.ToString("yyyy-MM-dd HH:mm:ss"),Datnar=m.Datnar.Value.ToString("yyyy-MM-dd HH:mm:ss"),m.Kolic,m.Nc,m.Vrijed}).ToArray()});
            return pair;
        }
    }
    [STAThread]public static int Main(string[] args){
        work=args[0];bool passed=false,unchanged=false;string error=null;Dictionary<string,string> before=null;
        try{
            Check(!DatabaseConfiguration.OracleExportEnabled,"Oracle export disabled for tests");
            using(var root=new materijalno_knjigovodstvoContext()){
                Check(root.Database.GetDbConnection().Database=="materijalno_fox_20261105_102038","Existing working database only");
                before=Hashes();Save("hashes_before.json",before);
                int from=root.Mat.AsNoTracking().Where(m=>m.Ident=="13").ToList().GroupBy(m=>m.Kljnaz.Value)
                    .Where(g=>g.Sum(m=>m.Kolic??0)>10&&g.Sum(m=>m.Vrijed??0)>0).OrderBy(g=>g.Key).First().Key;
                int to=root.SifarnikMaterijalSkladisteKonto.Where(l=>l.Sifmat=="13"&&l.Sifskla.HasValue&&l.Sifskla!=from&&l.Sifkonta.HasValue&&root.SifarnikKonta.Any(a=>a.Sifkonta==l.Sifkonta)).OrderBy(l=>l.Sifskla).Select(l=>l.Sifskla.Value).First();
                var c=root.Database.GetDbConnection();c.Open();using(var tx=c.BeginTransaction(IsolationLevel.Serializable)){
                    try{
                        var create=Factory(c,tx);var service=new MaterialPostingService(create);var day=new DateTime(service.ActiveYear(),6,1,14,35,27);
                        var first=service.SaveTransfer(Input(service,from,to,day,null));Pair(create,first,day,"new_missing_datnar");
                        var other=service.SaveTransfer(Input(service,from,to,day.AddDays(1),day.AddYears(-1)));Pair(create,other,day.AddDays(1),"new_stale_datnar");
                        var next=service.SaveTransfer(Input(service,from,to,day,day.AddDays(10),first.Brfak,2));Pair(create,next,day,"next_item_stale_datnar");
                        var receiver=Pair(create,first,day,"before_edit").Single(m=>m.Medus=="1");
                        decimal? oldNc=receiver.Nc,oldValue=receiver.Vrijed;receiver.Datun=day.AddDays(3);receiver.Datnar=day;
                        var edited=service.SaveTransfer(receiver);var editedPair=Pair(create,edited,day.AddDays(3),"edit_receiver_date");
                        Check(edited.Nc==oldNc&&edited.Vrijed==oldValue,"Date-only edit preserves historical NC/value");
                        var source=editedPair.Single(m=>m.Kolic<0);source.Datun=day.AddDays(4);source.Datnar=null;
                        edited=service.SaveTransfer(source);Pair(create,edited,day.AddDays(4),"edit_source_missing_datnar");
                        // Legacy screen validation must fill DATNAR before its
                        // required-field check, rather than rejecting a missing date.
                        var vm=(MedjuskladisnicaViewModel)FormatterServices.GetUninitializedObject(typeof(MedjuskladisnicaViewModel));
                        vm.CurrentItemMat=Input(service,from,to,day,null,first.Brfak,3);
                        bool valid=(bool)typeof(MedjuskladisnicaViewModel).GetMethod("ValidacijaSpasi",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(vm,null);
                        Check(valid&&vm.CurrentItemMat.Datnar==day.Date,"Screen validation derives missing DATNAR from DATUN");
                    }finally{tx.Rollback();}
                }
            }
            passed=true;
        }catch(Exception ex){error=ex.ToString();Console.WriteLine(error);}
        if(before!=null){try{var after=Hashes();Save("hashes_after.json",after);unchanged=before.All(p=>after[p.Key]==p.Value);}catch(Exception ex){error=(error??"")+"\n"+ex;}if(!unchanged)passed=false;}
        Save("cases.json",cases);Save("result.json",new{Passed=passed,Checks=checks,DateCases=cases.Count,AllOriginalSqlRowsUnchanged=unchanged,EveryWriteRolledBack=true,SqlBackupCreated=false,OracleUsed=false,Error=error});
        Console.WriteLine("RESULT passed="+passed+" checks="+checks+" originalDataUnchanged="+unchanged);return passed?0:1;
    }
}
