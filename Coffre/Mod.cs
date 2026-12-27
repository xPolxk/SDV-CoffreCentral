using Microsoft.Xna.Framework;
using StardewValley.Menus;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Shops;
namespace Central;

public interface IGmcm
{
    void Register(IManifest mod,Action reset,Action save,bool titleScreenOnly=false);
    void AddBoolOption(IManifest mod,Func<bool> getValue,Action<bool> setValue,Func<string> name,Func<string> tooltip=null,string fieldId=null);
    void AddKeybind(IManifest mod,Func<SButton> getValue,Action<SButton> setValue,Func<string> name,Func<string> tooltip=null,string fieldId=null);
}
public class Options
{
    public bool Shortcut {get;set;}
    public SButton Key {get;set;}=SButton.F7;
    public bool Fridges {get;set;}=true;
    public SButton QuickKey {get;set;}=SButton.F8;
    public bool AllLocations {get;set;}
    public bool AllowDeposit {get;set;}
}
public class EntryPoint : Mod
{
    internal const string Id="Atelier.CoffreCentral_Borne";
    const string Texture="Mods/Atelier.CoffreCentral/Borne";
    Options settings;
    public override void Entry(IModHelper helper)
    {
        settings=helper.ReadConfig<Options>();
        helper.Events.GameLoop.GameLaunched+=(_,_)=>{
            var api=helper.ModRegistry.GetApi<IGmcm>("spacechase0.GenericModConfigMenu");
            if(api==null) return;
            api.Register(ModManifest,()=>settings=new(),()=>helper.WriteConfig(settings));
            api.AddBoolOption(ModManifest,()=>settings.Shortcut,v=>settings.Shortcut=v,()=>"Activer le raccourci");
            api.AddKeybind(ModManifest,()=>settings.Key,v=>settings.Key=v,()=>"Ouvrir le coffre central");
            api.AddBoolOption(ModManifest,()=>settings.Fridges,v=>settings.Fridges=v,()=>"Inclure les réfrigérateurs");
            api.AddKeybind(ModManifest,()=>settings.QuickKey,v=>settings.QuickKey=v,()=>"Rangement rapide");
            api.AddBoolOption(ModManifest,()=>settings.AllLocations,v=>settings.AllLocations=v,()=>"Rangement rapide hors ferme inclus");
            api.AddBoolOption(ModManifest,()=>settings.AllowDeposit,v=>settings.AllowDeposit=v,()=>"Autoriser les dépôts depuis le sac");
        };
        helper.Events.Content.AssetRequested+=(_,e)=>{
            if(e.NameWithoutLocale.IsEquivalentTo(Texture))
                e.LoadFromModFile<Texture2D>("coffre.png",StardewModdingAPI.Events.AssetLoadPriority.Exclusive);
            if(e.NameWithoutLocale.IsEquivalentTo("Data/BigCraftables"))
                e.Edit(a=>a.AsDictionary<string,BigCraftableData>().Data[Id]=new(){
                    Name=Id,DisplayName="Coffre centralisé",Texture=Texture,SpriteIndex=0,
                    Description="Donne accès aux coffres du monde. Ne contient rien lui-même."});
            if(e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes"))
                e.Edit(a=>a.AsDictionary<string,string>().Data[Id]="388 50 335 2 80 1/Home/"+Id+" 1/true/null/Coffre centralisé");
            if(e.NameWithoutLocale.IsEquivalentTo("Data/Shops"))
                e.Edit(a=>{
                    if(a.AsDictionary<string,ShopData>().Data.TryGetValue("Dwarf",out var shop))
                        shop.Items.Add(new ShopItemData{Id=Id,ItemId="(BC)"+Id,IsRecipe=true,Price=2000,Condition="!PLAYER_HAS_CRAFTING_RECIPE Current "+Id,AvailableStock=1,IgnoreShopPriceModifiers=true});
                    else Monitor.Log("Boutique du nain introuvable.",LogLevel.Warn);
                });
        };
        helper.Events.Input.ButtonPressed+=(_,e)=>{
            if(e.IsSuppressed() || !Context.IsWorldReady || Context.IsMultiplayer) return;
            if(settings.QuickKey!=SButton.None && e.Button==settings.QuickKey)
            {
                if(Game1.activeClickableMenu is Vue v){
                    if(v.CanQuick){Helper.Input.Suppress(e.Button);v.RunQuick();}
                    return;
                }
                bool menu=Game1.activeClickableMenu is GameMenu gm && gm.GetCurrentPage() is InventoryPage page && page.readyToClose() && gm.GetChildMenu()==null;
                if(menu || (Context.IsPlayerFree && Game1.activeClickableMenu==null)){
                    Helper.Input.Suppress(e.Button);
                    Game1.addHUDMessage(new HUDMessage(Quick(),HUDMessage.newQuest_type));
                }
                return;
            }
            if(!Context.IsPlayerFree || Game1.activeClickableMenu!=null) return;
            bool key=settings.Shortcut && e.Button==settings.Key;
            var tile=e.Cursor.GrabTile;
            if(!key && !(e.Button.IsActionButton() && Game1.currentLocation.Objects.TryGetValue(tile,out var obj)
                && obj.QualifiedItemId=="(BC)"+Id)) return;
            Helper.Input.Suppress(e.Button);
            var chests=Scan(false,out bool placed);
            if(!placed) { Game1.showRedMessage("Place d’abord un coffre centralisé."); return; }
            Game1.activeClickableMenu=new Vue(chests,settings.AllowDeposit,Monitor,Quick,settings.AllLocations);
        };
    }
    static bool OnFarm(GameLocation loc)
    {
        for(int i=0;i<8 && loc!=null;i++,loc=loc.GetParentLocation())
            if(loc is Farm || loc.Name is "FarmHouse" or "Greenhouse" or "FarmCave")return true;
        return false;
    }
    List<Chest> Scan(bool farmOnly,out bool placed)
    {
            var chests=new List<Chest>();
            bool found=false;
            void Add(Chest c,bool fridge)
            {
                if(c==null || c.GlobalInventoryId!=null || chests.Contains(c) || c.GetMutex().IsLocked()) return;
                if(fridge || c.fridge.Value) { if(!settings.Fridges) return; }
                else if(!c.playerChest.Value) return;
                if(c.SpecialChestType is Chest.SpecialChestTypes.None or Chest.SpecialChestTypes.BigChest)
                    chests.Add(c);
            }
            Utility.ForEachLocation(loc=>{
                bool include=!farmOnly || OnFarm(loc);
                if(include) Add(loc.GetFridge(),true);
                foreach(var o in loc.Objects.Values)
                {
                    if(o.QualifiedItemId=="(BC)"+Id) found=true;
                    if(include && o is Chest c) Add(c,false);
                }
                return true;
            });
            placed=found;
            return chests;
    }
    string Quick()
    {
        try{
            var chests=Scan(!settings.AllLocations,out bool placed);
            if(!placed)return "Place d’abord un coffre centralisé.";
            var player=Game1.player;
            var stores=chests.Select(c=>new Stock(c.GetItemsForPlayer(player.UniqueMultiplayerID),c.GetActualCapacity())).Distinct().ToList();
            long n=Rangement.Ranger(new(player.Items,player.MaxItems,true),stores,player.CurrentToolIndex,
                it=>it is StardewValley.Object o && o is not Chest && !o.questItem.Value && !o.bigCraftable.Value && o.canBeTrashed());
            if(n>0)Game1.playSound("Ship");
            return n==0?"Aucune pile compatible avec de la place.":$"{n} objet(s) rangé(s).";
        }catch(Exception ex){
            Monitor.Log(ex.ToString(),LogLevel.Error);
            return "Rangement interrompu. Quitte sans sauvegarder.";
        }
    }
}
