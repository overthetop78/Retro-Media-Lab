# Mega Drive - corrections et pistes

## Compilation SegaEmu : doublon Dispose de MdCartridge

La compilation du module sur le code courant echoue CS0111 : deux methodes Dispose identiques en signature dans `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Cartridge/Md.Cartridge.cs`. Le fichier est inchange par rapport au commit de base 36107b1f9 ; le doublon est donc present dans cette reference. La premiere methode libere GameGenie, ActionReplay et le SVP dans des finally. La seconde ne fait que mettre le SVP a null et ne doit pas remplacer la premiere.

Occurrence obsolete a supprimer, en fin de fichier :
```csharp
    public void Dispose()
    {
        try { _gameGenie.Dispose(); }
        finally
        {
            try { _actionReplay.Dispose(); }
            finally { _svp = null; }
        }
    }
```
Implementation unique conservee, deja presente :
```csharp
    public void Dispose()
    {
        try { _gameGenie.Dispose(); }
        finally
        {
            try { _actionReplay.Dispose(); }
            finally
            {
                Svp? previous = _svp;
                _svp = null;
                previous?.Dispose();
            }
        }
    }
```

Aucun algorithme, registre ou timing modifie. Il s'agit du retrait d'un doublon de compilation ; aucune perte de fermeture de ressource, la seule implementation conservee est la plus complete. Validation par recompilation ciblee du module puis le banc existant en cours.

## Appel orphelin GameGenie

La compilation suivante revele CS0103, appel a ggenie_shutdown absent de MdCartridge, dans `Cartridge/MdCartridge.Hardware.cs`. Le composant GameGenie expose deja Dispose qui execute son propre shutdown. Aucun besoin de recreer un relais dans MdCartridge.

Avant :
```csharp
ggenie_shutdown();
```
Apres :
```csharp
_gameGenie.Dispose();
```

L'appel suivant areplay_shutdown reste inchange. Aucun comportement de mapper ni timing modifie.

Validation de compilation Release SegaEmu reussie apres les deux corrections. Le banc SG-1000 initialise puis libere ManagedCore et restaure sa reference ; il ne valide pas specifiquement un jeu SVP ni les accessoires GameGenie/ActionReplay. Aucune mesure avant/apres revendiquee pour le retrait de ces erreurs de compilation.

## Scenario FPS et moteurs

Sonic The Hedgehog (USA, Europe), cartouche originale `G:/Retro/Consoles/SEGA/Mega Drive - Genesis/Sonic The Hedgehog (USA, Europe).md`. Contexte `References/Input.MdI.Sonic.Pad3.Reference.state`, SHA-256 `B9B627772C56070EB464E237E4175E98552B04D76FE2B4C8E1F7C7073889C8E4`, scene Green Hill Zone Act 1, TIME 0:02. Ce JSON ancien ne contient pas la configuration : le banc reprend le montage catalogue MegaDrive I VA4 PAL, manette trois boutons, sans TMSS pour cette revision et donc sans BIOS distinct. L'identite integrale a la recapture doit confirmer la compatibilite du montage.

Selection explicite du banc apres restauration : M68000.UseDynamicBlocks et Z80.UseDynarec. M68000.RunCore utilise le moteur natif commun lorsque UseDynamicBlocks est vrai ; les entrees M68000 et Z80 sont relevees separement hors boucle. ManagedCore construit actuellement MachineResources avec ses indicateurs de compilation par defaut ; cette selection propre au banc ne prouve pas que toutes les options de l'interface utilisateur sont raccordees. Piste de raccordement a conserver pour l'audit, sans modification de production ici.

Chauffe 10 s puis mesure 30 s, compteur de sequences video apres trame VDP terminee. Contexte original recapture a l'identique, une trame commune en interpreteur pour l'image initiale, enfin selection du mode. Le Z80 peut etre inactif sur certaines phases du jeu : un compteur nul n'est pas artificiellement presente comme de l'execution native. L'activite M68000 est obligatoire pour valider la mesure dynarec.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 42,624 | 12,048 |
| DebugOptimized | 350,051 | 87,132 |
| Release | 361,396 | 79,956 |

Preparation du scenario validee : le build Release compile, LoadState accepte la reference historique et SaveState reproduit exactement ses octets sur ce montage. La capture actuelle confirme Sonic en partie dans Green Hill Zone Act 1. Le contexte original reste inchange.

## Blocage natif M68000 : contrat flottant contradictoire

Le passage Release dynarec echoue avant la mesure ; le passage Debug avec symboles situe exactement le rejet dans `Jit.Code.Identity.cs:45`, apres la verification structurelle reussie. Le frontend `M68000.Jit.Frontend.cs` expose `UsesGuestFloatingEnvironment => false`. ExecutionEngine reporte cette declaration dans CodeOptions. Or le Builder de M68000.IR.Builder conserve sa valeur par defaut `floatingStatusObservable = true`. CodeIdentity refuse normalement cette contradiction ; ce n'est pas une erreur de type d'opcode ni de destination terminale.

Fichier : `src/RetroMediaLab.Chips/CPU/Motorola/M68000/Execution/Services/Dynarec/M68000.IR.Builder.cs`.

Avant :
```csharp
_b = new J.Builder(key, N.StateBytes);
```
Apres :
```csharp
_b = new J.Builder(key, N.StateBytes, floatingStatusObservable: false);
```

Le M68000 ne possede pas de FPU. Cette correction aligne le bloc sur le contrat du frontend entier. Aucun controle du moteur commun n'est retire ; aucun repli interpreteur n'est ajoute. Le chemin interprete est inchange. Reprise des six mesures avec les nouveaux binaires identifies par SHA, en conservant les anciens builds des autres machines. Le meme motif existe dans C68k et reste a verifier lors de son utilisation effective.

Correction appliquee : passage Debug natif termine normalement, 362 trames en 30,047 s ; 4 935 405 entrees M68000 et 6 726 772 Z80. Les empreintes initiales CPU/video et la recapture integrale sont identiques au passage interprete. Aucune conclusion de gain : le moteur natif demeure plus lent ; cette campagne mesure la reference courante.

Six passages termines sans erreur : recapture, medias et empreintes initiales CPU/video communs ; empreintes des trois DLL conservees verifiees. Zero entree native en interpreteur et activite M68000/Z80 positive en dynarec. Premiere mesure Release interpreteur avant correction de contrat : 364,274 FPS ; mesure finale avec DLL corrigee : 361,396 FPS. Cette dispersion ne demontre aucun changement du chemin interprete.

Pistes de performance : frontend M68000 execute actuellement un corps d instruction par entree native, avec helpers memoire/timing et synchronisations ; profilage cible necessaire avant optimisation. Les compteurs de blocs ne sont pas des nombres de callbacks. Charge hote non maitrisee ; les durees reelles identiques produisent des progres invites differents. Pas de preuve de fidelite exhaustive a partir des seules empreintes initiales.
