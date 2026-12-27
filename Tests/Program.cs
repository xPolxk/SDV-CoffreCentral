using Central;
using StardewValley;
var a=new Stock(new List<Item>{new(999),new(900),new(800),new(2,1)},4);
var b=new Stock(new List<Item>{null,null,null},3,true);
List<Source> Read()=>a.Items.Select((v,i)=>new Source(a,i,v,v?.Stack??0)).Where(s=>s.Item!=null && s.Item.Quality==0).ToList();
void Check(bool ok){if(!ok)throw new Exception();}
var before=Read();
Check(Transfert.Move(before,new(){b},2700,true)==0 && b.Items.All(i=>i==null));
Check(Transfert.Move(before,new(){b},2500,true)==2500);
Check(b.Items.Select(i=>i.Stack).SequenceEqual(new[]{999,999,502}) && a.Items[2].Stack==199 && a.Items[3].Stack==2);
Check(Transfert.Move(before,new(){b},1,true)==0);
Check(!Transfert.Same(a.Items[2],a.Items[3]));
var other=new Item(1);
other.modData["x"]="y";
Check(!Transfert.Same(a.Items[2],other));
var c=new Stock(new List<Item>{new(998)},1);
Check(Transfert.Move(Read(),new(){c},2,true)==0 && c.Items[0].Stack==998);
Check(Transfert.Move(Read(),new(){c},2,false)==1 && c.Items[0].Stack==999);
Check(Transfert.Move(Read(),new(){c},1,false)==0);
var random=new Random(8);
for(int test=0;test<10000;test++){
 int cap=random.Next(1,10),want=random.Next(1,12000);
 var src=new Stock(Enumerable.Range(0,10).Select(i=>new Item(random.Next(1,1000))).ToList(),10);
 var dest=new Stock(new List<Item>{new(random.Next(1,1000))},cap);
 int Sum(Stock x)=>x.Items.Sum(i=>i?.Stack??0);
 int start=Sum(src),end=Sum(dest);
 bool exact=test%2==0;
 int max=Math.Min(start,cap*999-end);
 int actual=Transfert.Move(src.Items.Select((i,j)=>new Source(src,j,i,i.Stack)).ToList(),new(){dest},want,exact);
 Check(actual==(exact && max<want?0:Math.Min(want,max)) && Sum(src)==start-actual && Sum(dest)==end+actual && dest.Items.Count<=cap);
}
Check(Transfert.Move(Read(),new(){b,b},1,true)==0);
Check(Transfert.Move(Read(),new(){new Stock(new List<Item>{a.Items[2]},2)},1,true)==0);
var incoming=new Stock(new List<Item>{new(10)},1,true);
var source=new List<Source>{new(incoming,0,incoming.Items[0],10)};
var nearly=new Stock(new List<Item>{new(996)},1);
var empty=new Stock(new List<Item>(),1);
Check(Transfert.Move(source,new(){nearly,empty},10,true)==10);
Check(incoming.Items[0]==null && nearly.Items[0].Stack==999 && empty.Items[0].Stack==7);
var blocked=new Stock(new List<Item>{new(2)}.AsReadOnly(),1);
try{
 Transfert.Move(new(){new(blocked,0,blocked.Items[0],2)},new(){empty},2,true);
 throw new Exception("expected rejection");
}catch(NotSupportedException){}
Check(empty.Items[0].Stack==7 && blocked.Items[0].Stack==2);
Console.WriteLine("OK");
namespace StardewValley{
 public class Item{
 public int Stack,Quality;
 public string QualifiedItemId="stone";
 public Dictionary<string,string> modData=new();
 public Item(int n,int q=0){Stack=n;Quality=q;}
 public int maximumStackSize()=>999;
 public bool canStackWith(Item x)=>true;
 public Item getOne()=>new Item(1,Quality);
 }
}
