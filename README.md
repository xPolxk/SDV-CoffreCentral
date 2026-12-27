# Coffre centralisé · Stardew Valley

Retrouve les objets de tes coffres dans un seul menu en français, en solo. Les piles compatibles s’additionnent à l’écran, même au-delà de 999 unités. Les qualités restent séparées. Les objets restent dans leurs coffres et la capacité dépend du nombre de cases disponibles.

**[Télécharger le mod 1.2.0 pour Windows x64](https://github.com/xPolxk/SDV-CoffreCentral/raw/refs/heads/main/dist/CoffreCentral-1.2.0.zip)** · [Historique](CHANGELOG.md)

## Installation et mise à jour

1. Installe [SMAPI](https://smapi.io/) et ferme le jeu. Conserve une copie de ta sauvegarde.
2. Télécharge le ZIP du mod via le lien ci-dessus. Le bouton GitHub « Download ZIP » télécharge tout le code source.
3. Extrais le dossier CoffreCentral dans le dossier Mods du jeu. Vérifie que le fichier `Mods/CoffreCentral/manifest.json` existe.
4. Pour une mise à jour, remplace les trois fichiers du mod dans le même dossier. L’archive laisse ton fichier config.json intact.
5. Lance Stardew Valley avec SMAPI. [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) est facultatif pour régler les options en jeu.

## Premier accès

Achète la recette au nain de la mine pour **2 000 po**. Fabrique le coffre avec 50 bois, 2 lingots de fer et 1 quartz. Pose-le et ouvre-le avec un clic droit. Le raccourci à distance nécessite lui aussi un coffre central posé.

Choisis une catégorie à gauche ou cherche un objet par son nom. Survole une pile pour lire sa description. Après lecture du catalogue des prix, les objets éligibles affichent leur prix de vente et la valeur de la pile.

| Commande | Effet |
| --- | --- |
| Clic gauche | Retirer jusqu’à une pile classique |
| Clic droit | Retirer une unité |
| Ctrl gauche + clic gauche | Saisir une quantité exacte, puis valider avec Entrée |
| Maj gauche + clic gauche | Retirer le maximum qui tient dans le sac |
| Molette | Parcourir les catégories ou les objets selon la position du curseur |
| F7 | Ouvrir à distance après activation dans les options |
| F8 | Déposer rapidement les objets compatibles |

À droite, les boutons permettent de déposer rapidement, de jeter une pile du sac avec confirmation, de trier le sac et de fermer le menu. Pour jeter une pile, clique sur la poubelle puis sur la pile du sac. Échap annule la sélection.

## Rangement et options

Le dépôt rapide recherche par défaut les coffres de la ferme et de ses bâtiments qui contiennent déjà une pile compatible. Il conserve la case active, les outils et les objets sans correspondance. Les dépôts manuels depuis le sac se règlent séparément.

Dans les options des mods, choisis **Coffre centralisé**. Sans menu de configuration, crée ou modifie `config.json` à côté du manifeste, jeu fermé. Voici les valeurs par défaut.

```json
{
  "Shortcut": false,
  "Key": "F7",
  "QuickKey": "F8",
  "Fridges": true,
  "AllLocations": false,
  "AllowDeposit": false
}
```

- **Fridges** inclut les réfrigérateurs accessibles.
- **AllLocations** étend le dépôt rapide aux autres zones. La consultation inclut déjà les coffres ordinaires des lieux permanents accessibles, y compris sur l’île.
- **AllowDeposit** active le dépôt manuel par clic dans le sac. Le mod privilégie le même objet, puis sa catégorie, puis une place disponible.

Les coffres occupés, les coffres Junimo, les bacs d’expédition et les stocks virtuels sont exclus. Les règles personnalisées de rangement des autres mods ne sont pas interprétées. Choisis des raccourcis distincts si tu utilises plusieurs mods de stockage.

## Compilation et tests

La version 1.2.0 a été compilée avec Stardew Valley 1.6.15 et SMAPI 4.5.2. Les tests automatisés couvrent les transferts sur inventaires simulés. Ils ne valident pas l’affichage en jeu ni la compatibilité avec tous les autres mods.

Avec un SDK .NET capable de cibler net6.0 et le jeu installé avec SMAPI, exécute ces commandes à la racine du dépôt en adaptant le chemin.

```powershell
dotnet build Coffre/Coffre.csproj -c Release "-p:GamePath=C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley"
dotnet run --project Tests/Tests.csproj
```

Copie uniquement `Coffre.dll`, `coffre.png` et `manifest.json` depuis `Coffre/bin/Release/net6.0/` dans `Mods/CoffreCentral/`. Les bibliothèques du jeu et de SMAPI sont référencées localement.
