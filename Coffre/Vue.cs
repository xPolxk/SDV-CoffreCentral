using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
namespace Central;

internal class Vue : IClickableMenu
{
    readonly List<Chest> chests;
    readonly IMonitor log;
    bool locked;
    readonly bool allowDeposit;
    readonly TextBox search=new(Game1.content.Load<Texture2D>("LooseSprites\\textBox"),null,Game1.smallFont,Game1.textColor);
    List<Stock> stores=new();
    Stock bag;
    List<List<Source>> all=new(), visible=new();
    List<string> tabs=new();
    string tab="Tout",last="",notice="",digits="";
    int top,first;
    List<Source> pending;
    bool deposit;
    long used,capacity;
    int W=>Game1.uiViewport.Width;
    int H=>Game1.uiViewport.Height;
    int side=>Math.Clamp(W/6,144,220);
    int step=>Math.Clamp(Math.Min((W-side-rail-64)/12,(H-230)/5),28,64);
    int cols=>Math.Clamp((W-side-rail-64)/step,12,20);
    int rows=>Math.Max(1,(H-224)/step-3);
    int X=>(W+side-rail-cols*step)/2;
    int L=>X-side;
    int Y=>116;
    int B=>Y+rows*step+48;
    int BX=>X+(cols-12)*step/2;
    int slots=>Math.Max(1,(H-192)/44);
    int size=>Math.Clamp((H-120)/6,40,64);
    int rail=>size+16;
    int rightX=>X+cols*step+12;
    Rectangle Done=>new(rightX,H-48-size,size,size);
    Rectangle Sort=>new(rightX,Done.Y-size-10,size,size);
    Rectangle Trash=>new(rightX,Sort.Y-size*13/8-18,size,size*13/8);
    Rectangle QuickButton=>new(rightX,Math.Min(Trash.Y-size-20,Y+rows*step/2-size/2),size,size);
    bool picking;
    Source disposal;
    bool Eligible(int i,Item it)=>it!=null && i!=Game1.player.CurrentToolIndex && it.canBeTrashed()
        && it is not Tool && it is not Chest && it.QualifiedItemId!="(BC)"+EntryPoint.Id
        && !(it is StardewValley.Object o && o.questItem.Value);
    void TrashClick(int x,int y,bool right)
    {
        if(right || (disposal!=null && Cancel.Contains(x,y))){picking=false;disposal=null;notice="";return;}
        if(disposal!=null){
            if(!Ok.Contains(x,y))return;
            var s=disposal;
            disposal=null;picking=false;
            if(!ReferenceEquals(bag.Items,Game1.player.Items) || s.Index>=bag.Items.Count ||
                !ReferenceEquals(bag.Items[s.Index],s.Item) || s.Count!=s.Item.Stack || !Eligible(s.Index,s.Item))
            {notice="Sac modifié. Suppression annulée.";return;}
            bag.Items[s.Index]=null;
            Utility.trashItem(s.Item);
            notice="Pile jetée.";
            return;
        }
        if(!new Rectangle(BX,B,step*12,step*3).Contains(x,y)){picking=false;notice="";return;}
        int i=(y-B)/step*12+(x-BX)/step;
        if(i>=bag.Capacity || i>=bag.Items.Count || !Eligible(i,bag.Items[i]))
        {notice="Case vide ou protégée. Échap pour annuler.";return;}
        disposal=new(bag,i,bag.Items[i],bag.Items[i].Stack);
    }
    readonly Func<string> quick;
    readonly bool world;
    internal bool CanQuick=>!picking && !locked && !search.Selected && pending==null;
    internal void RunQuick(){
        if(!CanQuick)return;
        notice=quick();
        if(notice.StartsWith("Rangement interrompu"))locked=true;
        Refresh();
    }
    int maxTop=>Math.Max(0,(visible.Count+cols-1)/cols-rows);
    Rectangle Search=>new(W-L-rail-216,61,216,44);
    Rectangle Close=>new(W-L-rail-48,8,48,44);
    Rectangle Ok=>new(W/2-184,H/2+34,172,46);
    Rectangle Cancel=>new(W/2+12,H/2+34,172,46);
    public Vue(List<Chest> chests,bool allowDeposit,IMonitor log,Func<string> quick,bool world):base(0,0,Game1.uiViewport.Width,Game1.uiViewport.Height)
    {
        this.quick=quick; this.world=world; this.chests=chests; this.allowDeposit=allowDeposit; this.log=log;
        Refresh();
    }
    static string Category(Item it)
    {
        if(it.QualifiedItemId is "(O)378" or "(O)380" or "(O)384" or "(O)386" or "(O)909" or "(O)334" or "(O)335" or "(O)336" or "(O)337" or "(O)910") return "Minerais";
        if(it is StardewValley.Tools.MeleeWeapon or StardewValley.Tools.Slingshot) return "Armes";
        if(it is Tool) return "Outils";
        if(it is Furniture) return "Mobilier";
        if(it is StardewValley.Object o && o.bigCraftable.Value) return "Équipement";
        var s=it.getCategoryName();
        return string.IsNullOrWhiteSpace(s)?"Divers":s;
    }
    void Refresh()
    {
        stores=chests.Where(c=>!c.GetMutex().IsLocked()).Select(c=>new Stock(c.GetItemsForPlayer(Game1.player.UniqueMultiplayerID),c.GetActualCapacity())).Distinct().ToList();
        used=stores.Sum(s=>(long)s.Items.Count(v=>v!=null));
        capacity=stores.Sum(s=>(long)s.Capacity);
        bag=new(Game1.player.Items,Game1.player.MaxItems,true);
        all.Clear();
        var groups=new Dictionary<(string,int),List<List<Source>>>();
        foreach(var st in stores)
        for(int i=0;i<st.Items.Count;i++)
        {
            var it=st.Items[i]; if(it==null) continue;
            var key=(it.QualifiedItemId,it.Quality);
            if(!groups.TryGetValue(key,out var bucket)) groups[key]=bucket=new();
            var g=it.maximumStackSize()==1?null:bucket.FirstOrDefault(x=>Transfert.Same(it,x[0].Item));
            if(g==null){g=new();bucket.Add(g);all.Add(g);}
            g.Add(new(st,i,it,it.Stack));
        }
        all=all.OrderBy(g=>g[0].Item.DisplayName).ThenBy(g=>g[0].Item.Quality).ToList();
        tabs=all.Select(g=>Category(g[0].Item)).Distinct().OrderBy(x=>x).Prepend("Tout").ToList();
        if(!tabs.Contains(tab))tab="Tout";
        first=Math.Clamp(first,0,Math.Max(0,tabs.Count-slots));
        Filter();
    }
    void Filter()
    {
        last=search.Text??"";
        visible=all.Where(g=>(tab=="Tout"||Category(g[0].Item)==tab) && g[0].Item.DisplayName.Contains(last,StringComparison.CurrentCultureIgnoreCase)).ToList();
        top=Math.Min(top,maxTop);
    }
    void Move(int count,bool exact)
    {
        var src=pending; pending=null;
        if(src==null || locked || (deposit && !allowDeposit)) return;
        try
        {
            bool placed=false;
            var current=new HashSet<Chest>();
            Utility.ForEachLocation(loc=>{
                if(loc.GetFridge() is Chest fridge)current.Add(fridge);
                foreach(var obj in loc.Objects.Values){
                    if(obj.QualifiedItemId=="(BC)"+EntryPoint.Id)placed=true;
                    if(obj is Chest chest)current.Add(chest);
                }
                return true;
            });
            if(!placed || chests.Any(c=>!current.Contains(c)||c.GetMutex().IsLocked()) || stores.Any(s=>!chests.Any(c=>ReferenceEquals(c.GetItemsForPlayer(Game1.player.UniqueMultiplayerID),s.Items)&&c.GetActualCapacity()==s.Capacity)))
            {notice="Coffre occupé ou modifié. Rouvre le menu.";return;}
            var it=src[0].Item;
            if(it is Chest || it.QualifiedItemId=="(BC)Atelier.CoffreCentral_Borne" || deposit && src[0].Index==Game1.player.CurrentToolIndex)
            {notice="Coffre ou emplacement actif protégé.";return;}
            var to=deposit?stores.OrderByDescending(s=>s.Items.Any(x=>x!=null&&Transfert.Same(x,it))?2:
                s.Items.Any(x=>x!=null&&Category(x)==Category(it))?1:0).ToList():new List<Stock>{bag};
            int n=Transfert.Move(src,to,count,exact);
            if(n>0 && !deposit)
                foreach(var st in src.Where(x=>x.Stock.Items[x.Index]==null).Select(x=>x.Stock).Distinct().ToArray())
                    if(st.Items is StardewValley.Inventories.IInventory list) list.RemoveEmptySlots();
            notice=n==0?"Place ou quantité insuffisante, ou contenu modifié.":(deposit?"Dépôt de ":"Retrait de ")+n+" × "+it.DisplayName;
            Refresh();
        }
        catch(Exception ex)
        {
            locked=true; notice="Erreur. Quitte sans sauvegarder."; log.Log(ex.ToString(),LogLevel.Error);
        }
    }
    public override void receiveScrollWheelAction(int direction)
    {
        if(picking || pending!=null)return;
        if(Game1.getMouseX()<X)first=Math.Clamp(first-Math.Sign(direction),0,Math.Max(0,tabs.Count-slots));
        else top=Math.Clamp(top-Math.Sign(direction),0,maxTop);
    }
    public override void receiveKeyPress(Keys key)
    {
        if(picking){if(key==Keys.Escape){picking=false;disposal=null;notice="";}return;}
        if(pending!=null)
        {
            int k=(int)key;
            int d=k>=(int)Keys.NumPad0?k-(int)Keys.NumPad0:k-(int)Keys.D0;
            if(d>=0&&d<=9&&digits.Length<9) digits+=d;
            if(key==Keys.Back && digits.Length>0)digits=digits[..^1];
            if(key==Keys.Escape)pending=null;
            if(key==Keys.Enter && int.TryParse(digits,out int n))Move(n,true);
            return;
        }
        if(key==Keys.Escape && search.Selected){search.Selected=false;return;}
        if(!search.Selected)base.receiveKeyPress(key);
    }
    protected override void cleanupBeforeExit(){search.Selected=false;base.cleanupBeforeExit();}
    public override void receiveLeftClick(int x,int y,bool playSound=true)=>Click(x,y,false);
    public override void receiveRightClick(int x,int y,bool playSound=true)=>Click(x,y,true);
    void Click(int x,int y,bool right)
    {
        if(picking){TrashClick(x,y,right);return;}
        if(pending!=null)
        {
            if(Cancel.Contains(x,y)||right)pending=null;
            else if(Ok.Contains(x,y)&&int.TryParse(digits,out int n))Move(n,true);
            return;
        }
        search.Selected=Search.Contains(x,y);
        if(search.Selected)return;
        if(Close.Contains(x,y)||Done.Contains(x,y)){exitThisMenu();return;}
        if(!locked && !right && Trash.Contains(x,y)){
            picking=true;notice="Choisis une pile du sac à jeter. Échap pour annuler.";return;
        }
        if(!locked && !right && Sort.Contains(x,y)){
            ItemGrabMenu.organizeItemsInList(Game1.player.Items);
            notice="Sac trié.";return;
        }
        if(QuickButton.Contains(x,y)){if(!right)RunQuick();return;}
        if(x>=L && x<X-6 && y>=60 && y<60+44*(slots+2))
        {
            int row=(y-60)/44-1;
            if(row<0 || row>=slots)first=Math.Clamp(first+(row<0?-1:1),0,Math.Max(0,tabs.Count-slots));
            else if(first+row<tabs.Count){tab=tabs[first+row];top=0;Filter();}
            return;
        }
        if(locked)return;
        deposit=new Rectangle(BX,B,step*12,step*3).Contains(x,y);
        if(deposit && !allowDeposit){notice="Dépôts désactivés. Clique sur un objet du coffre pour le retirer.";return;}
        if(deposit)
        {
            int i=(y-B)/step*12+(x-BX)/step;
            if(i>=bag.Capacity || i>=bag.Items.Count || bag.Items[i]==null)return;
            pending=new(){new(bag,i,bag.Items[i],bag.Items[i].Stack)};
        }
        else if(new Rectangle(X,Y,cols*step,rows*step).Contains(x,y))
        {
            int i=(top+(y-Y)/step)*cols+(x-X)/step;
            if(i>=visible.Count)return;
            pending=visible[i];
        }
        else return;
        var kb=Keyboard.GetState();
        if(!right && kb.IsKeyDown(Keys.LeftControl)){digits="";return;}
        Move(right?1:kb.IsKeyDown(Keys.LeftShift)?int.MaxValue:pending[0].Item.maximumStackSize(),false);
    }
    public override void draw(SpriteBatch b)
    {
        if(last!=(search.Text??"")){top=0;Filter();}
        void Box(Rectangle r)=>drawTextureBox(b,r.X,r.Y,r.Width,r.Height,Color.White);
        void Text(string s,int x,int y,int width,float scale=1)
        {
            var f=Game1.smallFont;
            scale=Math.Min(scale,width/Math.Max(1f,f.MeasureString(s).X));
            b.DrawString(f,s,new Vector2(x,y),Game1.textColor,0,Vector2.Zero,scale,SpriteEffects.None,1);
        }
        void Button(Rectangle r,string name){Box(r);Text(name,r.X+14,r.Y+10,r.Width-24);}
        b.Draw(Game1.staminaRect,new Rectangle(0,0,W,H),Color.Black*.65f);
        Box(new(L-24,0,side+rail+cols*step+48,H));
        Text("Inventaire centralisé",W/2-120,14,256,1.25f);
        Text(allowDeposit?"Retrait et dépôt":"Retrait",L,16,side-8);
        Button(Close,"X");
        Text(tab,X,72,cols*step-230);
        string hint=null;
        void Icon(Rectangle r,Rectangle source,string label){
            bool over=r.Contains(Game1.getMouseX(),Game1.getMouseY());
            if(over)hint=label;
            b.Draw(Game1.mouseCursors,r,source,over?Color.Wheat:Color.White);
        }
        Icon(QuickButton,new(103,469,16,16),world?"Dépôt rapide partout":"Dépôt rapide à la ferme");
        Icon(Trash,new(564+Game1.player.trashCanLevel*18,102,18,26),"Jeter une pile du sac");
        b.Draw(Game1.mouseCursors,new Rectangle(Trash.X,Trash.Y,size,size*10/16),new Rectangle(564+Game1.player.trashCanLevel*18,129,18,10),Color.White);
        Icon(Sort,new(162,440,16,16),"Trier le sac à dos");
        Icon(Done,Game1.getSourceRectForStandardTileSheet(Game1.mouseCursors,46),"Fermer");
        first=Math.Clamp(first,0,Math.Max(0,tabs.Count-slots));
        top=Math.Min(top,maxTop);
        Button(new(L,60,side-8,44),first>0?"↑  Précédent":"Catégories");
        for(int i=0;i<slots && first+i<tabs.Count;i++)
        {
            string t=tabs[first+i];int y=104+i*44;
            Rectangle r=new(L,y,side-8,44);
            Box(r);
            if(t==tab || r.Contains(Game1.getMouseX(),Game1.getMouseY()))
                b.Draw(Game1.staminaRect,new Rectangle(L+7,y+6,side-22,32),t==tab?Color.Orange*.55f:Color.White*.35f);
            var icon=all.FirstOrDefault(g=>t=="Tout"||Category(g[0].Item)==t);
            icon?[0].Item.drawInMenu(b,new Vector2(L-8,y-10),.45f,1,1,StackDrawType.Hide);
            Text(t,L+43,y+10,side-62);
        }
        if(first+slots<tabs.Count)Button(new(L,104+slots*44,side-8,44),"↓  Suivant");
        Box(Search);
        search.X=Search.X+4;search.Y=Search.Y;search.Width=208;search.Height=44;
        search.Draw(b,false);
        if(!search.Selected && last=="")Text("Rechercher...",Search.X+14,71,180);
        Item hover=null; long quantity=0;
        void Cell(int x,int y,Item item,long number,bool disabled=false)
        {
            var r=new Rectangle(x+1,y+1,step-2,step-2);
            bool over=r.Contains(Game1.getMouseX(),Game1.getMouseY());
            b.Draw(Game1.staminaRect,r,disabled?Color.Black*.34f:over?Color.White*.5f:Color.SaddleBrown*.22f);
            if(item==null)return;
            if(over){hover=item;quantity=number;}
            item.drawInMenu(b,new Vector2(x+step/2-32,y+step/2-32),step/70f,1,1,StackDrawType.HideButShowQuality);
            if(number>1)
            {
                string s=number.ToString();
                float scale=Math.Min(.78f,(step-4)/Game1.smallFont.MeasureString(s).X);
                var p=new Vector2(x+step-3-Game1.smallFont.MeasureString(s).X*scale,y+step-24*scale);
                b.DrawString(Game1.smallFont,s,p+Vector2.One*2,Color.Black,0,Vector2.Zero,scale,SpriteEffects.None,1);
                b.DrawString(Game1.smallFont,s,p,Color.White,0,Vector2.Zero,scale,SpriteEffects.None,1);
            }
        }
        for(int i=0;i<cols*rows;i++){
            int index=top*cols+i;
            var g=index<visible.Count?visible[index]:null;
            Cell(X+i%cols*step,Y+i/cols*step,g?[0].Item,g?.Sum(s=>(long)s.Count)??0);
        }
        Text("Sac à dos",BX,B-34,125);
        Text($"{stores.Count} coffres   •   {used} / {capacity} cases   •   Ligne {top+1}/{maxTop+1}",BX+130,B-34,step*12-130);
        for(int i=0;i<36;i++){
            var it=i<bag.Items.Count?bag.Items[i]:null;
            Cell(BX+i%12*step,B+i/12*step,it,it?.Stack??0,i>=bag.Capacity);
        }
        Text(notice==""?"Clic : une pile    •    Clic droit : 1    •    Ctrl gauche + clic : quantité    •    Maj + clic : maximum":notice,X,H-40,cols*step-8);
        if(disposal!=null){
            b.Draw(Game1.staminaRect,new Rectangle(0,0,W,H),Color.Black*.5f);
            Box(new(W/2-212,H/2-110,424,220));
            Text("Jeter toute cette pile ?",W/2-180,H/2-80,360);
            Text(disposal.Item.DisplayName+" × "+disposal.Count,W/2-180,H/2-22,360);
            Button(Ok,"Jeter");Button(Cancel,"Annuler");
        }
        else if(pending!=null){
            b.Draw(Game1.staminaRect,new Rectangle(0,0,W,H),Color.Black*.5f);
            Box(new(W/2-212,H/2-110,424,220));
            Text(pending[0].Item.DisplayName+" × "+pending.Sum(s=>(long)s.Count),W/2-180,H/2-82,360);
            Text((deposit?"Déposer ":"Retirer ")+digits+"_",W/2-180,H/2-24,360);
            Button(Ok,"Valider");Button(Cancel,"Annuler");
        }
        else if(hover!=null)
        {
            string name=hover.DisplayName+(quantity>1?" × "+quantity:"");
            string description=hover.getDescription();
            int price=-1;
            if(Game1.player.stats.Get("Book_PriceCatalogue")!=0 && hover is not Furniture && hover is not Clothing && hover is not Wallpaper && hover.CanBeLostOnDeath()
                && !(hover is StardewValley.Object obj && obj.bigCraftable.Value))
            {
                int unit=hover.sellToStorePrice(-1L);
                if(unit>0){
                    long total=unit*quantity;
                    if(quantity>1)description+="\n"+unit+" po / unité";
                    if(total<=int.MaxValue)price=(int)total;
                    else description+="\nTotal "+total+" po";
                }
            }
            drawToolTip(b,description,name,hover,moneyAmountToShowAtBottom:price);
        }
        else if(hint!=null)drawHoverText(b,hint,Game1.smallFont);
        drawMouse(b);
    }
}
