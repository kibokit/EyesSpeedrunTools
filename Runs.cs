using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using IOPath=System.IO.Path;

namespace Kibokit.Speedrun
{
    public sealed class RunRecord
    {
        public string Date, Result, Reason, Fingerprint; public uint Seed;public bool SetSeed,Valid;public int Difficulty,Sacks,Target,Eyes,Used;public long Ms; public List<long> Splits=new List<long>();
        public string Category{get{return SetSeed?"Set Seed":"Random Seed";}}
        public string DifficultyName{get{return Difficulty==0?"Casual":Difficulty==2?"Hard":"Normal";}}
        public string Line(){List<string> sp=new List<string>();foreach(long v in Splits)sp.Add(v.ToString(CultureInfo.InvariantCulture));return string.Join("\t",new string[]{Date,Result,Reason,Fingerprint,Seed.ToString(),SetSeed?"1":"0",Valid?"1":"0",Difficulty.ToString(),Ms.ToString(),Sacks.ToString(),Target.ToString(),Eyes.ToString(),Used.ToString(),string.Join(",",sp.ToArray())});}
        public static RunRecord Parse(string line){string[] a=line.Split('\t');if(a.Length!=14)throw new FormatException();RunRecord r=new RunRecord();r.Date=a[0];r.Result=a[1];r.Reason=a[2];r.Fingerprint=a[3];r.Seed=uint.Parse(a[4]);r.SetSeed=a[5]=="1";r.Valid=a[6]=="1";r.Difficulty=int.Parse(a[7]);r.Ms=long.Parse(a[8]);r.Sacks=int.Parse(a[9]);r.Target=int.Parse(a[10]);r.Eyes=int.Parse(a[11]);r.Used=int.Parse(a[12]);if(a[13]!="")foreach(string s in a[13].Split(','))r.Splits.Add(long.Parse(s));return r;}
        public static string Time(long ms){ms=Math.Max(0,ms);return (ms/60000).ToString("00")+":"+(ms/1000%60).ToString("00")+":"+(ms%1000).ToString("000");}
        public static string Delta(long ms){return (ms<0?"-":"+")+Time(Math.Abs(ms));}
    }
    public sealed class Favorite {public uint Seed;public string Name,Comment;public Favorite(uint seed,string name,string comment){Seed=seed;Name=name;Comment=comment;}}
    public sealed class RunStore
    {
        public readonly List<RunRecord> History=new List<RunRecord>();public readonly List<Favorite> Favorites=new List<Favorite>();public readonly string Root;
        public RunStore(string root){Root=root;Directory.CreateDirectory(root);Load();}
        private string FileAt(string file){return IOPath.Combine(Root,file);}
        private void Load(){if(File.Exists(FileAt("runs.tsv")))foreach(string l in File.ReadAllLines(FileAt("runs.tsv")))try{History.Add(RunRecord.Parse(l));}catch(Exception){}if(File.Exists(FileAt("favorites.tsv")))foreach(string l in File.ReadAllLines(FileAt("favorites.tsv")))try{string[] a=l.Split('\t');Favorites.Add(new Favorite(uint.Parse(a[0]),Encoding.UTF8.GetString(Convert.FromBase64String(a[1])),a.Length>2?Encoding.UTF8.GetString(Convert.FromBase64String(a[2])):""));}catch(Exception){}}
        public RunRecord Best(int difficulty,bool set,string fingerprint){RunRecord best=null;foreach(RunRecord r in History)if(r.Valid&&r.Result=="Victory"&&r.Difficulty==difficulty&&r.SetSeed==set&&r.Fingerprint==fingerprint&&(best==null||r.Ms<best.Ms))best=r;return best;}
        public void Add(RunRecord r){History.Add(r);File.AppendAllText(FileAt("runs.tsv"),r.Line()+"\n");}
        public void FavoriteSeed(uint seed,string name){FavoriteSeed(seed,name,"");}
        public void FavoriteSeed(uint seed,string name,string comment){foreach(Favorite f in Favorites)if(f.Seed==seed){if(!string.IsNullOrEmpty(name)){f.Name=name;f.Comment=comment;}SaveFavorites();return;}if(string.IsNullOrEmpty(name))name="Seed "+seed;Favorites.Add(new Favorite(seed,name,comment));SaveFavorites();}
        public void RemoveFavorite(uint seed){Favorites.RemoveAll(delegate(Favorite f){return f.Seed==seed;});SaveFavorites();}
        private void SaveFavorites(){List<string> lines=new List<string>();foreach(Favorite f in Favorites)lines.Add(f.Seed+"\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(f.Name))+"\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(f.Comment)));File.WriteAllLines(FileAt("favorites.tsv"),lines.ToArray());}
        // Exports are informational; importing never inserts external records into personal bests.
        public void Export(uint seed,string fingerprint){File.WriteAllText(FileAt("seed-export.txt"),"EyesSpeedrun-v1\n"+fingerprint+"\n"+seed+"\n");File.WriteAllLines(FileAt("history-export.tsv"),History.ConvertAll<string>(delegate(RunRecord r){return r.Line();}).ToArray());}
        public uint Import(string fingerprint){string path=FileAt("seed-import.txt");if(!File.Exists(path))path=FileAt("seed-export.txt");if(!File.Exists(path))throw new FileNotFoundException("No seed file. Paste a seed, or place seed-import.txt in Config/SpeedrunTools.");string[] a=File.ReadAllLines(path);if(a.Length<3||a[0]!="EyesSpeedrun-v1"||a[1]!=fingerprint)throw new FormatException("Seed file uses another catalogue or generator.");return uint.Parse(a[2],CultureInfo.InvariantCulture);}
    }
}
