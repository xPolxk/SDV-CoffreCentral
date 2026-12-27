using StardewValley;
namespace Central;

internal record Stock(IList<Item> Items, int Capacity, bool Bag = false);
internal record Source(Stock Stock, int Index, Item Item, int Count);
internal static class Transfert
{
    internal static bool Same(Item a, Item b) =>
        ReferenceEquals(a,b) || (a != null && b != null && a.GetType()==b.GetType()
        && a.QualifiedItemId==b.QualifiedItemId && a.Quality==b.Quality
        && a.maximumStackSize()>1 && a.canStackWith(b) && b.canStackWith(a)
        && a.modData.Keys.Count()==b.modData.Keys.Count()
        && a.modData.Keys.All(k=>b.modData.TryGetValue(k,out var value) && value==a.modData[k]));

    // An empty slot in the backpack must already exist and be unlocked.
    internal static int Move(List<Source> from, List<Stock> to, int requested, bool exact)
    {
        if(requested<=0 || from.Count==0) return 0;
        var sample=from[0].Item;
        var seen=new HashSet<Item>(ReferenceEqualityComparer.Instance);
        if(from.Any(s=>s.Count<=0 || !seen.Add(s.Item)))return 0;
        var inventories=new HashSet<IList<Item>>(ReferenceEqualityComparer.Instance);
        foreach(var st in to)
        {
            if(!inventories.Add(st.Items))return 0;
            foreach(var item in st.Items)
                if(item!=null && !seen.Add(item))return 0;
        }
        if(from.Any(s=>s.Index>=s.Stock.Items.Count || !ReferenceEquals(s.Stock.Items[s.Index],s.Item)
            || s.Count!=s.Item.Stack || !Same(sample,s.Item))) return 0;
        int left=(int)Math.Min(requested,from.Sum(s=>(long)s.Count));
        int available=left;
        var changes=new List<(Stock store,int index,Item old,int before,Item next,int after)>();
        foreach(var dest in to)
        {
            if(left==0) break;
            var items=dest.Items;
            if(from.Any(s=>ReferenceEquals(s.Stock.Items,items))) return 0;
            int limit=dest.Bag?Math.Min(dest.Capacity,items.Count):dest.Capacity;
            for(int i=0;i<Math.Min(limit,items.Count)&&left>0;i++)
            {
                Item old=items[i];
                if(old==null || !Same(sample,old)) continue;
                int n=Math.Min(left,old.maximumStackSize()-old.Stack);
                if(n<=0) continue;
                changes.Add((dest,i,old,old.Stack,old,old.Stack+n));
                left-=n;
            }
            for(int i=0;i<limit && left>0;i++)
            {
                if(i<items.Count && items[i]!=null) continue;
                int n=Math.Min(left,sample.maximumStackSize());
                if(n<=0) return 0;
                Item next=sample.maximumStackSize()==1 ? sample : sample.getOne();
                if(!ReferenceEquals(next,sample) && (!seen.Add(next) || !Same(next,sample))) return 0;
                if(ReferenceEquals(next,sample) && sample.maximumStackSize()!=1) return 0;
                changes.Add((dest,i,null,0,next,n));
                left-=n;
            }
        }
        int moved=available-left;
        if(moved==0 || exact && moved!=requested) return 0;
        int remaining=moved;
        foreach(var s in from)
        {
            if(remaining==0) break;
            int n=Math.Min(remaining,s.Count);
            changes.Add((s.Stock,s.Index,s.Item,s.Count,n==s.Count?null:s.Item,s.Count-n));
            remaining-=n;
        }
        var undo=new Stack<Action>();
        try
        {
            foreach(var c in changes)
            {
                var list=c.store.Items;
                if(c.next!=null && c.next.Stack!=c.after)
                {
                    if(c.old!=null) undo.Push(()=>c.old.Stack=c.before);
                    c.next.Stack=c.after;
                    if(c.next.Stack!=c.after) throw new InvalidOperationException();
                }
                if(ReferenceEquals(c.old,c.next)) continue;
                if(c.index==list.Count)
                {
                    list.Add(c.next);
                    undo.Push(()=>list.RemoveAt(c.index));
                }
                else
                {
                    undo.Push(()=>{if(!ReferenceEquals(list[c.index],c.old))list[c.index]=c.old;});
                    list[c.index]=c.next;
                }
            }
            return moved;
        }
        catch
        {
            var errors=new List<Exception>();
            while(undo.Count>0)
            {
                try { undo.Pop()(); } catch(Exception error){errors.Add(error);}
            }
            if(errors.Count>0) throw new AggregateException(errors);
            throw;
        }
    }
}
