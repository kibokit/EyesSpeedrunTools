using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Kibokit.Speedrun
{
    // Pure, versioned algorithm. No Unity calls; identical on game and finder threads.
    public struct SeedRng
    {
        private uint state;
        public SeedRng(uint seed, uint stream) { state = seed ^ stream; }
        public uint Next() { unchecked { uint z=(state+=0x9E3779B9u); z=(z^(z>>16))*0x85EBCA6Bu; z=(z^(z>>13))*0xC2B2AE35u; return z^(z>>16); } }
        public int Range(int n) { if(n<=0) throw new ArgumentOutOfRangeException("n"); uint b=(uint)n, limit=unchecked(0u-b)%b; uint x; do{x=Next();}while(x<limit); return (int)(x%b); }
    }
    public sealed class Catalog
    {
        public static readonly int[] Quotas={12,6,12};
        public readonly int[] Counts; public readonly string Fingerprint; public readonly int KeyCount, MonsterCount; public int CriteriaCount { get { return Total+KeyCount+MonsterCount; } }
        public int Total { get {return Counts[0]+Counts[1]+Counts[2];} }
        public Catalog(int[] counts,string fingerprint):this(counts,fingerprint,0,0){}
        public Catalog(int[] counts,string fingerprint,int keyCount,int monsterCount) { if(keyCount<0||monsterCount<0||keyCount>10000||monsterCount>10000)throw new ArgumentException("Invalid spawn counts"); KeyCount=keyCount;MonsterCount=monsterCount; if(counts.Length!=3)throw new ArgumentException(); Counts=(int[])counts.Clone(); for(int i=0;i<3;i++)if(Counts[i]<Quotas[i]||Counts[i]>10000)throw new ArgumentException("Unexpected sack counts"); Fingerprint=fingerprint; }
        public int Floor(int id) { return id<=Counts[0]?0:id<=Counts[0]+Counts[1]?1:2; }
        public static string Hash(IEnumerable<string> lines) { unchecked { ulong h=14695981039346656037UL; foreach(string line in lines){foreach(char c in line){h^=c;h*=1099511628211UL;}h^=10;h*=1099511628211UL;}return h.ToString("X16",CultureInfo.InvariantCulture); } }
        public static Catalog Load(string path) { string[] a=File.ReadAllLines(path); if(a.Length<2||(a[0]!="EyesSpeedrun-v1"&&a[0]!="EyesSpeedrun-v2"))throw new FormatException("Catalogue version"); string[] c=a[1].Split(','); return new Catalog(new int[]{int.Parse(c[0]),int.Parse(c[1]),int.Parse(c[2])},c[3],c.Length>=6?int.Parse(c[4]):0,c.Length>=6?int.Parse(c[5]):0); }
        public void Save(string path) { File.WriteAllText(path,"EyesSpeedrun-v2\n"+Counts[0]+","+Counts[1]+","+Counts[2]+","+Fingerprint+","+KeyCount+","+MonsterCount+"\n"); }
        public static int[] Pick(uint seed,uint stream,int count,int take) { if(take<0||take>count)throw new ArgumentException("Invalid quota"); int[] a=new int[count]; for(int i=0;i<count;i++)a[i]=i; SeedRng r=new SeedRng(seed,stream); for(int i=0;i<take;i++){int j=i+r.Range(count-i);int tmp=a[i];a[i]=a[j];a[j]=tmp;} int[] output=new int[take];Array.Copy(a,output,take);Array.Sort(output);return output; }
        public int[] Sacks(uint seed) { int[] output=new int[30];int start=0,k=0;for(int f=0;f<3;f++){foreach(int id in Pick(seed,0x5341434Bu+(uint)f,Counts[f],Quotas[f]))output[k++]=start+id+1;start+=Counts[f];}return output; }
        public static int KeyIndex(uint seed,int count){return new SeedRng(seed,0x4B455953u).Range(count);}
        public static int MonsterIndex(uint seed,int count){return new SeedRng(seed,0x4749524Cu).Range(count);}
        public string PointName(int id){return id<=Total?"#"+id:id<=Total+KeyCount?"K"+(id-Total):"M"+(id-Total-KeyCount);}
        public void Select(uint seed,bool[] selected){Array.Clear(selected,0,selected.Length);foreach(int id in Sacks(seed))selected[id]=true;if(KeyCount>0)selected[Total+1+KeyIndex(seed,KeyCount)]=true;if(MonsterCount>0)selected[Total+KeyCount+1+MonsterIndex(seed,MonsterCount)]=true;}
        private bool OneFeasible(byte[] mask,int start,int count){if(count==0)return true;int req=0,exc=0;for(int i=start;i<start+count;i++){if(mask[i]==1)req++;if(mask[i]==2)exc++;}return req<=1&&exc<count;}
        public bool Feasible(byte[] mask,out string error) { error="";if(mask.Length!=CriteriaCount+1){error="Catalogue mismatch";return false;}for(int f=0;f<3;f++){int req=0,exc=0;for(int i=1;i<=Total;i++)if(Floor(i)==f){if(mask[i]==1)req++;if(mask[i]==2)exc++;}if(req>Quotas[f]||Counts[f]-exc<Quotas[f]){error="Impossible constraints on floor "+(f+1);return false;}}if(!OneFeasible(mask,Total+1,KeyCount)){error="Impossible key constraints";return false;}if(!OneFeasible(mask,Total+KeyCount+1,MonsterCount)){error="Impossible monster constraints";return false;}return true; }
    }
    public sealed class SeedHit { public uint Seed;public int Score; public SeedHit(uint seed,int score){Seed=seed;Score=score;} }
    public sealed class Finder
    {
        private readonly object gate=new object();private readonly List<SeedHit> hits=new List<SeedHit>();private Thread worker;private volatile bool cancel,done;private long checkedCount,matched;private string error="";private DateTime started;
        public bool Running{get{return worker!=null&&!done;}} public long Checked{get{return Interlocked.Read(ref checkedCount);}} public long Matched{get{return Interlocked.Read(ref matched);}} public string Error{get{lock(gate)return error;}} public double Seconds{get{return (DateTime.UtcNow-started).TotalSeconds;}}
        public SeedHit[] Results(){lock(gate)return hits.ToArray();} public void Cancel(){cancel=true;}
        public void Start(Catalog catalog,byte[] criteria,uint start,long count,int maxResults,bool rank)
        {
            if(Running)throw new InvalidOperationException("Search running");string issue;if(!catalog.Feasible(criteria,out issue))throw new ArgumentException(issue);
            if(count<1||count>4294967296L||maxResults<1||maxResults>100)throw new ArgumentException("Invalid search limit");
            byte[] mask=(byte[])criteria.Clone();cancel=false;done=false;checkedCount=0;matched=0;started=DateTime.UtcNow;lock(gate){hits.Clear();error="";}
            worker=new Thread(delegate(){try{bool[] selected=new bool[catalog.CriteriaCount+1];for(long i=0;i<count&&!cancel;i++){uint seed=unchecked(start+(uint)i);catalog.Select(seed,selected);bool match=true;int score=0;for(int j=1;j<mask.Length;j++){if((mask[j]==1&&!selected[j])||(mask[j]==2&&selected[j])){match=false;break;}if(mask[j]==3&&selected[j])score++;}Interlocked.Increment(ref checkedCount);if(!match)continue;Interlocked.Increment(ref matched);lock(gate){hits.Add(new SeedHit(seed,score));if(rank)hits.Sort(delegate(SeedHit a,SeedHit b){int c=b.Score.CompareTo(a.Score);return c!=0?c:a.Seed.CompareTo(b.Seed);});if(hits.Count>maxResults)hits.RemoveAt(hits.Count-1);if(!rank&&hits.Count>=maxResults)break;}}}catch(Exception e){lock(gate)error=e.Message;}finally{done=true;}});worker.IsBackground=true;worker.Start();
        }
    }
}
