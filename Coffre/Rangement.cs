using StardewValley;
namespace Central;

internal static class Rangement
{
    internal static long Ranger(Stock bag, List<Stock> stores,int active,Func<Item,bool> eligible)
    {
        long moved=0;
        for(int i=0;i<Math.Min(bag.Capacity,bag.Items.Count);i++)
        {
            Item it=bag.Items[i];
            if(i==active || it==null || it.maximumStackSize()<=1 || !eligible(it)) continue;
            var targets=stores.Where(s=>s.Items.Any(x=>x!=null && Transfert.Same(it,x)))
                .OrderByDescending(s=>s.Items.Any(x=>x!=null && Transfert.Same(it,x) && x.Stack<x.maximumStackSize())).ToList();
            if(targets.Count>0)
                moved+=Transfert.Move(new(){new(bag,i,it,it.Stack)},targets,it.Stack,false);
        }
        return moved;
    }
}
