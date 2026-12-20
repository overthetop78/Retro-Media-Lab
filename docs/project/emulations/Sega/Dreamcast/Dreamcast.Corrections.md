# Dreamcast — validation et corrections

Etat courant : six passages Dreamcast termines et captures de jeu verifiees dans les trois configurations. Les corrections SH4 demontrees par comparaison de blocs sont appliquees. Une erreur FD/BL apparue en Release ne s est pas reproduite dans la derniere repetition ; elle reste une reserve non resolue, pas une correction revendiquee.

Code conserve : contrats/types IR, gardes FD/MD, ClearFloatingStatus, puis corrections demontrees par premiere divergence : cycles partiels, permutation FR/XF, destination RTE et cle FPSCR. Les anciens essais non valides restent decrits comme historiques ; les sections de reprise en fin de document donnent le code effectivement applique et sa validation.

## Contrat IR ARM7DI

Le frontend ARM7DI declare `UsesGuestFloatingEnvironment => false`, mais son constructeur IR conservait la valeur par defaut true. Le contrat du moteur rejetterait les blocs entiers, comme pour les frontends M68000 et SH2 deja verifies. Aucune instruction ARM ni temporisation n est modifiee.

Fichier : `src/RetroMediaLab.Chips/CPU/ARM/ARM7/ARM7DI/Services/Dynarec/Arm7Di.IR.Builder.cs`.

Avant :
```csharp
_b = new J.Builder(key, N.StateBytes);
```
Apres :
```csharp
_b = new J.Builder(key, N.StateBytes, floatingStatusObservable: false);
```

## Mesures Mortal Kombat Gold — Practice

Contexte V65 obtenu par le rejeu normal MortalKombat.Pad, trois appels interpretes communs apres restauration, puis bouton A maintenu. BIOS originaux lus directement ; rendu Direct3D11 synchrone. Chauffe 10 s puis mesure 30 s, compte des images publiees. Les anciennes mesures Taxi 2 ne portent pas sur cette scene et ne constituent pas une reference avant/apres comparable.

| Configuration | Interpreteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 6,170 | — |
| DebugOptimized | 34,451 | — |
| Release | 33,521 | — |

## Ancienne sauvegarde non chargeable

La sauvegarde permanente commence par 859 (V64). DreamcastStateDeserializer refuse les versions inferieures a V65 : exception Unsupported version avant toute mesure. L ancienne reference reste intacte ; aucun patch du numero de version ni migration artificielle. Un contexte courant doit etre obtenu par demarrage normal de Taxi 2.

Preparation : apres une commande de six appels, aucune image n etait encore publiee. Le contexte avait ete sauvegarde mais le helper Capture(null) du banc levait une exception. Garde ajoutee uniquement au banc, sans modifier les cycles demandes ni le coeur.

La verification continue puis reprise montre que l absence de nouvelle image venait de l ecran VM statique, pas d un arret CPU. Une nouvelle pression B maintenue 60 appels, puis 240 appels relaches, atteint le logo Ubi Soft apres restauration. Le premier appui etait trop precoce/court pour cette etape de preparation. Aucune correction de sauvegarde ou du coeur n est justifiee par ce constat. Horloge avant 8 032 015 936 cycles, apres 9 032 928 128 ; image F074D920... .

## Choix du scenario durable

La preparation Taxi 2 a atteint le menu des missions puis, apres sa cinematique et le delai, Game Over / DELAI DEPASSE. La fenetre de 10 s de chauffe et 30 s de mesure pourrait couvrir des charges differentes entre moteurs. Aucun FPS Taxi 2 n est retenu comme reference de cette campagne. Son contexte de preparation V65 reste conserve, sans etiquette de scene jouable validee. Le scenario retenu devient Mortal Kombat Gold Practice, Cyrax contre Baraka inactif, deja documente dans Input.Dreamcast.MortalKombat.Pad.Reference.Commands.json. Le rejeu par menus remplace uniquement le contexte ancien V64 ; aucune modification de production du jeu, de la machine ou des temporisations.

Preparation du banc : une commande Python mal echappee n avait pas applique le changement de scenario, puis le shell avait lance l ancienne DLL avec Replay. Le resultat 24,557 FPS correspond au mauvais parcours Taxi 2, pas a une reference ; il a ete retire du tableau. Le script s arrete desormais sur echec et le banc valide les configurations avant initialisation.

## Premiere publication apres restauration

La scene Practice est verifiee visuellement (Cyrax, Baraka, Church). Le helper du banc supposait une image disponible apres un seul appel RunFrame ; LatestVideoFrame etait encore null apres invalidation des readbacks. Preparation commune fixee a trois appels interpretes avant selection du moteur, puis verification explicite de l image. Aucun changement de production.

Avant :
```csharp
Frame(core);
string initialCpu=Hash(core.SaveState()), initialVideo=Hash(core.LatestVideoFrame!.Pixels.Span);
```
Apres :
```csharp
for(int i=0;i<3;i++) Frame(core);
if(core.LatestVideoFrame is null) throw new InvalidOperationException("Missing initial video publication.");
string initialCpu=Hash(core.SaveState()), initialVideo=Hash(core.LatestVideoFrame.Pixels.Span);
```

Scene Practice et reprise confirmees visuellement. Nouveau contexte SHA-256 45F32201D165E2AFF843BB7F42AFCB4E55F42D594034B06D6978A38DC3698773 ; image initiale 025332C1BD699CCD48240F02B9A6A9F3E50A0169C9C628586AF2B561E170C895 ; etat machine serialise apres trois appels 9DA415123C9C0F9A511638A77FFED9E60112D32FFAA147D69C067832796E0902. Ces trois identites sont controlees avant les mesures. Le hash de la reserialisation immediate apres chargement est 288D011C... et differe du fichier source : aucune identite binaire de roundtrip n est revendiquee. Le resultat porte explicitement ce booleen, et l identite interpassages est controlee sur le contexte normalise et l image.

## Empreinte interprocessus du snapshot

L image initiale est identique mais le hash integral varie entre deux processus (9DA415... puis 29E55B...). Sh4.MemoryMappedRegisters.SerializeRegisters ecrit RecompilerContext.Raw ; Sh4ContextData contient StoreQueueWriter, un pointeur natif a l offset 376. Ce champ hote ne constitue pas un registre invite. Le banc normalise uniquement ses IntPtr.Size octets dans une copie en memoire du snapshot avant hash, apres localisation unique du contexte Raw courant. Le fichier sauvegarde et le coeur ne sont jamais modifies. La stabilite de cette empreinte doit encore etre verifiee avant publication.

L empreinte normalisee B494C322... est identique entre la preparation et le premier processus mesure ; l image 025332C1... correspond strictement. Release interpreteur : 1000 images / 30,0231528 s = 33,308 FPS, compteurs natifs SH4/ARM7/DSP nuls. DSP arrete dans ce scenario : aucune validation de son execution native ne doit etre revendiquee.

## Typage des decalages SH4

Les fichiers Sh4.IR.Builder.cs (High), Sh4.IR.Floating.cs (construction double) et Sh4.IR.Integer.Division.cs (dividende large) fournissent un compteur I64 a une operation de decalage dont le contrat exige I32. Meme defaut confirme et corrige auparavant pour SH2. Aucun changement de valeur ou de calcul.

Dans Constants/Sh4.Portable.Constants.cs, ajouter :
```csharp
internal const uint RegisterBits = sizeof(uint) * 8;
```
Dans les trois fichiers cites, remplacer :
```csharp
_b.Constant(32UL)
```
par :
```csharp
U(Sh4PortableConstants.RegisterBits)
```
L erreur initiale ClearFloatingStatus appartient au moteur commun et est detaillee dans Dynarec.Common.Problemes.Corrections.md. Le passage natif est interrompu, aucun FPS natif publie avant correction.

## Gardes SR inversees dans le frontend natif SH4

Apres correction du verificateur, le passage natif echoue avec Fatal: SH4 exception when blocked, via Helper.RaiseException. TryEmitControl inverse les conditions des deux gardes : il declenche FpuDisabled lorsque FD est nul, et l exception de privilege lorsque MD est present. Le decodeur emet precisement ces deux masques. L interpreteur RML leve FpuDisabled si FD est present et refuse une instruction privilegiee en delay slot si MD est nul. Reference independante : artifacts/References/Machines/Sega/Dreamcast/Flycast/core/hw/sh4/interpr/sh4_interpreter.cpp, test ctx->sr.FD == 1 ; sh4_cache.h identifie le mode utilisateur par sr.MD == 0.

Fichier : src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Control.cs.

Avant :
```csharp
J.Value invalid = op.Source2.Immediate == (uint)Sh4ExceptionEvent.SlotIllegalInstruction
    ? present : Zero(present);
```
Apres :
```csharp
J.Value invalid = op.Source2.Immediate == (uint)Sh4ExceptionEvent.SlotIllegalInstruction
    ? Zero(present) : present;
```
La protection BL et toutes les exceptions restent conservees. Aucun masquage d exception ni retour artificiel a l interpreteur.

## Typage des decalages ARM7DI

Apres correction des gardes SR, le passage progresse jusqu a l ARM7 audio puis echoue dans Jit.Verify sur les operandes du bloc ARM7DI. Arm7Di.IR.Data.cs emet deux compteurs de decalage I64 pour extraire/assembler les mots hauts ; le contrat exige I32, comme pour SH2 et SH4. La correction conserve les calculs et valeurs.

Dans Constants/Arm7Di.Jit.Constants.cs ajouter :
```csharp
internal const uint RegisterBits = sizeof(uint) * 8;
```
Dans Services/Dynarec/Arm7Di.IR.Data.cs, remplacer les deux occurrences :
```csharp
_b.Constant(32UL)
```
par :
```csharp
U(N.RegisterBits)
```

Le diagnostic Debug avec symboles localise le rejet restant dans Jit.IR.Verification.cs:115, contrat de decalage. Une quatrieme occurrence se trouvait dans Sh4.IR.Memory.cs, assemblage des ecritures 64 bits. Meme remplacement : `_b.Constant(32UL)` devient `U(N.RegisterBits)`. Le controle de type est conserve.

## Double comptabilisation du budget du pont SH4 — essai retire

Hypothese de diagnostic non validee en jeu ; modification retiree du code.

Trace : PC 8C000006, mode identique 00040001, variante attendue 60000000 / reelle 70000000 (BL). CommitKey reste strict et son diagnostic est complete par PC/mode/variante via la constante KeyStateError.

Analyse ayant motive cet essai : RunSlice transmet deja Context.CycleCounter au moteur comme budget maximal. L IR soustrait ensuite GuestCycles entierement avant le corps du bloc. Lors d un callback, ExecutionClock.RefreshHorizon consulte de nouveau CyclesUntilEvent ; celui-ci rend le compteur architectural deja debite, puis le moteur compare encore le cout complet du bloc a ce reste. Le bloc est ainsi debite deux fois dans la decision d echeance et peut sortir au checkpoint intermediaire avec une cle anterieure au changement de SR.

Le scheduler SH4 reste gere par le pilote entre les tranches. Le pont ne gere aucune echeance independante a ajouter au budget deja donne a Run. AdvanceCycles est deja volontairement vide pour cette meme raison. Le compteur architectural et le budget requested du moteur sont conserves ; seule la seconde limitation redondante est retiree.

Fichier : Services/Dynarec/Sh4.Jit.State.cs.

Avant :
```csharp
public ulong CyclesUntilEvent => _context.CycleCounter > 0 ? (uint)_context.CycleCounter : 0;
```
Apres :
```csharp
// RunSlice already supplies the scheduler horizon as the caller budget.
// Native blocks debit CycleCounter before their body; do not charge that horizon twice.
public ulong CyclesUntilEvent => ulong.MaxValue;
```
Aucune modification de frequence, des periodes materielles ni du budget transmis ; aucun retrait du controle CommitKey. Piste distincte pour un audit futur : checkpoints SHIL multiples dans une meme instruction et interruption asynchrone de l hote.

## Cle FPSCR perimee apres FRCHG — essai retire

La modification de Destination ci-dessous a ete retiree apres echec de la validation visuelle.

La suppression du double horizon fait progresser le passage ; nouvelle trace PC 8C168AA2 : mode attendu 00240001 / reel 00040001, variante identique 60000000. La difference est le bit FR du FPSCR. FRCHG modifie ce registre directement en IR ; Destination utilisait une copie de cle rafraichie seulement par les callbacks. Elle pouvait donc rendre la valeur anterieure.

La cle de sortie doit etre derivee du FPSCR et du SR invites effectivement executes. Les informations MMU et adresse physique conservees dans les mots de controle sont preservees. Le controle CommitKey reste strict. Ces calculs ont lieu a la sortie du bloc, sans callback supplementaire.

Dans Sh4.Portable.Constants.cs, ajouter :
```csharp
internal const ulong PhysicalKeyMask = ~((ulong)uint.MaxValue);
```
Dans Sh4.IR.Control.cs, remplacer :
```csharp
private J.Destination Destination(J.Value pc)
    => new(Extend(pc, false),
        _b.LoadState(N.KeyModeOffset, J.IrType.I64),
        _b.LoadState(N.KeyVariantOffset, J.IrType.I64));
```
par :
```csharp
private J.Destination Destination(J.Value pc)
{
    J.Value mode = _b.Binary(J.IrOp.Or,
        Extend(And(ContextWord(Sh4ContextLayout.Fpscr), N.FpscrCodeMask), false),
        _b.Binary(J.IrOp.And, _b.LoadState(N.KeyModeOffset, J.IrType.I64),
            _b.Constant(N.MmuMode), J.IrType.I64), J.IrType.I64);
    J.Value variant = _b.Binary(J.IrOp.Or,
        Extend(And(ContextWord(Sh4ContextLayout.SrStatus), N.StatusCodeMask), false),
        _b.Binary(J.IrOp.And, _b.LoadState(N.KeyVariantOffset, J.IrType.I64),
            _b.Constant(N.PhysicalKeyMask), J.IrType.I64), J.IrType.I64);
    return new(Extend(pc, false), mode, variant);
}
```

## Passage natif termine mais image corrompue — resultat rejete

Le regroupement des checkpoints presente ci-dessous est un essai retire, pas une correction livree.

Un passage Release natif termine a 6,825 FPS avec activite SH4 et ARM7 (10 546 209 / 10 137 842 entrees), mais la capture finale est une trame de points coloree, 640x479 au lieu de la scene Practice 640x480. Le chiffre est retire du referentiel : une sortie normale ne valide pas le fonctionnement invite.

Sh4.IR.Compiler.cs emet un checkpoint avant chaque micro-operation SHIL, y compris plusieurs operations de la meme instruction invitee. Une sortie differee (par exemple invalidation de code apres un acces memoire) peut reprendre au debut d une instruction partiellement executee. Les checkpoints doivent rester aux frontieres des instructions ; les points d exception conservent le meme PC et le bit delay slot.

Avant :
```csharp
foreach (Sh4ShilOpcode op in _block.Opcodes)
{
    uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
    _b.StoreState(N.InstructionPointOffset,
        _b.Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
    _b.Checkpoint(pc, 0);
```
Apres :
```csharp
uint? instructionPc = null;
bool instructionDelay = false;
foreach (Sh4ShilOpcode op in _block.Opcodes)
{
    uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
    if (instructionPc != pc || instructionDelay != op.DelaySlot)
    {
        _b.StoreState(N.InstructionPointOffset,
            _b.Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
        _b.Checkpoint(pc, 0);
        instructionPc = pc;
        instructionDelay = op.DelaySlot;
    }
```
La validation visuelle apres cette correction reste necessaire ; aucun gain de performance n est revendique.

## Etat du lot apres rejet visuel — essais retires

Le passage suivant produit 51,224 FPS / 1537 images en 30,005 s, mais la capture finale est noire. Le chiffre est rejete comme le precedent a 6,825 FPS. Une fermeture correcte, un compteur natif positif et une image initiale correcte ne prouvent pas la fidelite du moteur.

Les essais de CyclesUntilEvent=MaxValue, de cle de sortie derivee et de regroupement des checkpoints sont retires du code de production, faute de validation fonctionnelle. Les blocs precedents restent l historique explicite des propositions essayees, pas la description du code livre. Le diagnostic KeyStateError temporaire et le handler FirstChanceException du banc sont retires. Les controles CommitKey et l horizon d origine sont retablis. Aucun cumul d essais non valides n est conserve.

Restent appliquees : contrat entier ARM7DI, compteurs I32 de decalage SH4/ARM7DI, condition correcte des gardes FD/MD, et classement de ClearFloatingStatus comme effet sans resultat dans le moteur commun. Leur compilation est validee ; la validation en jeu du chemin natif reste en echec et aucun FPS dynarec Dreamcast ne doit etre retenu.

Pistes pour la suite, sans nouvelle correction speculative : comparer la premiere divergence de registres/memoire entre un bloc SH4 natif et la meme suite d instructions interpretees ; distinguer la synchronisation des mots de cle SR/FPSCR des sorties differees au milieu des micro-operations ; verifier le debit architectural des cycles avec le budget du moteur commun ; garder la scene Practice et les captures fautives comme reproducteur. Cette analyse doit preceder toute nouvelle extension du pont SH4.

Release interpreteur final, apres retrait des essais : 1006 images / 30,010959 s = 33,521 FPS, SH4/ARM7/DSP natifs 0/0/0, 640x480, empreintes initiales B494C322... / 025332C1... conservees. SHA Chips D48D84E72CCCDBCB09CDFC9CB707EEDFF209CDB56299DD92E9685D27E33FF184. Aucun comparatif causal avec les passages natifs rejetes.

DebugOptimized interpreteur : 1034 images / 30,013769 s = 34,451 FPS ; memes empreintes initiales, activite native nulle, sortie 640x480. SHA Chips 852C9566AEC2177638B83F2DB9BB54D1DB1BC80974C994C37CEF55C57DCBD085.

Debug interpreteur : 186 images / 30,148169 s = 6,170 FPS ; memes empreintes initiales, activite native nulle, sortie 640x480 et scene Practice confirmee. SHA Chips C4E86ACCDCE8A9E1C816D1F18B7E7D7A35F971A037D244C037A51BBF09890CA8. Les trois builds sont conserves sous Reference/{Debug,DebugOptimized,Release}.

Reproducteur sur les binaires stabilises : `dotnet artifacts/Tests_Machines/Sega/Dreamcast/Reference/Release/RetroMediaLab.LocalEmulationTests.dll Release Dynarec "36107b1f9 + worktree"`. Echec avant publication FPS : Invalid SH-4 portable native state dans Sh4PortableFrontend.CommitKey. SHA Chips D48D84E72CCCDBCB09CDFC9CB707EEDFF209CDB56299DD92E9685D27E33FF184. Meme contexte et meme empreinte initiale que les passages interpretes ; le probleme n est donc pas une ancienne sauvegarde V64 non chargeable. Le DSP est selectionnable mais arrete dans Practice : ce scenario ne valide pas ses instructions.

## Limites de validation et suite

Les trois passages interpreteur sont termines et leurs DLL conservees correspondent aux SHA des resultats. Les vues finales montrent toujours Cyrax et Baraka dans Church. Les images initiales et snapshots normalises sont identiques dans les trois configurations. Les durees reelles identiques produisent des progressions invitees differentes ; aucun gain causal n est tire de ces seuls FPS.

Le test unitaire permanent ClearFloatingStatus est ajoute, mais le projet Chips.Tests ne compile pas a cause de references historiques au backend SH2. Aucun test ne s est execute dans cette tentative ; detail et commande dans Dynarec.Common.Problemes.Corrections.md. Les tests hors perimetre n ont pas ete modifies.

La campagne reste suspendue sur Dreamcast natif. Il faut localiser la premiere divergence SH4 (registres, memoire, flags et frontiere d instruction) avant une nouvelle correction du pont et avant de remplir les trois cellules dynarec. Les resultats natifs rejetes restent uniquement des diagnostics. Aucun commit effectue.

## Reprise : comparaison des blocs avant correction

Le mode CompareBlocks du banc existant compare le corps IR compile a la meme suite d opcodes executee par le chemin interprete natif-froid, avec les memes registres/RAM au depart. Le terminal est arrete uniquement pour isoler un bloc ; aucun opcode ni garde du corps n est change. Les cycles internes et caches de cle non architecturaux sont exclus de la comparaison des registres, et leur trace est conservee separement. Le premier lancement du diagnostic oubliait d activer Configuration.DynarecEnabled, alors que la capture protege les pages de code : PrepareManagedRamWrite restait desactive et provoquait une violation d acces. La selection est corrigee dans le banc uniquement, pour utiliser les vraies protections et invalidations du moteur. Aucun defaut de production n est deduit de cette erreur de preparation.

La mise au point du comparateur a egalement montre que le pilote doit declarer le thread proprietaire comme dans Run : sinon une ecriture est traitee comme une invalidation externe et demande Stop. Le comparateur sauvegarde/restaure ce champ dans finally. Le premier ecart obtenu sans ce protocole est rejete comme diagnostic du banc, et non comme preuve d une traduction erronee.

## Premiere divergence mesuree : debit partiel des blocs SH4

CompareBlocks, deuxieme bloc 8C0465A0, 12 cycles : registres et RAM identiques a l oracle, mais 25 cycles architecturaux pour 13 cycles publies au moteur. L ecriture 2016 en 8C0465A4 touche une page de code et provoque CodeChanged en 8C0465A6. Le bloc complet est predebite alors que tous les checkpoints publient zero cycle. Correction ciblee : reprendre les prefixes du decodeur existant, conserver le predebit et rembourser le reliquat non execute aux sorties ordinaires. Le branchement et son delay slot restent indivisibles ; les callbacks portent leur position relative. Les chemins d exception conservent leur traitement anterieur, sans remboursement supplementaire. La revision ABI native passe a 2, sans changement du format de sauvegarde machine. Aucun gain FPS revendique avant validation.

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Block.Manager.Contracts.cs`

Avant :
```csharp
    internal uint GuestCycles { get; set; }
```

Apres :
```csharp
    internal uint GuestCycles { get; set; }
    internal float TimingClockMegahertz { get; set; }
    internal Dictionary<int, uint> InstructionCyclesBefore { get; } = [];
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Decoder.cs`

Avant :
```csharp
    internal void UpdateBlockCycles(Sh4RuntimeBlockInfo block, ushort opcode) =>
        block.GuestCycles += (uint)_cycles.CountCycles(opcode);
```

Apres :
```csharp
    internal void UpdateBlockCycles(Sh4RuntimeBlockInfo block, ushort opcode)
    {
        block.InstructionCyclesBefore[unchecked((int)(_state.Cpu.ProgramCounter - block.VirtualAddress))] = block.GuestCycles;
        block.GuestCycles += (uint)_cycles.CountCycles(opcode);
    }
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.Decoder.cs`

Avant :
```csharp
        _block = block;
        SetupState
```

Apres :
```csharp
        _block = block;
        block.TimingClockMegahertz = driver.Sh4Clock;
        SetupState
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Portable.Constants.cs`

Avant :
```csharp
    internal const int InstructionPointOffset = 400;
```

Apres :
```csharp
    internal const int InstructionPointOffset = 400;
    internal const int PrepaidCyclesOffset = InstructionPointOffset + sizeof(ulong);
    internal const float NominalClockMegahertz = 200f;
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Constants/Sh4.Portable.Constants.cs`

Avant :
```csharp
FrontendRevision = 1, StateRevision = 1, HelperRevision = 1
```

Apres :
```csharp
FrontendRevision = 1, StateRevision = 2, HelperRevision = 1
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Compiler.cs`

Avant :
```csharp
internal sealed partial class Sh4PortableEmitter
{
```

Apres :
```csharp
internal sealed partial class Sh4PortableEmitter
{
    private uint _callbackCycleOffset;

    private uint InstructionCyclesBefore(Sh4ShilOpcode op)
    {
        uint cycles = _block.InstructionCyclesBefore[op.GuestOffset];
        return (uint)MathF.Round(cycles * N.NominalClockMegahertz /
            Math.Max(1f, _block.TimingClockMegahertz), MidpointRounding.AwayFromZero);
    }

```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Compiler.cs`

Avant :
```csharp
        foreach (Sh4ShilOpcode op in _block.Opcodes)
        {
            uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
            _b.StoreState(N.InstructionPointOffset,
                _b.Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
            _b.Checkpoint(pc, 0);
```

Apres :
```csharp
        _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles));
        int previousOffset = -1;
        uint checkpointCycles = 0;
        foreach (Sh4ShilOpcode op in _block.Opcodes)
        {
            uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
            if (previousOffset != op.GuestOffset)
            {
                uint before = InstructionCyclesBefore(op);
                _b.StoreState(N.InstructionPointOffset,
                    _b.Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
                if (!op.DelaySlot)
                {
                    _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles - before));
                    _b.Checkpoint(pc, before);
                    checkpointCycles = before;
                }
                _callbackCycleOffset = before - checkpointCycles;
                previousOffset = op.GuestOffset;
            }
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Compiler.cs`

Avant :
```csharp
        J.Destination next = FinishGuestBlock();
```

Apres :
```csharp
        _b.StoreState(N.PrepaidCyclesOffset, U(0));
        _callbackCycleOffset = _block.GuestCycles - checkpointCycles;
        J.Destination next = FinishGuestBlock();
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Control.cs`

Avant :
```csharp
=> _b.Call((int)helper, null, values);
```

Apres :
```csharp
=> _b.Call((int)helper, null, values, _callbackCycleOffset);
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Floating.Special.cs`

Avant :
```csharp
=> _b.Call((int)helper, result, values);
```

Apres :
```csharp
=> _b.Call((int)helper, result, values, _callbackCycleOffset);
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Memory.cs`

Avant :
```csharp
? J.IrType.I64 : J.IrType.I32, access);
```

Apres :
```csharp
? J.IrType.I64 : J.IrType.I32, access, _callbackCycleOffset);
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Memory.cs`

Avant :
```csharp
_b.Write(wideAddress, value, access);
```

Apres :
```csharp
_b.Write(wideAddress, value, access, _callbackCycleOffset);
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.State.cs`

Avant :
```csharp
        if (address != unchecked((uint)key.Pc))
```

Apres :
```csharp
        bool delaySlot = (point >> 32) != 0;
        if (address != unchecked((uint)key.Pc) &&
            !(delaySlot && unchecked(address - sizeof(ushort)) == unchecked((uint)key.Pc)))
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.State.cs`

Avant :
```csharp
    public void CommitKey(J.Key key)
    {
        _context.ProgramCounter
```

Apres :
```csharp
    public void CommitKey(J.Key key)
    {
        uint prepaid = *(uint*)(_context.NativeAddress + N.PrepaidCyclesOffset);
        AbandonPrepayment();
        if (_context.CpuRunning)
            _context.CycleCounter += checked((int)prepaid);
        _context.ProgramCounter
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.State.cs`

Avant :
```csharp
    public ulong CyclesUntilEvent => _context.CycleCounter > 0 ? (uint)_context.CycleCounter : 0;
```

Apres :
```csharp
    internal void AbandonPrepayment()
        => *(uint*)(_context.NativeAddress + N.PrepaidCyclesOffset) = 0;

    public ulong CyclesUntilEvent => (ulong)Math.Max(0L,
        (long)_context.CycleCounter + *(uint*)(_context.NativeAddress + N.PrepaidCyclesOffset));
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Callbacks.cs`

Avant :
```csharp
                        second == 1 ? Sh4ExceptionEvent.SlotIllegalInstruction : Sh4ExceptionEvent.IllegalInstruction);
                    break;
```

Apres :
```csharp
                        second == 1 ? Sh4ExceptionEvent.SlotIllegalInstruction : Sh4ExceptionEvent.IllegalInstruction);
                    AbandonPrepayment();
                    break;
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Callbacks.cs`

Avant :
```csharp
                    result.Low = unchecked((uint)Sh4OpcodeTable.ExecuteProtectedFallback((nint)_context.NativeAddress, first, second));
                    break;
```

Apres :
```csharp
                    result.Low = unchecked((uint)Sh4OpcodeTable.ExecuteProtectedFallback((nint)_context.NativeAddress, first, second));
                    if (result.Low != 0) AbandonPrepayment();
                    break;
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.Callbacks.cs`

Avant :
```csharp
                case N.Helper.RaiseException: _context.RaiseException(first, (Sh4ExceptionEvent)second); break;
```

Apres :
```csharp
                case N.Helper.RaiseException:
                    _context.RaiseException(first, (Sh4ExceptionEvent)second);
                    AbandonPrepayment();
                    break;
```

### `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Sh4.RecompilerDriver.cs`

Avant :
```csharp
                    catch (Sh4InstructionException exception)
                    {
                        Context.RaiseException
```

Apres :
```csharp
                    catch (Sh4InstructionException exception)
                    {
                        _portableFrontend.AbandonPrepayment();
                        Context.RaiseException
```

### Ajustement de la correction : positions des Guard

La premiere execution est rejetee par Verify : les anciens Guard a zero deviennent invalides apres les checkpoints non nuls. Ce rejet provient de la correction en cours. Les sorties portent maintenant la meme position absolue que leur instruction, sans relacher le verificateur.

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.IR.Compiler.cs`

Avant :
```csharp
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private uint _callbackCycleOffset;

    private uint InstructionCyclesBefore(Sh4ShilOpcode op)
    {
        uint cycles = _block.InstructionCyclesBefore[op.GuestOffset];
        return (uint)MathF.Round(cycles * N.NominalClockMegahertz /
            Math.Max(1f, _block.TimingClockMegahertz), MidpointRounding.AwayFromZero);
    }

    internal J.IrBlock Compile(ReadOnlySpan<byte> snapshot, ReadOnlySpan<J.Dependency> dependencies,
        uint codeAddress, ReadOnlySpan<byte> rawCode)
    {
        if (_block.GuestCycles == 0 || snapshot.IsEmpty ||
            (!rawCode.IsEmpty && rawCode.Length != _block.GuestCodeSize))
            throw new InvalidOperationException(N.StateError);
        _b.Checkpoint(_key.Pc, 0);
        _b.StoreState(N.InstructionPointOffset, _b.Constant(_key.Pc));
        if (!rawCode.IsEmpty) CheckCapturedCode(codeAddress, rawCode);
        ContextWord(Sh4ContextLayout.CycleCounter,
            Sub(ContextWord(Sh4ContextLayout.CycleCounter), U(_block.GuestCycles)));
        _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles));
        int previousOffset = -1;
        uint checkpointCycles = 0;
        foreach (Sh4ShilOpcode op in _block.Opcodes)
        {
            uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
            if (previousOffset != op.GuestOffset)
            {
                uint before = InstructionCyclesBefore(op);
                _b.StoreState(N.InstructionPointOffset,
                    _b.Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
                if (!op.DelaySlot)
                {
                    _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles - before));
                    _b.Checkpoint(pc, before);
                    checkpointCycles = before;
                }
                _callbackCycleOffset = before - checkpointCycles;
                previousOffset = op.GuestOffset;
            }
            if (TryEmitTypedFloating(op)) continue;
            if (op.Operation == shop_ifb)
            {
                if (op.Source1.Immediate != 0)
                    ContextWord(Sh4ContextLayout.Pc, U(op.Source2.Immediate));
                J.Value failed = CallValue(N.Helper.Fallback, J.IrType.I32,
                    U(op.Source3.Immediate), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
                _b.Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, 0);
                continue;
            }
            if (!(TryEmitInteger(op) || TryEmitCarry(op) || TryEmitComparison(op) ||
                  TryEmitDivision(op) || TryEmitMemory(op) || TryEmitControl(op) ||
                  TryEmitFloating(op) || TryEmitSpecialFloating(op)))
                throw new InvalidOperationException(N.StateError);
        }
        _b.StoreState(N.PrepaidCyclesOffset, U(0));
        _callbackCycleOffset = _block.GuestCycles - checkpointCycles;
        J.Destination next = FinishGuestBlock();
        J.Value mmu = _b.Binary(J.IrOp.And,
            _b.LoadState(N.KeyModeOffset, J.IrType.I64), _b.Constant(N.MmuMode), J.IrType.I64);
        J.Value translated = _b.Binary(J.IrOp.LessUnsigned, _b.Constant(0UL), mmu, J.IrType.I32);
        _b.Guard(translated, next, J.Exit.Stopped, _block.GuestCycles);
        return _b.Finish(
            new J.Terminal(J.Value.None, next, next, _block.GuestCycles, J.Exit.Dispatch),
            snapshot, dependencies);
    }
}

```
Apres :
```csharp
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private uint _callbackCycleOffset;
    private uint _instructionCycles;

    private uint InstructionCyclesBefore(Sh4ShilOpcode op)
    {
        uint cycles = _block.InstructionCyclesBefore[op.GuestOffset];
        return (uint)MathF.Round(cycles * N.NominalClockMegahertz /
            Math.Max(1f, _block.TimingClockMegahertz), MidpointRounding.AwayFromZero);
    }

    internal J.IrBlock Compile(ReadOnlySpan<byte> snapshot, ReadOnlySpan<J.Dependency> dependencies,
        uint codeAddress, ReadOnlySpan<byte> rawCode)
    {
        if (_block.GuestCycles == 0 || snapshot.IsEmpty ||
            (!rawCode.IsEmpty && rawCode.Length != _block.GuestCodeSize))
            throw new InvalidOperationException(N.StateError);
        _b.Checkpoint(_key.Pc, 0);
        _b.StoreState(N.InstructionPointOffset, _b.Constant(_key.Pc));
        if (!rawCode.IsEmpty) CheckCapturedCode(codeAddress, rawCode);
        ContextWord(Sh4ContextLayout.CycleCounter,
            Sub(ContextWord(Sh4ContextLayout.CycleCounter), U(_block.GuestCycles)));
        _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles));
        int previousOffset = -1;
        uint checkpointCycles = 0;
        foreach (Sh4ShilOpcode op in _block.Opcodes)
        {
            uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
            if (previousOffset != op.GuestOffset)
            {
                uint before = InstructionCyclesBefore(op);
                _instructionCycles = before;
                _b.StoreState(N.InstructionPointOffset,
                    _b.Constant((ulong)pc | (op.DelaySlot ? 1UL << 32 : 0UL)));
                if (!op.DelaySlot)
                {
                    _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles - before));
                    _b.Checkpoint(pc, before);
                    checkpointCycles = before;
                }
                _callbackCycleOffset = before - checkpointCycles;
                previousOffset = op.GuestOffset;
            }
            if (TryEmitTypedFloating(op)) continue;
            if (op.Operation == shop_ifb)
            {
                if (op.Source1.Immediate != 0)
                    ContextWord(Sh4ContextLayout.Pc, U(op.Source2.Immediate));
                J.Value failed = CallValue(N.Helper.Fallback, J.IrType.I32,
                    U(op.Source3.Immediate), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
                _b.Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, _instructionCycles);
                continue;
            }
            if (!(TryEmitInteger(op) || TryEmitCarry(op) || TryEmitComparison(op) ||
                  TryEmitDivision(op) || TryEmitMemory(op) || TryEmitControl(op) ||
                  TryEmitFloating(op) || TryEmitSpecialFloating(op)))
                throw new InvalidOperationException(N.StateError);
        }
        _b.StoreState(N.PrepaidCyclesOffset, U(0));
        _callbackCycleOffset = _block.GuestCycles - checkpointCycles;
        J.Destination next = FinishGuestBlock();
        J.Value mmu = _b.Binary(J.IrOp.And,
            _b.LoadState(N.KeyModeOffset, J.IrType.I64), _b.Constant(N.MmuMode), J.IrType.I64);
        J.Value translated = _b.Binary(J.IrOp.LessUnsigned, _b.Constant(0UL), mmu, J.IrType.I32);
        _b.Guard(translated, next, J.Exit.Stopped, _block.GuestCycles);
        return _b.Finish(
            new J.Terminal(J.Value.None, next, next, _block.GuestCycles, J.Exit.Dispatch),
            snapshot, dependencies);
    }
}

```

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.IR.Control.cs`

Avant :
```csharp
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4BlockEndType;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private void Call(N.Helper helper, params J.Value[] values)
        => _b.Call((int)helper, null, values, _callbackCycleOffset);

    private J.Value ContextWord(uint offset) => _b.LoadState(checked((int)offset), J.IrType.I32);
    private void ContextWord(uint offset, J.Value value) => _b.StoreState(checked((int)offset), value);

    private J.Destination Destination(J.Value pc)
        => new(Extend(pc, false),
            _b.LoadState(N.KeyModeOffset, J.IrType.I64),
            _b.LoadState(N.KeyVariantOffset, J.IrType.I64));

    private bool TryEmitControl(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_jdyn:
            case shop_jcond:
            {
                J.Value value = Read(op.Source1);
                if (!op.Source2.IsNull) value = Add(value, Read(op.Source2));
                Write(op.Destination, value);
                return true;
            }
            case shop_sync_sr:
                Call(N.Helper.SyncSr);
                return true;
            case shop_sync_fpscr:
                Call(N.Helper.SyncFpscr);
                return true;
            case shop_pref:
                Call(N.Helper.Prefetch, Read(op.Source1));
                return true;
            case shop_guard_sr:
            {
                J.Value present = NonZero(And(ContextWord(Sh4ContextLayout.SrStatus), op.Source3.Immediate));
                J.Value invalid = op.Source2.Immediate == (uint)Sh4ExceptionEvent.SlotIllegalInstruction
                    ? Zero(present) : present;
                _b.BeginIf(invalid);
                Call(N.Helper.RaiseException, U(op.Source1.Immediate), U(op.Source2.Immediate));
                J.Value pc = ContextWord(Sh4ContextLayout.Pc);
                _b.Guard(U(1), Destination(pc), J.Exit.Stopped, 0);
                _b.EndIf();
                return true;
            }
            case shop_illegal:
                Call(N.Helper.Illegal, Read(op.Source1), Read(op.Source2));
                _b.Guard(U(1), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, 0);
                return true;
            case shop_debug_1:
                Call(N.Helper.Debug1, Read(op.Source1));
                return true;
            case shop_debug_3:
                Call(N.Helper.Debug3, Read(op.Source1), Read(op.Source2), Read(op.Source3));
                return true;
            default:
                return false;
        }
    }

    private J.Destination FinishGuestBlock()
    {
        J.Value pc;
        switch (_block.BlockType)
        {
            case BET_StaticJump:
            case BET_StaticCall:
                pc = U(_block.BranchAddress);
                break;
            case BET_Cond_0:
            case BET_Cond_1:
            {
                J.Value condition = _block.HasConditionalJump
                    ? ContextWord(Sh4ContextLayout.DynamicPc)
                    : ContextWord(Sh4ContextLayout.SrT);
                condition = _b.Binary(J.IrOp.Equal, condition, U((uint)_block.BlockType & 1u), J.IrType.I32);
                pc = _b.Choose(condition, U(_block.BranchAddress), U(_block.NextAddress));
                break;
            }
            case BET_DynamicJump:
            case BET_DynamicCall:
            case BET_DynamicRet:
            case BET_DynamicIntr:
                pc = ContextWord(Sh4ContextLayout.DynamicPc);
                break;
            case BET_StaticIntr:
                pc = U(_block.NextAddress);
                break;
            default:
                throw new InvalidOperationException(N.StateError);
        }
        ContextWord(Sh4ContextLayout.Pc, pc);
        if (_block.BlockType is BET_StaticIntr or BET_DynamicIntr)
            Call(N.Helper.UpdateInterrupts);
        return Destination(ContextWord(Sh4ContextLayout.Pc));
    }
}

```
Apres :
```csharp
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4BlockEndType;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private void Call(N.Helper helper, params J.Value[] values)
        => _b.Call((int)helper, null, values, _callbackCycleOffset);

    private J.Value ContextWord(uint offset) => _b.LoadState(checked((int)offset), J.IrType.I32);
    private void ContextWord(uint offset, J.Value value) => _b.StoreState(checked((int)offset), value);

    private J.Destination Destination(J.Value pc)
        => new(Extend(pc, false),
            _b.LoadState(N.KeyModeOffset, J.IrType.I64),
            _b.LoadState(N.KeyVariantOffset, J.IrType.I64));

    private bool TryEmitControl(Sh4ShilOpcode op)
    {
        switch (op.Operation)
        {
            case shop_jdyn:
            case shop_jcond:
            {
                J.Value value = Read(op.Source1);
                if (!op.Source2.IsNull) value = Add(value, Read(op.Source2));
                Write(op.Destination, value);
                return true;
            }
            case shop_sync_sr:
                Call(N.Helper.SyncSr);
                return true;
            case shop_sync_fpscr:
                Call(N.Helper.SyncFpscr);
                return true;
            case shop_pref:
                Call(N.Helper.Prefetch, Read(op.Source1));
                return true;
            case shop_guard_sr:
            {
                J.Value present = NonZero(And(ContextWord(Sh4ContextLayout.SrStatus), op.Source3.Immediate));
                J.Value invalid = op.Source2.Immediate == (uint)Sh4ExceptionEvent.SlotIllegalInstruction
                    ? Zero(present) : present;
                _b.BeginIf(invalid);
                Call(N.Helper.RaiseException, U(op.Source1.Immediate), U(op.Source2.Immediate));
                J.Value pc = ContextWord(Sh4ContextLayout.Pc);
                _b.Guard(U(1), Destination(pc), J.Exit.Stopped, _instructionCycles);
                _b.EndIf();
                return true;
            }
            case shop_illegal:
                Call(N.Helper.Illegal, Read(op.Source1), Read(op.Source2));
                _b.Guard(U(1), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, _instructionCycles);
                return true;
            case shop_debug_1:
                Call(N.Helper.Debug1, Read(op.Source1));
                return true;
            case shop_debug_3:
                Call(N.Helper.Debug3, Read(op.Source1), Read(op.Source2), Read(op.Source3));
                return true;
            default:
                return false;
        }
    }

    private J.Destination FinishGuestBlock()
    {
        J.Value pc;
        switch (_block.BlockType)
        {
            case BET_StaticJump:
            case BET_StaticCall:
                pc = U(_block.BranchAddress);
                break;
            case BET_Cond_0:
            case BET_Cond_1:
            {
                J.Value condition = _block.HasConditionalJump
                    ? ContextWord(Sh4ContextLayout.DynamicPc)
                    : ContextWord(Sh4ContextLayout.SrT);
                condition = _b.Binary(J.IrOp.Equal, condition, U((uint)_block.BlockType & 1u), J.IrType.I32);
                pc = _b.Choose(condition, U(_block.BranchAddress), U(_block.NextAddress));
                break;
            }
            case BET_DynamicJump:
            case BET_DynamicCall:
            case BET_DynamicRet:
            case BET_DynamicIntr:
                pc = ContextWord(Sh4ContextLayout.DynamicPc);
                break;
            case BET_StaticIntr:
                pc = U(_block.NextAddress);
                break;
            default:
                throw new InvalidOperationException(N.StateError);
        }
        ContextWord(Sh4ContextLayout.Pc, pc);
        if (_block.BlockType is BET_StaticIntr or BET_DynamicIntr)
            Call(N.Helper.UpdateInterrupts);
        return Destination(ContextWord(Sh4ContextLayout.Pc));
    }
}

```

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.IR.Floating.Status.cs`

Avant :
```csharp
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private J.Value OrdinaryFloatingOperand(Sh4ShilParameter parameter, bool wide, bool allowZero)
    {
        J.Value bits = FloatingBits(parameter, wide);
        J.IrType integer = wide ? J.IrType.I64 : J.IrType.I32;
        J.Value mask = wide ? _b.Constant(0x7FFFFFFFFFFFFFFFUL) : U(N.FloatMagnitude);
        J.Value exponentMask = wide ? _b.Constant(0x7FF0000000000000UL) : U(N.FloatInfinity);
        J.Value zero = wide ? _b.Constant(0UL) : U(0);
        J.Value magnitude = _b.Binary(J.IrOp.And, bits, mask, integer);
        J.Value exponent = _b.Binary(J.IrOp.And, magnitude, exponentMask, integer);
        J.Value nonzeroExponent = Zero(_b.Binary(J.IrOp.Equal, exponent, zero, J.IrType.I32));
        J.Value finite = Zero(_b.Binary(J.IrOp.Equal, exponent, exponentMask, J.IrType.I32));
        J.Value ordinary = Binary(J.IrOp.And, nonzeroExponent, finite);
        return allowZero ? Or(ordinary, _b.Binary(J.IrOp.Equal, magnitude, zero, J.IrType.I32)) : ordinary;
    }

    private void PublishFloatingStatus(J.Value status)
    {
        J.Value causes = Or(Binary(J.IrOp.ShiftRight, And(status, 16), U(4)),
            Or(Binary(J.IrOp.ShiftRight, And(status, 8), U(2)),
                Or(And(status, 4), Or(Binary(J.IrOp.ShiftLeft, And(status, 2), U(2)),
                    Binary(J.IrOp.ShiftLeft, And(status, 1), U(4))))));
        J.Value previous = ContextWord(Sh4ContextLayout.Fpscr);
        ContextWord(Sh4ContextLayout.Fpscr,
            Or(And(previous, ~(0x3Fu << 12)), Or(
                Binary(J.IrOp.ShiftLeft, causes, U(12)),
                Binary(J.IrOp.ShiftLeft, causes, U(2)))));
    }

    private void EmitProtectedFloating(Sh4ShilOpcode op)
    {
        uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
        ContextWord(Sh4ContextLayout.Pc, U(unchecked(pc + sizeof(ushort))));
        J.Value failed = CallValue(N.Helper.FloatProtected, J.IrType.I32,
            U(op.GuestOpcode), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
        _b.Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, 0);
    }

    private void EmitTypedFloatingConversion(Sh4ShilOpcode op)
    {
        bool wide = op.DoublePrecision;
        bool toInteger = op.Operation == shop_cvt_f2i_t;
        J.Value safe;
        if (toInteger)
        {
            J.IrType integer = wide ? J.IrType.I64 : J.IrType.I32;
            J.Value bits = FloatingBits(op.Source1, wide);
            J.Value mask = wide ? _b.Constant(0x7FFFFFFFFFFFFFFFUL) : U(N.FloatMagnitude);
            J.Value magnitude = _b.Binary(J.IrOp.And, bits, mask, integer);
            J.Value limit = wide ? _b.Constant(0x41E0000000000000UL) : U(0x4F000000);
            safe = Binary(J.IrOp.And, OrdinaryFloatingOperand(op.Source1, wide, true),
                _b.Binary(J.IrOp.LessUnsigned, magnitude, limit, J.IrType.I32));
        }
        else
        {
            safe = Zero(And(ContextWord(Sh4ContextLayout.Fpscr), 7u << 7));
        }
        _b.BeginIf(safe);
        _b.ClearFloatingStatus();
        if (toInteger)
        {
            Write(op.Destination, _b.TruncateFloatToSignedInteger(Floating(op.Source1, wide)));
            // Le chemin existant efface les causes pour toute conversion normale vers I32.
            // Une valeur hors plage, y compris le résultat sentinelle INT_MIN, reste protégée.
            PublishFloatingStatus(U(0));
        }
        else
        {
            J.Value result = _b.SignedIntegerToFloat(Read(op.Source1), wide ? J.IrType.F64 : J.IrType.F32);
            WriteFloating(op.Destination, result, wide, normalizeNaN: false);
            PublishFloatingStatus(wide ? U(0) : _b.ReadFloatingStatus());
        }
        _b.EndIf();
        _b.BeginIf(Zero(safe));
        EmitProtectedFloating(op);
        _b.EndIf();
    }

    private bool TryEmitTypedFloating(Sh4ShilOpcode op)
    {
        if (!op.HasFpscrEffects) return false;
        if (op.Operation is shop_cvt_f2i_t or shop_cvt_i2f_n or shop_cvt_i2f_z)
        {
            EmitTypedFloatingConversion(op);
            return true;
        }
        bool compare = op.Operation is shop_fseteq or shop_fsetgt;
        bool root = op.Operation is shop_fsqrt or shop_fsrra;
        bool fused = op.Operation == shop_fmac;
        bool arithmetic = op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv;
        if (fused && (!HardwareFmaAvailable || Sh4Configuration.RollbackEnabled || op.DoublePrecision))
        {
            EmitProtectedFloating(op);
            return true;
        }
        if (!(compare || root || arithmetic || fused))
        {
            EmitProtectedFloating(op);
            return true;
        }
        bool wide = op.DoublePrecision;
        J.Value safe = OrdinaryFloatingOperand(op.Source1, wide, op.Operation != shop_fsrra);
        if (!root)
            safe = Binary(J.IrOp.And, safe,
                OrdinaryFloatingOperand(op.Source2, wide, op.Operation != shop_fdiv));
        if (fused)
            safe = Binary(J.IrOp.And, safe, OrdinaryFloatingOperand(op.Source3, false, true));
        if (root)
        {
            J.Value bits = FloatingBits(op.Source1, wide);
            J.Value zero = wide ? _b.Constant(0UL) : U(0);
            safe = Binary(J.IrOp.And, safe, Zero(_b.Binary(J.IrOp.LessSigned, bits, zero, J.IrType.I32)));
        }
        if (!compare)
            safe = Binary(J.IrOp.And, safe, Zero(And(ContextWord(Sh4ContextLayout.Fpscr),
                op.Operation == shop_fsrra ? 1u << 7 : 7u << 7)));

        _b.BeginIf(safe);
        _b.ClearFloatingStatus();
        bool emitted = TryEmitFloating(op) || TryEmitSpecialFloating(op);
        if (!emitted) throw new InvalidOperationException(N.StateError);
        if (compare) PublishFloatingStatus(U(0));
        else if (op.Operation == shop_fsrra) PublishFloatingStatus(U(16));
        else PublishFloatingStatus(_b.ReadFloatingStatus());
        _b.EndIf();
        _b.BeginIf(Zero(safe));
        EmitProtectedFloating(op);
        _b.EndIf();
        return true;
    }
}

```
Apres :
```csharp
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private J.Value OrdinaryFloatingOperand(Sh4ShilParameter parameter, bool wide, bool allowZero)
    {
        J.Value bits = FloatingBits(parameter, wide);
        J.IrType integer = wide ? J.IrType.I64 : J.IrType.I32;
        J.Value mask = wide ? _b.Constant(0x7FFFFFFFFFFFFFFFUL) : U(N.FloatMagnitude);
        J.Value exponentMask = wide ? _b.Constant(0x7FF0000000000000UL) : U(N.FloatInfinity);
        J.Value zero = wide ? _b.Constant(0UL) : U(0);
        J.Value magnitude = _b.Binary(J.IrOp.And, bits, mask, integer);
        J.Value exponent = _b.Binary(J.IrOp.And, magnitude, exponentMask, integer);
        J.Value nonzeroExponent = Zero(_b.Binary(J.IrOp.Equal, exponent, zero, J.IrType.I32));
        J.Value finite = Zero(_b.Binary(J.IrOp.Equal, exponent, exponentMask, J.IrType.I32));
        J.Value ordinary = Binary(J.IrOp.And, nonzeroExponent, finite);
        return allowZero ? Or(ordinary, _b.Binary(J.IrOp.Equal, magnitude, zero, J.IrType.I32)) : ordinary;
    }

    private void PublishFloatingStatus(J.Value status)
    {
        J.Value causes = Or(Binary(J.IrOp.ShiftRight, And(status, 16), U(4)),
            Or(Binary(J.IrOp.ShiftRight, And(status, 8), U(2)),
                Or(And(status, 4), Or(Binary(J.IrOp.ShiftLeft, And(status, 2), U(2)),
                    Binary(J.IrOp.ShiftLeft, And(status, 1), U(4))))));
        J.Value previous = ContextWord(Sh4ContextLayout.Fpscr);
        ContextWord(Sh4ContextLayout.Fpscr,
            Or(And(previous, ~(0x3Fu << 12)), Or(
                Binary(J.IrOp.ShiftLeft, causes, U(12)),
                Binary(J.IrOp.ShiftLeft, causes, U(2)))));
    }

    private void EmitProtectedFloating(Sh4ShilOpcode op)
    {
        uint pc = unchecked(_block.VirtualAddress + (uint)op.GuestOffset);
        ContextWord(Sh4ContextLayout.Pc, U(unchecked(pc + sizeof(ushort))));
        J.Value failed = CallValue(N.Helper.FloatProtected, J.IrType.I32,
            U(op.GuestOpcode), U(unchecked(pc - (op.DelaySlot ? 1u : 0u))));
        _b.Guard(NonZero(failed), Destination(ContextWord(Sh4ContextLayout.Pc)), J.Exit.Stopped, _instructionCycles);
    }

    private void EmitTypedFloatingConversion(Sh4ShilOpcode op)
    {
        bool wide = op.DoublePrecision;
        bool toInteger = op.Operation == shop_cvt_f2i_t;
        J.Value safe;
        if (toInteger)
        {
            J.IrType integer = wide ? J.IrType.I64 : J.IrType.I32;
            J.Value bits = FloatingBits(op.Source1, wide);
            J.Value mask = wide ? _b.Constant(0x7FFFFFFFFFFFFFFFUL) : U(N.FloatMagnitude);
            J.Value magnitude = _b.Binary(J.IrOp.And, bits, mask, integer);
            J.Value limit = wide ? _b.Constant(0x41E0000000000000UL) : U(0x4F000000);
            safe = Binary(J.IrOp.And, OrdinaryFloatingOperand(op.Source1, wide, true),
                _b.Binary(J.IrOp.LessUnsigned, magnitude, limit, J.IrType.I32));
        }
        else
        {
            safe = Zero(And(ContextWord(Sh4ContextLayout.Fpscr), 7u << 7));
        }
        _b.BeginIf(safe);
        _b.ClearFloatingStatus();
        if (toInteger)
        {
            Write(op.Destination, _b.TruncateFloatToSignedInteger(Floating(op.Source1, wide)));
            // Le chemin existant efface les causes pour toute conversion normale vers I32.
            // Une valeur hors plage, y compris le résultat sentinelle INT_MIN, reste protégée.
            PublishFloatingStatus(U(0));
        }
        else
        {
            J.Value result = _b.SignedIntegerToFloat(Read(op.Source1), wide ? J.IrType.F64 : J.IrType.F32);
            WriteFloating(op.Destination, result, wide, normalizeNaN: false);
            PublishFloatingStatus(wide ? U(0) : _b.ReadFloatingStatus());
        }
        _b.EndIf();
        _b.BeginIf(Zero(safe));
        EmitProtectedFloating(op);
        _b.EndIf();
    }

    private bool TryEmitTypedFloating(Sh4ShilOpcode op)
    {
        if (!op.HasFpscrEffects) return false;
        if (op.Operation is shop_cvt_f2i_t or shop_cvt_i2f_n or shop_cvt_i2f_z)
        {
            EmitTypedFloatingConversion(op);
            return true;
        }
        bool compare = op.Operation is shop_fseteq or shop_fsetgt;
        bool root = op.Operation is shop_fsqrt or shop_fsrra;
        bool fused = op.Operation == shop_fmac;
        bool arithmetic = op.Operation is shop_fadd or shop_fsub or shop_fmul or shop_fdiv;
        if (fused && (!HardwareFmaAvailable || Sh4Configuration.RollbackEnabled || op.DoublePrecision))
        {
            EmitProtectedFloating(op);
            return true;
        }
        if (!(compare || root || arithmetic || fused))
        {
            EmitProtectedFloating(op);
            return true;
        }
        bool wide = op.DoublePrecision;
        J.Value safe = OrdinaryFloatingOperand(op.Source1, wide, op.Operation != shop_fsrra);
        if (!root)
            safe = Binary(J.IrOp.And, safe,
                OrdinaryFloatingOperand(op.Source2, wide, op.Operation != shop_fdiv));
        if (fused)
            safe = Binary(J.IrOp.And, safe, OrdinaryFloatingOperand(op.Source3, false, true));
        if (root)
        {
            J.Value bits = FloatingBits(op.Source1, wide);
            J.Value zero = wide ? _b.Constant(0UL) : U(0);
            safe = Binary(J.IrOp.And, safe, Zero(_b.Binary(J.IrOp.LessSigned, bits, zero, J.IrType.I32)));
        }
        if (!compare)
            safe = Binary(J.IrOp.And, safe, Zero(And(ContextWord(Sh4ContextLayout.Fpscr),
                op.Operation == shop_fsrra ? 1u << 7 : 7u << 7)));

        _b.BeginIf(safe);
        _b.ClearFloatingStatus();
        bool emitted = TryEmitFloating(op) || TryEmitSpecialFloating(op);
        if (!emitted) throw new InvalidOperationException(N.StateError);
        if (compare) PublishFloatingStatus(U(0));
        else if (op.Operation == shop_fsrra) PublishFloatingStatus(U(16));
        else PublishFloatingStatus(_b.ReadFloatingStatus());
        _b.EndIf();
        _b.BeginIf(Zero(safe));
        EmitProtectedFloating(op);
        _b.EndIf();
        return true;
    }
}

```

## Divergence suivante : FRCHG natif ne permutait pas les banques

Apres correction des cycles : bloc 4 en 8C046600, 47 cycles communs et architecturaux, registres finaux identiques mais RAM differente a l offset 5872676. Ce bloc sauvegarde FR, effectue FRCHG, sauvegarde XF puis revient a FR. Le decodeur emet Destination=XF, Destination2=FR, Source1=FR, Source2=XF ; l emetteur recopiait chaque banque sur elle-meme. Deux FRCHG rendent les registres finaux identiques mais exposent l erreur dans la pile. Reference locale confrontee : Flycast/core/hw/sh4/dyna/decoder.cpp (FRCHG) et shil_canonical.h (frswap et ordre des arguments).

Fichier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Floating.Special.cs`.

Avant :
```csharp
                    Write(op.Destination, second[lane], lane);
                    Write(op.Destination2, first[lane], lane);
```
Apres :
```csharp
                    Write(op.Destination, first[lane], lane);
                    Write(op.Destination2, second[lane], lane);
```

## Divergence suivante : destination RTE ecrasee par PrepareHelper

FRCHG corrige, les 52 premiers blocs concordent. Bloc 53, PC 8C04670C, mov.l puis RTE en 8C04670E : cycles 9/9, mais destination native 8C046710 au lieu de la destination SPC. FinishGuestBlock installe bien DynamicPc puis appelle UpdateInterrupts. Le PrepareHelper par defaut replace PC a instruction+2, annulant la destination du branchement. Le helper terminal doit examiner les interruptions avec la destination deja installee ; les helpers internes restent positionnes sur leur instruction.

Fichier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.Jit.State.cs`, insertion avant CommitKey.

Avant :
```csharp
    public void CommitKey(J.Key key)
```
Apres :
```csharp
    public void PrepareHelper(int helper, J.Key instruction)
    {
        // FinishGuestBlock has already installed the branch destination.
        if ((N.Helper)helper != N.Helper.UpdateInterrupts)
            SetInstructionPoint(instruction);
    }

    public void CommitKey(J.Key key)
```

## Frontiere de branchement statique sans SHIL

La comparaison atteint le bloc 68 en 8C169858 : mov.l, BRA en 85A, ecriture dans le delay slot 85C. BRA statique ne produit pas de micro-operation ; le dernier checkpoint restait celui du mov.l et SetInstructionPoint refusait justement de lui attribuer le slot. Ajouter la frontiere du branchement a partir des cycles deja decodes, sans point de sortie entre branchement et slot. Le controle de SetInstructionPoint reste strict.

Fichier `src/RetroMediaLab.Chips/CPU/Hitachi/SH4/Services/Dynarec/Sh4.IR.Compiler.cs`.

Avant :
```csharp
    private uint InstructionCyclesBefore(Sh4ShilOpcode op)
    {
        uint cycles = _block.InstructionCyclesBefore[op.GuestOffset];
                uint before = InstructionCyclesBefore(op);
                _instructionCycles = before;
```
Apres :
```csharp
    private uint InstructionCyclesBefore(int guestOffset)
    {
        uint cycles = _block.InstructionCyclesBefore[guestOffset];
                if (op.DelaySlot && previousOffset != op.GuestOffset - sizeof(ushort))
                {
                    int branchOffset = op.GuestOffset - sizeof(ushort);
                    checkpointCycles = InstructionCyclesBefore(branchOffset);
                    uint branchPc = unchecked(_block.VirtualAddress + (uint)branchOffset);
                    _b.StoreState(N.PrepaidCyclesOffset, U(_block.GuestCycles - checkpointCycles));
                    _b.Checkpoint(branchPc, checkpointCycles);
                }
                uint before = InstructionCyclesBefore(op.GuestOffset);
                _instructionCycles = before;
```

Validation ciblee apres les corrections : CompareBlocks DebugOptimized, 128 blocs natifs et 39 instructions froides, aucune divergence de registres invites, RAM ou comptabilisation des cycles dans cette fenetre. Ce resultat ne remplace pas la validation en jeu sur 40 secondes. Reprise du passage FPS DebugOptimized dynarec avec le contexte Practice existant.

### Diagnostic de cle en execution continue

Les 128 blocs isoles concordent, mais le passage continu echoue encore a CommitKey. Le coeur est automatiquement libere avant le catch du banc ; son inspection tardive est impossible. Le controle conserve sa condition et produit maintenant les valeurs concretes dans l exception, sans changer l execution valide.

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Portable.Constants.cs`
Avant :
```csharp
    internal const string StateError = "Invalid SH-4 portable native state.";
```
Apres :
```csharp
    internal const string StateError = "Invalid SH-4 portable native state.";
    internal const string KeyStateError = "Invalid SH-4 native key at {0:X8}: expected {1:X16}/{2:X16}, actual {3:X16}/{4:X16}.";
```

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Jit.State.cs`
Avant :
```csharp
        if (*(ulong*)(_context.NativeAddress + N.KeyModeOffset) != key.Mode ||
            *(ulong*)(_context.NativeAddress + N.KeyVariantOffset) != key.Variant)
            throw new InvalidOperationException(N.StateError);
```
Apres :
```csharp
        ulong actualMode = *(ulong*)(_context.NativeAddress + N.KeyModeOffset);
        ulong actualVariant = *(ulong*)(_context.NativeAddress + N.KeyVariantOffset);
        if (actualMode != key.Mode || actualVariant != key.Variant)
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                N.KeyStateError, key.Pc, key.Mode, key.Variant, actualMode, actualVariant));
```

## Cle FPSCR perimee apres une instruction de changement de mode

Echec continu releve : CommitKey en 8C168AA2 attend mode 00240001 et trouve 00040001 ; SR identique 60000000. La difference est le bit FR de FPSCR. Les champs caches ne sont pas ecrits par le XOR natif FRCHG, puis un checkpoint peut publier la cle du bloc anterieur. Le contrat local inclut FR dans FpscrCodeMask : le bloc doit donc finir apres SetsFpscr et publier les bits reels, comme le chemin fallback le faisait deja. Les bits MMU/identite physique existants sont conserves. Ce traitement ne modifie pas les opcodes interpretes ni les timings. Le delay slot reste termine avec son branchement.

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Decoder.cs`
Avant :
```csharp
                        else
                        {
                            decode(this, opcode);
                        }
                        _state.Cpu.ProgramCounter += 2;
```
Apres :
```csharp
                        else
                        {
                            decode(this, opcode);
                        }
                        if (descriptor.SetsFpscr && !_state.Cpu.IsDelaySlot)
                            EndBlock(pc + 2, BET_StaticJump, false);
                        _state.Cpu.ProgramCounter += 2;
```

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.IR.Control.cs`
Avant :
```csharp
    private J.Destination Destination(J.Value pc)
        => new(Extend(pc, false),
            _b.LoadState(N.KeyModeOffset, J.IrType.I64),
            _b.LoadState(N.KeyVariantOffset, J.IrType.I64));
```
Apres :
```csharp
    private J.Destination Destination(J.Value pc)
    {
        J.Value mode = _b.Binary(J.IrOp.Or,
            Extend(And(ContextWord(Sh4ContextLayout.Fpscr), N.FpscrCodeMask), false),
            _b.Binary(J.IrOp.And, _b.LoadState(N.KeyModeOffset, J.IrType.I64),
                _b.Constant(N.MmuMode), J.IrType.I64), J.IrType.I64);
        J.Value variant = _b.Binary(J.IrOp.Or,
            Extend(And(ContextWord(Sh4ContextLayout.SrStatus), N.StatusCodeMask), false),
            _b.Binary(J.IrOp.And, _b.LoadState(N.KeyVariantOffset, J.IrType.I64),
                _b.Constant(~(ulong)uint.MaxValue), J.IrType.I64), J.IrType.I64);
        return new(Extend(pc, false), mode, variant);
    }
```

## Reprise fonctionnelle du passage continu

DebugOptimized dynarec : 232 images / 30.066656 s = 7.716 FPS ; entrees natives SH4/ARM7/DSP [12932253, 12513936, 0]. Image finale 640x480 examinee : Cyrax et Baraka toujours dans Church, sans corruption visible. SHA Chips 0905543253955EE543F679ED36BEECAE278129947E870248996959E6DA9D7C77. Memes empreintes initiales que la reference interpreteur. Le DSP est arrete dans ce scenario, donc aucune execution DSP n est revendiquee. Les performances natives restent inferieures a l interpreteur ; pas de chantier d optimisation supplementaire dans cette campagne. L inspection tardive NativeState du catch est retiree : le coeur est deja libere automatiquement lors de l erreur, et l exception detaillee fournit directement la cle fautive.

Debug interpreteur du build corrige : 190 images / 30.110641 s = 6.310 FPS ; activite native nulle, empreintes initiales communes conservees. SHA Chips FD4DB29B631190CE9709F70F6DB5E4DC8AB2BBFA4EA40E2C5B198BD6798B2BC1. Le prochain passage utilise le meme build en dynarec.

Debug dynarec : 38 images / 30.442737 s = 1.248 FPS ; entrees natives SH4/ARM7/DSP [2132578, 2048766, 0], meme SHA Chips et memes empreintes initiales que Debug interpreteur. Capture 640x480 conservee et examinee. Les performances sont nettement inferieures a l interpreteur ; cela reste un constat, pas une optimisation revendiquee.

Release interpreteur du build corrige : 1006 images / 30.000624 s = 33.533 FPS ; activite native nulle, empreintes initiales communes conservees. SHA Chips 7556BCD5F2F71DE89C057931CB99BD76C918022255F35780C47A70978DA5A373.

## Erreur supplementaire au passage Release natif

Release interpreteur termine a 33,533 FPS. Le passage natif echoue avant resultat avec Fatal: SH4 exception when blocked. Le rejet BL est conserve ; seul son message est enrichi pour identifier l instruction et l evenement, sans masquer l erreur. Aucun FPS natif Release publie.

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Constants\Sh4.Interrupt.Constants.cs`
Avant :
```csharp
// Ajouter le diagnostic au fichier de constantes existant.
```
Apres :
```csharp

internal sealed partial class Sh4Interrupts
{
    private const string BlockedExceptionError = "Fatal: SH4 exception {0} at {1:X8} when blocked (PC={2:X8}, SR={3:X8}, SPC={4:X8})";
}

```

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Sh4.Interrupts.cs`
Avant :
```csharp
            throw new InvalidOperationException("Fatal: SH4 exception when blocked");
```
Apres :
```csharp
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                BlockedExceptionError, exception, pc, context.ProgramCounter,
                context.StatusRegister.GetFull(), context.Spc));
```

### Diagnostic temporaire des transitions FD

L erreur precise est FpuDisabled sur STS.L FPUL en 8C0465F4, SR=70008201, SPC=8C037EB6. Le meme opcode est marque UsesFPU dans Flycast. Le controle FD/BL ne doit pas etre retire. Tracer les changements FD a GetKey et SyncSr permettra de trouver l instruction qui l active avant l entree interruption. Cette instrumentation est reservee au diagnostic et doit etre retiree avant toute nouvelle valeur FPS.

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Jit.State.cs` : ajout temporaire, version avant instrumentation conservee dans le suivi ; bloc ajoute :
```csharp
    private void TraceFdTransition(string origin)
        Console.Error.WriteLine($"FD {origin}: {fd} PC={_context.ProgramCounter:X8} SR={_context.StatusRegister.GetFull():X8} SSR={_context.Ssr:X8} IP={*(ulong*)(_context.NativeAddress + N.InstructionPointOffset):X16}");
        TraceFdTransition(nameof(GetKey));
```

Fichier `src\RetroMediaLab.Chips\CPU\Hitachi\SH4\Services\Dynarec\Sh4.Jit.Callbacks.cs` : ajout temporaire, version avant instrumentation conservee dans le suivi ; bloc ajoute :
```csharp
                case N.Helper.SyncSr: _context.UpdateStatusRegister(); TraceFdTransition(nameof(InvokeHelper)); break;
```

Le passage instrumente n a pas reproduit FD/BL ; il est reste dans une frame puis a rendu la main lors de la demande d interruption. Duree mesuree 77,149501 s pour une fenetre prevue de 30 s : resultat rejete, aucun FPS de reference. Le banc recoit un watchdog 60 s qui photographie les compteurs sans modifier le coeur, demande Stop puis attend la fin du timer dans finally avant liberation du coeur. Cette borne vise le banc, pas un timing emule.

La repetition instrumentee bornee se termine normalement : 219 images, environ 30,12 s, scene Practice correcte, aucune transition FD observee. Ce chiffre diagnostic n est pas une reference. Les traces TraceFdTransition, leur champ et leurs appels sont retires de Sh4.Jit.State.cs / Sh4.Jit.Callbacks.cs. Le watchdog du banc est conserve pour interrompre proprement un passage bloque. Reprise sans instrumentation afin de verifier si FD/BL se reproduit ; aucune correction du controle FD ou BL n est appliquee sans cause etablie.

Repetition Release sans instrumentation : 175 images / 30.024499 s = 5.829 FPS ; activite SH4/ARM7/DSP [14940925, 9439439, 0], image 640x480 examinee et scene Practice correcte. SHA Chips 44A981F7CFD25675175450283758D25322FF1E7A256D846AEC14C38E990D41A7. L erreur FD/BL precedente ne s est pas reproduite dans ce passage. Elle n est pas presentee comme reparee : aucun changement de production ne la masque et son diagnostic precise est conserve. Son origine reste a etablir si elle reapparait ; une execution reussie ne prouve pas une fidelite exhaustive. Le passage mesure publie correspond uniquement a ce run reussi.

## Tableau consolide des passages reussis

| Configuration | Interpreteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 6.310 | 1.248 |
| DebugOptimized | 34.074 | 7.716 |
| Release | 34.239 | 5.829 |

10 s chauffe +30 s mesure, meme contexte et memes empreintes initiales. Charge hote non maitrisee ; les durees reelles n executent pas le meme nombre de frames invitees. Les ecarts ne constituent pas une mesure causale d optimisation. Images finales des six passages en 640x480, scene Practice ; SH4 et ARM7 natifs actifs dans les passages dynarec, DSP arrete. Le contexte V65 et les binaires mesures sont conserves.

Empreintes Chips par configuration :
- Debug : `FD4DB29B631190CE9709F70F6DB5E4DC8AB2BBFA4EA40E2C5B198BD6798B2BC1`.
- DebugOptimized : `0905543253955EE543F679ED36BEECAE278129947E870248996959E6DA9D7C77`.
- Release : `44A981F7CFD25675175450283758D25322FF1E7A256D846AEC14C38E990D41A7`.

Le build Release inclut en plus le diagnostic detaille de l exception BL ; les autres builds mesures contiennent les memes corrections fonctionnelles, avec l ancien message generique. Aucune reconstruction des deux autres configurations uniquement pour ce texte d erreur. Le controle diff ne signale pas d erreur d espaces. Aucun commit.

Dernier interpreteur Release sur le meme binaire que le dynarec : 1028 images / 30.024459 s = 34.239 FPS ; SHA Chips 44A981F7CFD25675175450283758D25322FF1E7A256D846AEC14C38E990D41A7. Ce passage remplace 33,533 FPS dans la ligne actuelle, sans effacer cette ancienne mesure du present historique.

Le comparateur ponctuel externe et ses trois instantanes diagnostiques sont supprimes apres consolidation. Son mode et sa reference Compile sont retires du banc ; les deux fonctions d inspection requises par le watchdog sont conservees dans le banc FPS existant. Les resultats definitifs, builds des trois configurations, contexte Practice V65 et captures sont preserves. Aucun binaire de reference n est supprime. Aucun processus de mesure ne reste actif.

## Horloge audio liée à la machine

Fichiers : `Dreamcast.Audio.Clock.cs` et `Dreamcast.Emulator.cs`. Les identifiants de scheduler et leurs callbacks étaient statiques et retrouvaient les puces par le singleton global. L’horloge reçoit désormais les instances SH-4 et AICA de son propriétaire. Les périodes, l’ordre RTC/audio et les `finally` de désenregistrement sont conservés.

### Horloge — code remplacé

```csharp
using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastAudioClock
{
    // Preserve the existing cadence; the rational clock change is explicitly deferred.
    internal static int SampleSchedulerId { get; private set; } = -1;
    internal static int RtcSchedulerId { get; private set; } = -1;

    private static int AicaUpdate(int tag, int cycles, int jitter, nint argument)
    {
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.AdvanceArm7(1);
        return DreamcastAudioClockConstants.AicaTick;
    }

    private static int DreamcastSecond(int tag, int cycles, int jitter, nint argument)
    {
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.AdvanceRtcSecond();
#if DC_PROFILER
        Sh4Machine.AdvanceProfilingPeriod();
#endif
        return DreamcastAudioClockConstants.MainClock;
    }

    internal static void Init()
    {
        bool initialized = false;
        try
        {
            // Same registration order as the former AICA lifecycle.
            if (RtcSchedulerId == -1)
                RtcSchedulerId = DreamcastBoard.Instance.Sh4.RegisterPeripheralEvent(0, DreamcastSecond);
            if (SampleSchedulerId == -1)
                SampleSchedulerId = DreamcastBoard.Instance.Sh4.RegisterPeripheralEvent(0, AicaUpdate);
            initialized = true;
        }
        finally
        {
            if (!initialized) Term();
        }
    }

    internal static void Reset(bool hard)
    {
        if (!hard) return;
        DreamcastBoard.Instance.Sh4.RequestPeripheralEvent(SampleSchedulerId, DreamcastAudioClockConstants.AicaTick);
        DreamcastBoard.Instance.Sh4.RequestPeripheralEvent(RtcSchedulerId, DreamcastAudioClockConstants.MainClock);
    }

    internal static void Term()
    {
        try
        {
            if (SampleSchedulerId != -1)
                DreamcastBoard.Instance.Sh4.UnregisterPeripheralEvent(SampleSchedulerId);
        }
        finally
        {
            SampleSchedulerId = -1;
            try
            {
                if (RtcSchedulerId != -1)
                    DreamcastBoard.Instance.Sh4.UnregisterPeripheralEvent(RtcSchedulerId);
            }
            finally { RtcSchedulerId = -1; }
        }
    }
}
```

### Horloge — nouveau code complet

```csharp
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastAudioClock
{
    private readonly Sh4Machine _cpu;
    private readonly AicaMachine _aica;

    internal DreamcastAudioClock(Sh4Machine cpu, AicaMachine aica)
    {
        ArgumentNullException.ThrowIfNull(cpu);
        ArgumentNullException.ThrowIfNull(aica);
        _cpu = cpu;
        _aica = aica;
    }

    // Preserve the existing cadence; the rational clock change is explicitly deferred.
    internal int SampleSchedulerId { get; private set; } = -1;
    internal int RtcSchedulerId { get; private set; } = -1;

    private int AicaUpdate(int tag, int cycles, int jitter, nint argument)
    {
        _aica.AdvanceArm7(1);
        return DreamcastAudioClockConstants.AicaTick;
    }

    private int DreamcastSecond(int tag, int cycles, int jitter, nint argument)
    {
        _aica.AdvanceRtcSecond();
#if DC_PROFILER
        Sh4Machine.AdvanceProfilingPeriod();
#endif
        return DreamcastAudioClockConstants.MainClock;
    }

    internal void Init()
    {
        bool initialized = false;
        try
        {
            // Same registration order as the former AICA lifecycle.
            if (RtcSchedulerId == -1)
                RtcSchedulerId = _cpu.RegisterPeripheralEvent(0, DreamcastSecond);
            if (SampleSchedulerId == -1)
                SampleSchedulerId = _cpu.RegisterPeripheralEvent(0, AicaUpdate);
            initialized = true;
        }
        finally
        {
            if (!initialized) Term();
        }
    }

    internal void Reset(bool hard)
    {
        if (!hard) return;
        _cpu.RequestPeripheralEvent(SampleSchedulerId, DreamcastAudioClockConstants.AicaTick);
        _cpu.RequestPeripheralEvent(RtcSchedulerId, DreamcastAudioClockConstants.MainClock);
    }

    internal void Term()
    {
        try
        {
            if (SampleSchedulerId != -1)
                _cpu.UnregisterPeripheralEvent(SampleSchedulerId);
        }
        finally
        {
            SampleSchedulerId = -1;
            try
            {
                if (RtcSchedulerId != -1)
                    _cpu.UnregisterPeripheralEvent(RtcSchedulerId);
            }
            finally { RtcSchedulerId = -1; }
        }
    }
}
```

### Propriété de l’horloge — avant

```csharp
    private readonly DreamcastMemoryMap _memoryMap;

    private DreamcastEmulator()
    {
        _memoryMap = new DreamcastMemoryMap(Sh4, BoardSerialIds, AicaChip);
    }
```

### Propriété de l’horloge — après

```csharp
    private readonly DreamcastMemoryMap _memoryMap;
    private readonly DreamcastAudioClock _audioClock;

    private DreamcastEmulator()
    {
        _audioClock = new DreamcastAudioClock(Sh4, AicaChip);
        _memoryMap = new DreamcastMemoryMap(Sh4, BoardSerialIds, AicaChip);
    }
```

Dans les six accès existants de `Reset`, `Init`, `Term` et du raccordement des scheduler IDs, `DreamcastAudioClock.` est remplacé par `_audioClock.`. Aucun thread n’est créé par l’horloge. Les puces sont empruntées à la machine ; leur destruction ne relève pas de cette horloge. Modifications appliquées sans compilation ni exécution.

## Erreurs de portée des raccordements Dreamcast

### SetPlatform accédait à un champ d’instance depuis une méthode statique

Fichier : `Dreamcast.Emulator.cs`. Les deux appels proviennent de `Init` et `LoadGame`, qui sont des méthodes d’instance. `SetPlatform` devient une méthode de cette instance ; la cartographie, la plateforme, Holly et AICA sont ceux de la machine propriétaire. Les valeurs et l’ordre des réglages sont conservés.

Ancien code :

```csharp
    private static void SetPlatform(Sh4PlatformSystem system)
    {
        const uint KiB = 1024;
        const uint MiB = 1024 * KiB;
        var platform = Instance.Sh4.Platform;
        if (platform.VramSize != 0)
            _memoryMap.UnprotectVram(0, platform.VramSize);
        switch (system)
        {
            case Sh4PlatformSystem.Dreamcast:
                platform.RamSize = DreamcastOptions.RamMod32MB.Value ? 32 * MiB : 16 * MiB;
                platform.VramSize = 8 * MiB;
                platform.AramSize = 2 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 128 * KiB;
                break;
            case Sh4PlatformSystem.Naomi:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 32 * KiB;
                break;
            case Sh4PlatformSystem.Naomi2:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 32 * KiB;
                break;
            case Sh4PlatformSystem.Atomiswave:
                platform.RamSize = 16 * MiB;
                platform.VramSize = 8 * MiB;
                platform.AramSize = 2 * MiB;
                platform.BiosSize = 128 * KiB;
                platform.FlashSize = 128 * KiB;
                break;
            case Sh4PlatformSystem.SystemSp:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 128 * KiB;
                break;
            default:
                Sh4Machine.Die("Unsupported platform");
                break;
        }
        platform.System = system;
        platform.RamMask = platform.RamSize - 1;
        platform.VramMask = platform.VramSize - 1;
        platform.AramMask = platform.AramSize - 1;
        global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.ConfigureRam(platform.AramSize, platform.AramMask);
        Instance.Holly.GraphicsConfigureHardware(new HollyGraphicsHardware(
            platform.VramSize, platform.VramMask, platform.IsArcade,
            platform.System == Sh4PlatformSystem.Naomi2));
        Instance.Sh4.InitializeMappings();
    }
```

Nouveau code complet de la méthode :

```csharp
    private void SetPlatform(Sh4PlatformSystem system)
    {
        const uint KiB = 1024;
        const uint MiB = 1024 * KiB;
        var platform = Sh4.Platform;
        if (platform.VramSize != 0)
            _memoryMap.UnprotectVram(0, platform.VramSize);
        switch (system)
        {
            case Sh4PlatformSystem.Dreamcast:
                platform.RamSize = DreamcastOptions.RamMod32MB.Value ? 32 * MiB : 16 * MiB;
                platform.VramSize = 8 * MiB;
                platform.AramSize = 2 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 128 * KiB;
                break;
            case Sh4PlatformSystem.Naomi:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 32 * KiB;
                break;
            case Sh4PlatformSystem.Naomi2:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 32 * KiB;
                break;
            case Sh4PlatformSystem.Atomiswave:
                platform.RamSize = 16 * MiB;
                platform.VramSize = 8 * MiB;
                platform.AramSize = 2 * MiB;
                platform.BiosSize = 128 * KiB;
                platform.FlashSize = 128 * KiB;
                break;
            case Sh4PlatformSystem.SystemSp:
                platform.RamSize = 32 * MiB;
                platform.VramSize = 16 * MiB;
                platform.AramSize = 8 * MiB;
                platform.BiosSize = 2 * MiB;
                platform.FlashSize = 128 * KiB;
                break;
            default:
                Sh4Machine.Die("Unsupported platform");
                break;
        }
        platform.System = system;
        platform.RamMask = platform.RamSize - 1;
        platform.VramMask = platform.VramSize - 1;
        platform.AramMask = platform.AramSize - 1;
        AicaChip.ConfigureRam(platform.AramSize, platform.AramMask);
        Holly.GraphicsConfigureHardware(new HollyGraphicsHardware(
            platform.VramSize, platform.VramMask, platform.IsArcade,
            platform.System == Sh4PlatformSystem.Naomi2));
        Sh4.InitializeMappings();
    }
```

### DreamcastEvents utilisait Holly hors de sa portée

Fichier : `Dreamcast.Emulator.cs`, méthode `DreamcastEvents.BroadcastInternal`. Le routeur d’événements retrouve la puce publique par la machine, au lieu de l’identifiant `Holly` absent de sa classe.

Ancien code :

```csharp
        Holly?.GraphicsBroadcast((PvrMachineEvent)kind);
```

Nouveau code :

```csharp
        DreamcastEmulator.Instance.Holly?.GraphicsBroadcast((PvrMachineEvent)kind);
```

Corrections appliquées aux sources. Aucune compilation ni exécution effectuée.

## Catalogue de compatibilité et configuration du contenu

La méthode mélangée a été retirée. Les associations utilisent une comparaison ordinale ; les espaces des identifiants, les réglages, les traces et leur ordre sont conservés. Les règles IP.BIN sont séparées des exceptions par jeu.

### Code retiré de `Dreamcast.Emulator.cs`

```csharp
    private static void LoadSpecialSettings()
    {
        string productId = DreamcastSettings.Content.GameId;
        Trace.TraceInformation($"Game ID is [{productId}]");
        if (Instance.Sh4.Platform.IsConsole)
        {
            if (productId == "T13008D 05" || productId == "T13006N"
                    || productId == "T40205N"
                    || productId == "T40204D 50"
                    || productId == "MK-51052"
                    || productId == "HDR-0076"
                    || productId == "MK-51007"
                    || productId == "HDR-0013"
                    || productId == "6108099"
                    || productId == "T2106M"
                    || productId == "T18702M"
                    || productId == "T40401N"
                    || productId == "T-45001D05"
                    || productId == "MK-51058"
                    || productId == "HDR-0078"
                    || productId == "MK-5105850"
                    || productId == "T22904N"
                    || productId == "T7016D  50"
                    || productId == "MK-51059"
                    || productId == "MK-5105950"
                    || productId == "HDR-0016"
                    || productId == "T46902M"
                    || productId == "HDR-0115"
                    || productId == "T17716N"
                    || productId == "T17715D"
                    || productId == "T4503M"
                    || productId == "T20108M"
                    || productId == "T47101M"
                    || productId == "T16801M"
                    || productId == "T18704M"
                    || productId == "T20133M"
                    || productId == "HDR-0072"
                    || productId == "HDR-0152"
                    || productId == "HDR-0124"
                    || productId == "T23203M"
                    || productId == "T27802M"
                    || productId == "T20128M"
                    || productId == "T20104M"
                    || productId == "T20105M"
                    || productId == "T20130M"
                    || productId == "T20112M"
                    || productId == "T36901M"
                    || productId == "T46901M"
                    || productId == "T9507N"
                    || productId == "T9505D"
                    || productId == "T9513M"
                    || productId == "T30701D 50"
                    || productId == "T9507M"
                    || productId == "T20109M"
                    || productId == "T38701M")
            {
                Trace.TraceInformation($"Enabling RTT Copy to VRAM for game {productId}");
                DreamcastOptions.RenderToTextureBuffer.Override(true);
            }
            if (productId == "HDR-0176" || productId == "RDC-0057")
            {
                Trace.TraceInformation($"Enabling translucent depth multipass for game {productId}");
                DreamcastOptions.TranslucentPolygonDepthMask.Override(true);
            }
            if (productId == "MK-51182")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(1e8f);
            }
            else if (productId == "T-8109N"
                    || productId == "T8107D  50"
                    || productId == "T-8101M"
                    || productId ==  "DR001")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(100f);
            }
            else if (productId == "T15110N"
                    || productId == "T15105D 50")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(0.1f);
            }
            else if (productId == "T-8116N"
                    || productId == "T-8112D-50")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(1000f);
            }
            else if (productId == "T1247M")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(10000f);
            }
            ReadOnlySpan<byte> areas = DreamcastReios.IpMetadata.AreaSymbols;
            bool regionUsa = areas.Contains((byte)'U');
            bool regionEurope = areas.Contains((byte)'E');
            bool regionJapan = areas.Contains((byte)'J');
            if (regionUsa || regionEurope || regionJapan)
            {
                switch (DreamcastOptions.Region.Value)
                {
                case 0:
                    if (!regionJapan)
                    {
                        Trace.TraceInformation($"Japan region not supported. Using {(regionUsa ? "USA" : "Europe")} instead");
                        DreamcastOptions.Region.Override(regionUsa ? 1 : 2);
                    }
                    break;
                case 1:
                    if (!regionUsa)
                    {
                        Trace.TraceInformation($"USA region not supported. Using {(regionEurope ? "Europe" : "Japan")} instead");
                        DreamcastOptions.Region.Override(regionEurope ? 2 : 0);
                    }
                    break;
                case 2:
                    if (!regionEurope)
                    {
                        Trace.TraceInformation($"Europe region not supported. Using {(regionUsa ? "USA" : "Japan")} instead");
                        DreamcastOptions.Region.Override(regionUsa ? 1 : 0);
                    }
                    break;
                case 3:
                    if (regionUsa)
                        DreamcastOptions.Region.Override(1);
                    else if (regionEurope)
                        DreamcastOptions.Region.Override(2);
                    else
                        DreamcastOptions.Region.Override(0);
                    break;
                }
            }
            else
                Trace.TraceWarning("No region specified in IP.BIN");
            if (DreamcastOptions.Broadcast.Value == 4)
                DreamcastOptions.Broadcast.Override(DreamcastOptions.Region.Value == 2 ? 1 : 0);
            if (DreamcastOptions.Cable.Value <= 1 && (!DreamcastReios.IpMetadata.SupportsVga()
                    || productId == "T-12504N"
                    || productId == "12502D-50"))
            {
                Trace.TraceInformation("Game doesn't support VGA. Using TV Composite instead");
                DreamcastOptions.Cable.Override(3);
            }
            if (DreamcastOptions.Cable.Value == 2 &&
                    (productId == "T40602N"
                    || productId == "T9710N"
                    || productId == "MK-51152"
                    || productId == "T-9701N"
                    || productId == "T1203N"
                    || productId == "T1203M"
                    || productId == "T13002N"
                    || productId == "T13003N"
                    || productId == "T1209N"
                    || productId == "T1208M"
                    || productId == "T1235M"
                    || productId == "T22901N"
                    || productId == "T28202M"
                    || productId == "T9512N"))
            {
                Trace.TraceInformation("Game doesn't support RGB. Using TV Composite instead");
                DreamcastOptions.Cable.Override(3);
            }
            if (productId == "T7001D  50"
                || productId == "T40505D 50"
                || productId == "T18702M"
                || productId == "T0019M"
                || productId == "T0020M"
                || productId == "HDR-0187"
                || productId == "T15104D 50"
                || productId == "MK-51152"
                || DreamcastReios.IpMetadata.IsMilCd())
            {
                Trace.TraceInformation("Forcing real BIOS");
                DreamcastOptions.UseReios.Override(false);
            }
            else if (productId == "T17708N"
                || productId == "T17711D"
                || productId == "T46509M"
                || productId == "T36901M")
            {
                Trace.TraceInformation("Forcing HLE BIOS");
                DreamcastOptions.UseReios.Override(true);
            }
            if (productId == "T-9707N"
                || productId == "MK-51146"
                || productId == "T-9702D-50"
                || productId == "T41601N"
                || productId == "T-8116N"
                || productId == "T1206N")
            {
                Trace.TraceInformation("Forcing NTSC broadcasting");
                DreamcastOptions.Broadcast.Override(0);
            }
            else if (productId == "T-9709D-50"
                || productId == "T-8112D-50"
                || productId == "T7014D  50"
                || productId == "T10001D 50"
                || productId == "MK-5101050"
                || productId == "12502D-50"
                || productId == "T46605D 80")
            {
                Trace.TraceInformation("Forcing PAL broadcasting");
                DreamcastOptions.Broadcast.Override(1);
            }
            if (productId == "T1102M"
                    || productId == "T00000A"
                    || productId == "T15124N 00"
                    || productId == "T9503M"
                    || productId == "T5202M"
                    || productId == "T5301M")
            {
                Trace.TraceInformation("Forcing Full Framebuffer Emulation");
                DreamcastOptions.EmulateFramebuffer.Override(true);
            }
            if (productId == "T-8102N")
            {
                Trace.TraceInformation("Forcing English Language");
                DreamcastOptions.Language.Override(1);
            }
            if (productId == "T-9701N"
                    || productId == "T9701D")
            {
                Trace.TraceInformation("Disabling Native Depth Interpolation");
                DreamcastOptions.NativeDepthInterpolation.Override(false);
            }
            int layers = 0;
            if (productId == "MK-51011"
                    || productId == "MK-5101153")
                layers = 72;
            else if (productId == "T13001N"
                    || productId == "HDR-0003"
                    || productId == "T13001D-05"
                    || productId == "T13001D 18")
                layers = 80;
            else if (productId == "T2102M"
                    || productId == "T-8118N"
                    || productId == "T-8117D-50"
                    || productId == "T13002N"
                    || productId == "T13002D")
                layers = 64;
            else if (productId == "T2106M")
                layers = 48;
            else if (productId == "T1212M")
                layers = 96;
            else if (productId == "T-9707N"
                    || productId == "T-9709D-50"
                    || productId == "T17721N"
                    || productId == "T46604D")
                layers = 152;
            else if (productId == "MK-51033"
                    || productId == "MK-5103350"
                    || productId == "HDR-0103")
                layers = 96;
            else if (productId == "T40203N")
                layers = 80;
            else if (productId == "T40212N"
                    || productId == "T17726D 50")
                layers = 86;
            else if (productId == "T44102N")
                layers = 100;
            else if (productId == "T12502N"
                    || productId == "T12501D 50")
                layers = 200;
            else if (productId == "T9708D  50")
                layers = 173;
            else if (productId == "MK-51038"
                    || productId == "MK-5103850"
                    || productId == "HDR-0026"
                    || productId == "36801N"
                    || productId == "36802D 80"
                    || productId == "36802D 18")
                layers = 116;
            else if (productId == "T15112N")
                layers = 44;
            else if (productId == "T1208N"
                    || productId == "T7009D50")
                layers = 56;
            if (layers != 0) {
                Trace.TraceInformation($"Forcing {layers} transparent layers");
                DreamcastOptions.PerPixelLayers.Override(layers);
            }
            if (productId == "HDR-0113"
                    || productId == "HDR-0091")
            {
                Trace.TraceInformation("Forcing DCNet use");
                DreamcastOptions.UseDCNet.Override(true);
            }
            if ((productId == "HDR-0164"
                    || productId == "MK-5118450")
                    && DreamcastReios.IpMetadata.DiscNumber[..5].SequenceEqual("4/4  "u8))
                DreamcastOptions.WidescreenGameHacks.Override(false);
        }
        else if (Instance.Sh4.Platform.IsArcade)
        {
            if (productId == "COSMIC SMASH IN JAPAN"
                    || productId == "MONKEY BALL JAPAN VERSION")
            {
                Trace.TraceInformation($"Enabling translucent depth multipass for game {productId}");
                DreamcastOptions.TranslucentPolygonDepthMask.Override(true);
            }
            if (productId == "BEACH SPIKERS JAPAN"
                    || productId == "CHOCO MARKER"
                    || productId == "LOVE AND BERRY USA VER1.003"
                    || productId == "LOVE AND BERRY USA VER2.000")
            {
                Trace.TraceInformation($"Enabling RTT Copy to VRAM for game {productId}");
                DreamcastOptions.RenderToTextureBuffer.Override(true);
            }
            if (productId == "RADIRGY NOA")
            {
                Trace.TraceInformation($"Disabling Free Play for game {productId}");
                DreamcastOptions.ForceFreePlay.Override(false);
            }
            if (productId == "VIRTUAL-ON ORATORIO TANGRAM") {
                Trace.TraceInformation($"Forcing Japan region for game {productId}");
                DreamcastOptions.Region.Override(0);
            }
            if (productId == "CAPCOM VS SNK PRO  JAPAN")
            {
                Trace.TraceInformation($"Enabling Extra depth scaling for game {productId}");
                DreamcastOptions.ExtraDepthScale.Override(10000f);
            }
            if (productId == "SEGA STRIKE FIGHTER IN JPN-SLAVE")
                DreamcastSettings.Aica.MuteAudio = true;
        }
    }
```

### Raccordement remplacé dans `LoadGameSpecificSettings()`

Avant :
```csharp
        LoadSpecialSettings();
```

Après :
```csharp
        Instance.ApplyGamePatches();
```

### Organisation effectivement appliquée

Tous les chemins ci-dessous sont relatifs à `src/RetroMediaLab.Emulation.Sega/Emulators/SegaEmu/Machines/`.

| Ancien emplacement dans Dreamcast/Dreamcast.Emulator.cs | Nouveau fichier |
|---|---|
| Listes de jeux et valeurs forcées | Dreamcast/Compatibility/Dictionaries/Dreamcast.Game.Patches.cs |
| Application des exceptions console/arcade | Dreamcast/Compatibility/Services/Dreamcast.Game.Patch.Apply.cs |
| Choix IP.BIN de région, broadcast et câble | Dreamcast/Configuration/Services/Dreamcast.Content.Configuration.cs |
| LoadGameSpecificSettings | Dreamcast/Configuration/Services/Dreamcast.Game.Configuration.cs |
| Contraintes GGPO/hardcore, aux mêmes points d'appel | Dreamcast/Configuration/Services/Dreamcast.Session.Configuration.cs |
| Tailles du switch SetPlatform | Dreamcast, Naomi, Naomi2, Atomiswave et SystemSp : <Machine>.Hardware.Description.cs |
| Application de SetPlatform aux instances et mappings | Dreamcast/Dreamcast.Platform.Configuration.cs |
| Callbacks et ports de Init | Dreamcast/Dreamcast.Hardware.Bindings.cs |
| LoadGame, UnloadGame et titre BIOS | Dreamcast/Dreamcast.Content.Lifecycle.cs |
| InsertGdRom, OpenGdRom, DiscChange | Dreamcast/Dreamcast.Media.cs |
| Périphérique série tactile : propriété et raccordement | Dreamcast/Dreamcast.Serial.Peripherals.cs |
| RunInternal, Run, Step, StepRange, RestartCpu, GetSh4Executor | Dreamcast/Dreamcast.Execution.cs |
| Start, Stop, producteurs, commandes et fermeture propriétaire | Dreamcast/Dreamcast.Execution.Workers.cs |
| Render, RenderVblankBudget, VBlank | Dreamcast/Dreamcast.Video.Scheduling.cs |
| LoadState | Dreamcast/Dreamcast.State.Restore.cs |
| SetNetworkState | Dreamcast/Dreamcast.Network.cs : partial DreamcastEmulator ajouté au service existant |
| Déclarations et implémentation DreamcastEvents | Dreamcast/Events/Services/Dreamcast.Events.cs |
| Réactions Maple, audio et Holly autrefois exécutées dans BroadcastInternal | Dreamcast/Dreamcast.Hardware.Events.cs |

Le code des méthodes déplacées provient de `78071f74618bf91bc811b7a30defbcc5c4fe1e36`, avec les corrections de portée consignées ci-dessus. Les méthodes d'instance utilisent leurs propres puces. Les callbacks installés par Init capturent cette instance. Le service d'événements appelle la réaction installée par la machine avant les abonnés ordinaires : Maple, audio si nécessaire, Holly, puis abonnés. Le détachement est effectué dans les finally de l'initialisation échouée et de la fermeture.

`Hks0100TouchScreen.cs` est renommé en `Hks0100.Touch.Screen.cs`, contenu identique. Son identifiant d'activation HDR-0094 appartient au catalogue de compatibilité. Le titre invariant Dreamcast BIOS reste une métadonnée de contenu. Les chaînes de notification traduites réutilisent leur base existante.

Les valeurs sérialisées de configuration restent identiques. Les valeurs initiales de Dreamcast.Options.cs sont remplacées comme suit :

```csharp
// Avant
internal static readonly Option<int> Sh4Clock = new(200, value => DreamcastBoard.Instance.Sh4.SetClock(value));
internal static readonly Option<int> Cable = new(3, value => DreamcastBoard.Instance.Sh4.SetCable(value));
internal static readonly Option<int> Region = new(1);
internal static readonly Option<int> Broadcast = new(0);
internal static readonly Option<int> Language = new(1);

// Après
internal static readonly Option<int> Sh4Clock = new(DreamcastHardwareDescription.CpuClockMegahertz, value => DreamcastBoard.Instance.Sh4.SetClock(value));
internal static readonly Option<int> Cable = new(DreamcastConfigurationConstants.CompositeCable, value => DreamcastBoard.Instance.Sh4.SetCable(value));
internal static readonly Option<int> Region = new(DreamcastConfigurationConstants.UsaRegion);
internal static readonly Option<int> Broadcast = new(DreamcastConfigurationConstants.NtscBroadcast);
internal static readonly Option<int> Language = new(DreamcastConfigurationConstants.EnglishLanguage);
```

La fréquence de référence reste 200 MHz, l'étirement widescreen 134, et le budget VBlank non cadencé 50 ms. Les motifs de patch absents de la source restent non renseignés. Les traces VGA/RGB conservent le motif connu d'incompatibilité de sortie.

### Code livré des fichiers créés et de l'orchestrateur

#### `Compatibility/Contracts/Dreamcast.Game.Patch.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;

/// <summary>One ordered set of overrides associated with an exact product ID by the catalogue.</summary>
/// <remarks>Null fields leave the setting unchanged. Reasons remain absent when the source gives none.</remarks>
internal sealed record DreamcastGamePatch(
    bool? RenderToTextureBuffer = null,
    bool? TranslucentPolygonDepthMask = null,
    float? ExtraDepthScale = null,
    int? Region = null,
    int? Cable = null,
    bool? UseReios = null,
    int? Broadcast = null,
    bool? EmulateFramebuffer = null,
    int? Language = null,
    bool? NativeDepthInterpolation = null,
    int? PerPixelLayers = null,
    bool? UseDCNet = null,
    bool? WidescreenGameHacks = null,
    bool? ForceFreePlay = null,
    bool? MuteAudio = null,
    string? TraceMessage = null,
    string? Reason = null,
    bool RequireFourthDisc = false);
```

#### `Compatibility/Dictionaries/Dreamcast.Game.Patches.cs`

```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

internal static class DreamcastGamePatches
{
    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> ConsoleBeforeContent =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T13008D 05"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T13006N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T40205N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T40204D 50"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-51052"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0076"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-51007"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0013"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["6108099"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T2106M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T18702M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T40401N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T-45001D05"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-51058"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0078"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-5105850"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T22904N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T7016D  50"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-51059"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-5105950"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0016"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T46902M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0115"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T17716N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T17715D"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T4503M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20108M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T47101M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T16801M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T18704M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20133M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0072"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0152"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0124"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T23203M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T27802M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20128M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20104M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20105M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20130M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20112M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T36901M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T46901M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T9507N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T9505D"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T9513M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T30701D 50"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T9507M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20109M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T38701M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0176"] = [new(TranslucentPolygonDepthMask: true, TraceMessage: "Enabling translucent depth multipass for game {0}")],
            ["RDC-0057"] = [new(TranslucentPolygonDepthMask: true, TraceMessage: "Enabling translucent depth multipass for game {0}")],
            ["MK-51182"] = [new(ExtraDepthScale: 1e8f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T-8109N"] = [new(ExtraDepthScale: 100f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T8107D  50"] = [new(ExtraDepthScale: 100f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T-8101M"] = [new(ExtraDepthScale: 100f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["DR001"] = [new(ExtraDepthScale: 100f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T15110N"] = [new(ExtraDepthScale: 0.1f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T15105D 50"] = [new(ExtraDepthScale: 0.1f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T-8116N"] = [new(ExtraDepthScale: 1000f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T-8112D-50"] = [new(ExtraDepthScale: 1000f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T1247M"] = [new(ExtraDepthScale: 10000f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Vga =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T-12504N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support VGA. Using TV Composite instead")],
            ["12502D-50"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support VGA. Using TV Composite instead")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Rgb =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T40602N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T9710N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["MK-51152"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T-9701N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1203N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1203M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T13002N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T13003N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1209N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1208M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1235M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T22901N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T28202M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T9512N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> RealBios =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T7001D  50"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T40505D 50"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T18702M"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T0019M"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T0020M"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["HDR-0187"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T15104D 50"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["MK-51152"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> HleBios =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T17708N"] = [new(UseReios: true, TraceMessage: "Forcing HLE BIOS")],
            ["T17711D"] = [new(UseReios: true, TraceMessage: "Forcing HLE BIOS")],
            ["T46509M"] = [new(UseReios: true, TraceMessage: "Forcing HLE BIOS")],
            ["T36901M"] = [new(UseReios: true, TraceMessage: "Forcing HLE BIOS")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Broadcast =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T-9707N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["MK-51146"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T-9702D-50"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T41601N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T-8116N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T1206N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T-9709D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["T-8112D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["T7014D  50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["T10001D 50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["MK-5101050"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["12502D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["T46605D 80"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> ConsoleAfterBroadcast =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T1102M"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T00000A"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T15124N 00"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T9503M"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T5202M"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T5301M"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T-8102N"] = [new(Language: DreamcastConfigurationConstants.EnglishLanguage, TraceMessage: "Forcing English Language")],
            ["T-9701N"] = [new(NativeDepthInterpolation: false, TraceMessage: "Disabling Native Depth Interpolation")],
            ["T9701D"] = [new(NativeDepthInterpolation: false, TraceMessage: "Disabling Native Depth Interpolation")],
            ["MK-51011"] = [new(PerPixelLayers: 72, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-5101153"] = [new(PerPixelLayers: 72, TraceMessage: "Forcing {0} transparent layers")],
            ["T13001N"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["HDR-0003"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["T13001D-05"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["T13001D 18"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["T2102M"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T-8118N"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T-8117D-50"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T13002N"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T13002D"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T2106M"] = [new(PerPixelLayers: 48, TraceMessage: "Forcing {0} transparent layers")],
            ["T1212M"] = [new(PerPixelLayers: 96, TraceMessage: "Forcing {0} transparent layers")],
            ["T-9707N"] = [new(PerPixelLayers: 152, TraceMessage: "Forcing {0} transparent layers")],
            ["T-9709D-50"] = [new(PerPixelLayers: 152, TraceMessage: "Forcing {0} transparent layers")],
            ["T17721N"] = [new(PerPixelLayers: 152, TraceMessage: "Forcing {0} transparent layers")],
            ["T46604D"] = [new(PerPixelLayers: 152, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-51033"] = [new(PerPixelLayers: 96, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-5103350"] = [new(PerPixelLayers: 96, TraceMessage: "Forcing {0} transparent layers")],
            ["HDR-0103"] = [new(PerPixelLayers: 96, TraceMessage: "Forcing {0} transparent layers")],
            ["T40203N"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["T40212N"] = [new(PerPixelLayers: 86, TraceMessage: "Forcing {0} transparent layers")],
            ["T17726D 50"] = [new(PerPixelLayers: 86, TraceMessage: "Forcing {0} transparent layers")],
            ["T44102N"] = [new(PerPixelLayers: 100, TraceMessage: "Forcing {0} transparent layers")],
            ["T12502N"] = [new(PerPixelLayers: 200, TraceMessage: "Forcing {0} transparent layers")],
            ["T12501D 50"] = [new(PerPixelLayers: 200, TraceMessage: "Forcing {0} transparent layers")],
            ["T9708D  50"] = [new(PerPixelLayers: 173, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-51038"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-5103850"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["HDR-0026"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["36801N"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["36802D 80"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["36802D 18"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["T15112N"] = [new(PerPixelLayers: 44, TraceMessage: "Forcing {0} transparent layers")],
            ["T1208N"] = [new(PerPixelLayers: 56, TraceMessage: "Forcing {0} transparent layers")],
            ["T7009D50"] = [new(PerPixelLayers: 56, TraceMessage: "Forcing {0} transparent layers")],
            ["HDR-0113"] = [new(UseDCNet: true, TraceMessage: "Forcing DCNet use")],
            ["HDR-0091"] = [new(UseDCNet: true, TraceMessage: "Forcing DCNet use")],
            ["HDR-0164"] = [new(WidescreenGameHacks: false, RequireFourthDisc: true)],
            ["MK-5118450"] = [new(WidescreenGameHacks: false, RequireFourthDisc: true)],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Arcade =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["COSMIC SMASH IN JAPAN"] = [new(TranslucentPolygonDepthMask: true, TraceMessage: "Enabling translucent depth multipass for game {0}")],
            ["MONKEY BALL JAPAN VERSION"] = [new(TranslucentPolygonDepthMask: true, TraceMessage: "Enabling translucent depth multipass for game {0}")],
            ["BEACH SPIKERS JAPAN"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["CHOCO MARKER"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["LOVE AND BERRY USA VER1.003"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["LOVE AND BERRY USA VER2.000"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["RADIRGY NOA"] = [new(ForceFreePlay: false, TraceMessage: "Disabling Free Play for game {0}")],
            ["VIRTUAL-ON ORATORIO TANGRAM"] = [new(Region: DreamcastConfigurationConstants.JapanRegion, TraceMessage: "Forcing Japan region for game {0}")],
            ["CAPCOM VS SNK PRO  JAPAN"] = [new(ExtraDepthScale: 10000f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["SEGA STRIKE FIGHTER IN JPN-SLAVE"] = [new(MuteAudio: true)],
        };

    internal const string TouchScreenProductId = "HDR-0094";
}
```

#### `Compatibility/Services/Dreamcast.Game.Patch.Apply.cs`

```csharp
using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void ApplyGamePatches()
    {
        string productId = DreamcastSettings.Content.GameId;
        Trace.TraceInformation($"Game ID is [{productId}]");
        if (Sh4.Platform.IsConsole)
        {
            ApplyGamePatches(DreamcastGamePatches.ConsoleBeforeContent, productId);
            ConfigureContentRegion();
            if (!ConfigureContentCable() &&
                DreamcastOptions.Cable.Value <= DreamcastConfigurationConstants.LastVgaCable)
                ApplyGamePatches(DreamcastGamePatches.Vga, productId);
            if (DreamcastOptions.Cable.Value == DreamcastConfigurationConstants.RgbCable)
                ApplyGamePatches(DreamcastGamePatches.Rgb, productId);
            if (DreamcastGamePatches.RealBios.ContainsKey(productId))
                ApplyGamePatches(DreamcastGamePatches.RealBios, productId);
            else if (DreamcastReios.IpMetadata.IsMilCd())
                ApplyGamePatch(new(UseReios: false, TraceMessage: "Forcing real BIOS"), productId);
            else
                ApplyGamePatches(DreamcastGamePatches.HleBios, productId);
            ApplyGamePatches(DreamcastGamePatches.Broadcast, productId);
            ApplyGamePatches(DreamcastGamePatches.ConsoleAfterBroadcast, productId);
        }
        else if (Sh4.Platform.IsArcade)
            ApplyGamePatches(DreamcastGamePatches.Arcade, productId);
    }

    private static void ApplyGamePatches(
        IReadOnlyDictionary<string, DreamcastGamePatch[]> catalogue, string productId)
    {
        if (!catalogue.TryGetValue(productId, out var patches))
            return;
        foreach (DreamcastGamePatch patch in patches)
            ApplyGamePatch(patch, productId);
    }

    private static void ApplyGamePatch(DreamcastGamePatch patch, string productId)
    {
        if (patch.RequireFourthDisc &&
            !DreamcastReios.IpMetadata.DiscNumber[..5].SequenceEqual("4/4  "u8))
            return;
        if (patch.TraceMessage is { } message)
        {
            if (patch.PerPixelLayers is { } layers)
                Trace.TraceInformation(message, layers);
            else
                Trace.TraceInformation(message, productId);
        }
        if (patch.RenderToTextureBuffer is { } renderToTextureBuffer)
            DreamcastOptions.RenderToTextureBuffer.Override(renderToTextureBuffer);
        if (patch.TranslucentPolygonDepthMask is { } translucentPolygonDepthMask)
            DreamcastOptions.TranslucentPolygonDepthMask.Override(translucentPolygonDepthMask);
        if (patch.ExtraDepthScale is { } extraDepthScale)
            DreamcastOptions.ExtraDepthScale.Override(extraDepthScale);
        if (patch.Region is { } region)
            DreamcastOptions.Region.Override(region);
        if (patch.Cable is { } cable)
            DreamcastOptions.Cable.Override(cable);
        if (patch.UseReios is { } useReios)
            DreamcastOptions.UseReios.Override(useReios);
        if (patch.Broadcast is { } broadcast)
            DreamcastOptions.Broadcast.Override(broadcast);
        if (patch.EmulateFramebuffer is { } emulateFramebuffer)
            DreamcastOptions.EmulateFramebuffer.Override(emulateFramebuffer);
        if (patch.Language is { } language)
            DreamcastOptions.Language.Override(language);
        if (patch.NativeDepthInterpolation is { } nativeDepthInterpolation)
            DreamcastOptions.NativeDepthInterpolation.Override(nativeDepthInterpolation);
        if (patch.PerPixelLayers is { } perPixelLayers)
            DreamcastOptions.PerPixelLayers.Override(perPixelLayers);
        if (patch.UseDCNet is { } useDCNet)
            DreamcastOptions.UseDCNet.Override(useDCNet);
        if (patch.WidescreenGameHacks is { } widescreenGameHacks)
            DreamcastOptions.WidescreenGameHacks.Override(widescreenGameHacks);
        if (patch.ForceFreePlay is { } forceFreePlay)
            DreamcastOptions.ForceFreePlay.Override(forceFreePlay);
        if (patch.MuteAudio is { } muteAudio)
            DreamcastSettings.Aica.MuteAudio = muteAudio;
    }
}
```

#### `Configuration/Constants/Dreamcast.Configuration.Constants.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastConfigurationConstants
{
    internal const int JapanRegion = 0;
    internal const int UsaRegion = 1;
    internal const int EuropeRegion = 2;
    internal const int AutomaticRegion = 3;
    internal const int LastVgaCable = 1;
    internal const int RgbCable = 2;
    internal const int CompositeCable = 3;
    internal const int NtscBroadcast = 0;
    internal const int PalBroadcast = 1;
    internal const int AutomaticBroadcast = 4;
    internal const int EnglishLanguage = 1;
    internal const int WidescreenCheatStretching = 134;
}
```

#### `Configuration/Services/Dreamcast.Content.Configuration.cs`

```csharp
using System.Diagnostics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private static void ConfigureContentRegion()
    {
        ReadOnlySpan<byte> areas = DreamcastReios.IpMetadata.AreaSymbols;
        bool regionUsa = areas.Contains((byte)'U');
        bool regionEurope = areas.Contains((byte)'E');
        bool regionJapan = areas.Contains((byte)'J');
        if (regionUsa || regionEurope || regionJapan)
        {
            switch (DreamcastOptions.Region.Value)
            {
            case DreamcastConfigurationConstants.JapanRegion:
                if (!regionJapan)
                {
                    Trace.TraceInformation($"Japan region not supported. Using {(regionUsa ? "USA" : "Europe")} instead");
                    DreamcastOptions.Region.Override(regionUsa ? DreamcastConfigurationConstants.UsaRegion : DreamcastConfigurationConstants.EuropeRegion);
                }
                break;
            case DreamcastConfigurationConstants.UsaRegion:
                if (!regionUsa)
                {
                    Trace.TraceInformation($"USA region not supported. Using {(regionEurope ? "Europe" : "Japan")} instead");
                    DreamcastOptions.Region.Override(regionEurope ? DreamcastConfigurationConstants.EuropeRegion : DreamcastConfigurationConstants.JapanRegion);
                }
                break;
            case DreamcastConfigurationConstants.EuropeRegion:
                if (!regionEurope)
                {
                    Trace.TraceInformation($"Europe region not supported. Using {(regionUsa ? "USA" : "Japan")} instead");
                    DreamcastOptions.Region.Override(regionUsa ? DreamcastConfigurationConstants.UsaRegion : DreamcastConfigurationConstants.JapanRegion);
                }
                break;
            case DreamcastConfigurationConstants.AutomaticRegion:
                if (regionUsa)
                    DreamcastOptions.Region.Override(DreamcastConfigurationConstants.UsaRegion);
                else if (regionEurope)
                    DreamcastOptions.Region.Override(DreamcastConfigurationConstants.EuropeRegion);
                else
                    DreamcastOptions.Region.Override(DreamcastConfigurationConstants.JapanRegion);
                break;
            }
        }
        else
            Trace.TraceWarning("No region specified in IP.BIN");
        if (DreamcastOptions.Broadcast.Value == DreamcastConfigurationConstants.AutomaticBroadcast)
            DreamcastOptions.Broadcast.Override(DreamcastOptions.Region.Value == DreamcastConfigurationConstants.EuropeRegion
                ? DreamcastConfigurationConstants.PalBroadcast : DreamcastConfigurationConstants.NtscBroadcast);
    }

    private static bool ConfigureContentCable()
    {
        if (DreamcastOptions.Cable.Value <= DreamcastConfigurationConstants.LastVgaCable &&
            !DreamcastReios.IpMetadata.SupportsVga())
        {
            Trace.TraceInformation("Game doesn't support VGA. Using TV Composite instead");
            DreamcastOptions.Cable.Override(DreamcastConfigurationConstants.CompositeCable);
            return true;
        }
        return false;
    }
}
```

#### `Configuration/Services/Dreamcast.Game.Configuration.cs`

```csharp
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal static partial void LoadGameSpecificSettings()
    {
        if (Instance.Sh4.Platform.IsConsole)
        {
            DreamcastReios.DiskId();
            string gameId = Encoding.Latin1.GetString(DreamcastReios.IpMetadata.ProductNumber).TrimEnd();
            int terminator = gameId.IndexOf('\0');
            if (terminator >= 0)
                gameId = gameId[..terminator];
            DreamcastSettings.Content.GameId = gameId;
            if (gameId.Length == 0)
                return;
        }

        Instance.ApplyGamePatches();
        DreamcastOptions.SetGameId(DreamcastSettings.Content.GameId);
        Instance.Holly.GraphicsInitCustomTextures();
        DreamcastOptions.Load(true);

        ConfigureSessionOptions();
    }
}
```

#### `Configuration/Services/Dreamcast.Session.Configuration.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private static void ConfigureSessionOptions()
    {
        if (DreamcastOptions.GGPOEnable.Value || DreamcastSettings.RaHardcoreMode)
            DreamcastOptions.Sh4Clock.Override(DreamcastHardwareDescription.CpuClockMegahertz);
        if (DreamcastSettings.RaHardcoreMode)
        {
            DreamcastOptions.WidescreenGameHacks.Override(false);
            DreamcastOptions.DynarecEnabled.Override(true);
        }
    }

    private static void ConfigureSessionAchievements()
    {
#if USE_RACHIEVEMENTS
        if (DreamcastOptions.GGPOEnable.Value)
            DreamcastOptions.EnableAchievements.Override(false);
        DreamcastSettings.RaHardcoreMode = DreamcastOptions.EnableAchievements.Value
            && DreamcastOptions.AchievementsHardcoreMode.Value && DreamcastHost.ArcadeDevices?.NetworkSupported != true;
#endif
    }

    private static void ConfigureSessionFramebuffer()
    {
        if (DreamcastOptions.GGPOEnable.Value && DreamcastOptions.ThreadedRendering.Value)
            DreamcastOptions.EmulateFramebuffer.Override(false);
    }

    private void ConfigureOnlineSession(bool online)
    {
        if (online && Sh4.Platform.IsConsole && DreamcastOptions.Sh4Clock.Value != DreamcastHardwareDescription.CpuClockMegahertz)
        {
            DreamcastOptions.Sh4Clock.Override(DreamcastHardwareDescription.CpuClockMegahertz);
            GetSh4Executor().ResetCache();
        }
    }
}
```

#### `Dreamcast.Hardware.Description.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastHardwareDescription
{
    private const uint KiB = 1024;
    private const uint MiB = 1024 * KiB;
    internal const int CpuClockMegahertz = 200;
    internal const uint ExpandedRamBytes = 32 * MiB;

    internal static (uint RamSize, uint VramSize, uint AramSize, uint BiosSize, uint FlashSize) Memory { get; } =
        (16 * MiB, 8 * MiB, 2 * MiB, 2048 * KiB, 128 * KiB);
}
```

#### `../Naomi/Naomi.Hardware.Description.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi;

internal static class NaomiHardwareDescription
{
    private const uint KiB = 1024;
    private const uint MiB = 1024 * KiB;

    internal static (uint RamSize, uint VramSize, uint AramSize, uint BiosSize, uint FlashSize) Memory { get; } =
        (32 * MiB, 16 * MiB, 8 * MiB, 2048 * KiB, 32 * KiB);
}
```

#### `../Naomi2/Naomi2.Hardware.Description.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi2;

internal static class Naomi2HardwareDescription
{
    private const uint KiB = 1024;
    private const uint MiB = 1024 * KiB;

    internal static (uint RamSize, uint VramSize, uint AramSize, uint BiosSize, uint FlashSize) Memory { get; } =
        (32 * MiB, 16 * MiB, 8 * MiB, 2048 * KiB, 32 * KiB);
}
```

#### `../Atomiswave/Atomiswave.Hardware.Description.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Atomiswave;

internal static class AtomiswaveHardwareDescription
{
    private const uint KiB = 1024;
    private const uint MiB = 1024 * KiB;

    internal static (uint RamSize, uint VramSize, uint AramSize, uint BiosSize, uint FlashSize) Memory { get; } =
        (16 * MiB, 8 * MiB, 2 * MiB, 128 * KiB, 128 * KiB);
}
```

#### `../SystemSp/SystemSp.Hardware.Description.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.SystemSp;

internal static class SystemSpHardwareDescription
{
    private const uint KiB = 1024;
    private const uint MiB = 1024 * KiB;

    internal static (uint RamSize, uint VramSize, uint AramSize, uint BiosSize, uint FlashSize) Memory { get; } =
        (32 * MiB, 16 * MiB, 8 * MiB, 2048 * KiB, 128 * KiB);
}
```

#### `Dreamcast.Platform.Configuration.cs`

```csharp
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void SetPlatform(Sh4PlatformSystem system)
    {
        var platform = Sh4.Platform;
        if (platform.VramSize != 0)
            _memoryMap.UnprotectVram(0, platform.VramSize);
        switch (system)
        {
            case Sh4PlatformSystem.Dreamcast:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    DreamcastHardwareDescription.Memory;
                if (DreamcastOptions.RamMod32MB.Value)
                    platform.RamSize = DreamcastHardwareDescription.ExpandedRamBytes;
                break;
            case Sh4PlatformSystem.Naomi:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi.NaomiHardwareDescription.Memory;
                break;
            case Sh4PlatformSystem.Naomi2:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi2.Naomi2HardwareDescription.Memory;
                break;
            case Sh4PlatformSystem.Atomiswave:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Atomiswave.AtomiswaveHardwareDescription.Memory;
                break;
            case Sh4PlatformSystem.SystemSp:
                (platform.RamSize, platform.VramSize, platform.AramSize, platform.BiosSize, platform.FlashSize) =
                    global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.SystemSp.SystemSpHardwareDescription.Memory;
                break;
            default:
                Sh4Machine.Die("Unsupported platform");
                break;
        }
        platform.System = system;
        platform.RamMask = platform.RamSize - 1;
        platform.VramMask = platform.VramSize - 1;
        platform.AramMask = platform.AramSize - 1;
        AicaChip.ConfigureRam(platform.AramSize, platform.AramMask);
        Holly.GraphicsConfigureHardware(new HollyGraphicsHardware(
            platform.VramSize, platform.VramMask, platform.IsArcade,
            platform.System == Sh4PlatformSystem.Naomi2));
        Sh4.InitializeMappings();
    }
}
```

#### `Dreamcast.Hardware.Bindings.cs`

```csharp
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void BindHardware(DreamcastHollyHost hollyHost)
    {
        DreamcastOptions.ApplyGraphicsOptions();
        _memoryMap.BindHolly(Holly);
        AicaChip.BindHostInputs(new AicaHostInputs(
            () => Sh4.RollbackEnabled,
            version => Sh4.Platform.System == Sh4PlatformSystem.Atomiswave &&
                version < DreamcastStateCompatibilityConstants.AtomiswaveAudioRamLayoutVersion
                ? DreamcastStateCompatibilityConstants.LegacyAtomiswaveAudioRamPadding : 0,
            static (condition, expression, function, file, line) =>
                Sh4Machine.Verify(condition, expression, function, file, line)));
        Sh4.BindMachine(
            BoardSerialIds.WriteBoardId, BoardSerialIds.ReadBoardId, GetSh4Executor,
            static () => DreamcastSettings.Aica.MuteAudio,
            static () => DreamcastSettings.Input.FastForwardMode,
            RequestReset, RestartCpu, () =>
            {
                GetSh4Executor().Stop();
                DreamcastHost.RequestShutdown?.Invoke();
            }, DreamcastReios.Trap);
        Holly.GraphicsBind(VBlank, () => GetSh4Executor().Stop());
        Holly.GraphicsBindClock(hollyHost, Sh4.GetClockCycles);
        DreamcastHostStorage.BindGraphicsStorage(Holly);
        MapleSettings.BindGraphicsPointingInput(Holly);
        Holly.GraphicsBindHostInputs(new HollyGraphicsHostInputs(
            static () => DreamcastSettings.Input.FastForwardMode,
            () => Sh4.Content.GameId,
            () => Sh4.Content.Path,
            Sh4.GetWritableDataPath,
            Sh4HostNotifications.Translate,
            Sh4Machine.EnterHostFloatingPointMode,
            Sh4.RestoreGuestFloatingPointMode));
        Holly.GraphicsBindDiagnostics(
            static (condition, expression, function, file, line) =>
                Sh4Machine.Verify(condition, expression, function, file, line),
            static (reason, function, file, line) => Sh4Machine.Die(reason, function, file, line));
        DreamcastFirmwareStorage.Bind(new(
            static () => new(
                DreamcastOptions.Region.Value, DreamcastOptions.Language.Value, DreamcastOptions.Broadcast.Value,
                DreamcastOptions.IspUsername.Value, DreamcastSettings.Content.FileName, DreamcastSettings.Content.GameId,
                DreamcastOptions.MultiboardSlaves.Value, DreamcastSettings.Naomi.Slave,
                DreamcastSettings.Naomi.DrivingSimSlave != 0, DreamcastOptions.GGPOEnable.Value,
                DreamcastSettings.Network.Md5.Bios, DreamcastSettings.Network.Md5.NvMemory,
                DreamcastSettings.Network.Md5.NvMemory2),
            DreamcastHostStorage.FindFlash, DreamcastHostStorage.GetFlashSavePath,
            DreamcastHostStorage.GetArcadeFlashPath, DreamcastHostStorage.GetFileBasename, DreamcastResources.Load,
            DreamcastReios.SetFlash, DreamcastReios.Reset));
        MapleMachine.BindHost(static () => DreamcastOptions.UsePhysicalVmuMemory.Value, Run);
    }
}
```

#### `Dreamcast.Content.Lifecycle.cs`

```csharp
using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private const string BiosTitle = "Dreamcast BIOS";

    internal partial void LoadGame(string? path, DreamcastLoadProgress? progress)
    {
        Init();
        try
        {
            Debug.WriteLine($"Loading game {path ?? "(nil)"}");

            if (!string.IsNullOrEmpty(path))
            {
                DreamcastSettings.Content.Path = path;
                try
                {
                    var file = DreamcastHostStorage.GetFileInfo(DreamcastSettings.Content.Path);
                    DreamcastSettings.Content.FileName = file.Name;
                    if (DreamcastSettings.Content.Title.Length == 0)
                        DreamcastSettings.Content.Title = DreamcastHostStorage.GetFileBasename(file.Name);
                }
                catch (DreamcastStorageException)
                {
                    if (!DreamcastSettings.Naomi.Slave)
                        throw;
                    DreamcastSettings.Content.FileName = path;
                }
            }
            else
            {
                DreamcastSettings.Content.Path = string.Empty;
                DreamcastSettings.Content.FileName = string.Empty;
            }

            SetPlatform(GetGamePlatform(DreamcastSettings.Content.FileName));
            Sh4.MapDefaultMemory();
            DreamcastOptions.Reset();
            DreamcastOptions.Load(false);
            Reset(true);
            DreamcastSettings.Network.Md5.Clear();
            MapleMachine.ClearDigests();

            if (Sh4.Platform.IsConsole)
            {
                if (DreamcastSettings.Content.Path.Length == 0)
                {
                    if (!DreamcastFirmwareStorage.LoadFiles())
                        throw new DreamcastException(string.Format(Sh4HostNotifications.Translate("No BIOS file found in {0}"),
                            DreamcastHostStorage.GetFlashSavePath("", "")));
                    DreamcastDiscDrive.InitDrive("");
                }
                else
                {
                    string extension = DreamcastHostStorage.GetFileExtension(DreamcastSettings.Content.Path);
                    if (extension != "elf")
                    {
                        if (DreamcastDiscDrive.InitDrive(DreamcastSettings.Content.Path))
                        {
                            LoadGameSpecificSettings();
                            if (DreamcastOptions.UseReios.Value || !DreamcastFirmwareStorage.LoadFiles())
                            {
                                DreamcastFirmwareStorage.LoadHle();
                                Trace.TraceInformation("Did not load BIOS, using reios");
                                if (!DreamcastOptions.UseReios.Value && DreamcastOptions.UseReios.IsReadOnly)
                                    Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("This game requires a real BIOS"), 15000);
                            }
                        }
                        else
                        {
                            DreamcastSettings.Content.Path = string.Empty;
                            if (!DreamcastFirmwareStorage.LoadFiles())
                                throw new DreamcastException(Sh4HostNotifications.Translate("This media cannot be loaded"));
                            DreamcastDiscDrive.InitDrive("");
                        }
                    }
                    else
                    {
                        DreamcastFirmwareStorage.LoadHle();
                        DreamcastDiscDrive.InitDrive("");
                    }
                }

                if (DreamcastSettings.Content.Path.Length == 0)
                    DreamcastSettings.Content.Title = BiosTitle;
                if (progress is not null)
                    progress.Progress = 1.0f;
            }
            else if (Sh4.Platform.IsArcade)
            {
                DreamcastHost.RequireArcadeDevices().LoadRom(DreamcastSettings.Content.Path, DreamcastSettings.Content.FileName, progress);
                DreamcastFirmwareStorage.LoadFiles();
                LoadGameSpecificSettings();
                DreamcastHost.RequireArcadeDevices().LoadBios(path);
            }

            MapleMachine.DestroyDevices();
            MapleMachine.CreateDevices();
            AttachSerialPeripherals();
            if (Sh4.Platform.IsNaomi)
                DreamcastHost.RequireArcadeDevices().ConfigureEeprom();

            ConfigureSessionAchievements();
            if (DreamcastHost.ResetCheats?.Invoke(DreamcastSettings.Content.GameId) == true)
            {
                Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("Widescreen cheat activated"), 2000);
                DreamcastOptions.ScreenStretching.Override(DreamcastConfigurationConstants.WidescreenCheatStretching);
            }
            LoadGameSpecificSettings();
            DreamcastHost.BeginNetworkHandshake?.Invoke();
            DreamcastSettings.Input.FastForwardMode = false;
            DreamcastEvents.Broadcast(DreamcastEvent.Start);
            if (DreamcastSettings.Content.Path.Length != 0)
            {
#if !LIBRETRO
                if (DreamcastOptions.GGPOEnable.Value)
                    DreamcastStateFiles.Load(-1);
                else if (DreamcastOptions.AutoLoadState.Value
                    && DreamcastHost.ArcadeDevices?.NetworkSupported != true && !DreamcastSettings.Naomi.Multiboard)
                    DreamcastStateFiles.Load(DreamcastOptions.SavestateSlot.Value);
#endif
            }
            if (progress is not null)
            {
#if GDB_SERVER
                if (DreamcastOptions.GDB.Value && DreamcastOptions.GDBWaitForConnection.Value)
                    progress.Label = "Waiting for debugger...";
                else
#endif
                    progress.Label = Sh4HostNotifications.Translate("Starting...");
            }
            _state = State.Loaded;
        }
        catch
        {
            _state = State.Error;
            throw;
        }
    }

    internal partial void UnloadGame()
    {
        try
        {
            Stop();
        }
        catch (Exception)
        {
        }

        if (_state is State.Loaded or State.Error)
        {
#if !LIBRETRO
            if (_state == State.Loaded && DreamcastOptions.AutoSaveState.Value
                && DreamcastSettings.Content.Path.Length != 0 && !DreamcastSettings.Naomi.Multiboard
                && !DreamcastOptions.GGPOEnable.Value && DreamcastHost.ArcadeDevices?.NetworkSupported != true)
                DreamcastStateFiles.SaveAutomatic(false);
#endif
            try
            {
                Reset(true);
            }
            catch (DreamcastException error)
            {
                Trace.TraceError(error.Message);
            }
            finally
            {
                DetachSerialPeripherals();
            }
            MapleMachine.DestroyDevices(true);
            DreamcastOptions.Reset();
            DreamcastOptions.Load(false);
            DreamcastSettings.Content.Reset();
            Sh4.Platform.System = Sh4PlatformSystem.Dreamcast;
            Holly.GraphicsTerminateCustomTextures();
            _state = State.Init;
            DreamcastEvents.Broadcast(DreamcastEvent.Terminate);
        }
    }
}
```

#### `Dreamcast.Media.cs`

```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal partial void InsertGdRom(string path)
    {
        if (Sh4.Platform.IsArcade)
            return;
        DreamcastDiscDrive.InsertDisk(path);
        DreamcastSettings.Content.Path = path;
        DiscChange();
    }

    internal partial void OpenGdRom()
    {
        if (Sh4.Platform.IsArcade)
            return;
        DreamcastDiscDrive.OpenLid();
        DreamcastSettings.Content.Path = string.Empty;
        DiscChange();
    }

    private static partial void DiscChange()
    {
        DreamcastOptions.Reset();
        DreamcastOptions.Load(false);
        Instance.Holly.GraphicsTerminateCustomTextures();
        if (DreamcastSettings.Content.Path.Length != 0)
        {
            var file = DreamcastHostStorage.GetFileInfo(DreamcastSettings.Content.Path);
            DreamcastSettings.Content.FileName = file.Name;
            LoadGameSpecificSettings();
        }
        else
        {
            DreamcastSettings.Content.Reset();
            DreamcastSettings.Content.Title = BiosTitle;
        }

        if (DreamcastHost.ResetCheats?.Invoke(DreamcastSettings.Content.GameId) == true)
            DreamcastOptions.ScreenStretching.Override(DreamcastConfigurationConstants.WidescreenCheatStretching);
        DreamcastEvents.Broadcast(DreamcastEvent.DiscChange);
    }
}
```

#### `Dreamcast.Serial.Peripherals.cs`

```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private readonly Hks0100TouchScreen _touchScreen = new();

    private void AttachSerialPeripherals()
    {
        if (Sh4.Platform.IsConsole &&
            DreamcastSettings.Content.GameId == DreamcastGamePatches.TouchScreenProductId)
        {
            _touchScreen.Reset();
            Sh4.AttachSerialFifoPeripheral(_touchScreen);
        }
    }

    private void DetachSerialPeripherals() => Sh4.DetachSerialFifoPeripheral(_touchScreen);
}
```

#### `Dreamcast.Execution.cs`

```csharp
using System.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private partial void RunInternal()
    {
        _runner.Init();
        try
        {
            if (_singleStep)
            {
                GetSh4Executor().Step();
                _singleStep = false;
            }
            else if (_stepRangeTo != 0)
            {
                while (Sh4.ProgramCounter >= _stepRangeFrom
                    && Sh4.ProgramCounter < _stepRangeTo)
                {
                    GetSh4Executor().Step();
                }
                _stepRangeFrom = 0;
                _stepRangeTo = 0;
            }
            else
            {
                do
                {
                    _resetRequested = false;
                    GetSh4Executor().Run();
                    if (_resetRequested)
                    {
                        DreamcastFirmwareStorage.SaveFiles();
                        Reset(false);
                        if (!RestartCpu())
                            _resetRequested = false;
                    }
                }
                while (_resetRequested);
            }
        }
        catch
        {
            _runner.Term();
            throw;
        }
    }

    internal partial void Run()
    {
        Sh4Machine.Verify(_state == State.Running);
        _startTime = Sh4.GetClockCycles();
        if (!_singleStep && _stepRangeTo == 0)
            GetSh4Executor().Start();
        try
        {
            RunInternal();
            if (Ggpo.Active())
                Ggpo.NextFrame();
        }
        catch (Exception error)
        {
            Trace.TraceError($"Exception: {error.Message}");
            SetNetworkState(false);
            _state = State.Error;
            GetSh4Executor().Stop();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
            throw;
        }
    }

    internal partial void Step()
    {
        _singleStep = true;
        Start();
        Stop();
    }

    internal partial void StepRange(uint from, uint to)
    {
        _stepRangeFrom = from;
        _stepRangeTo = to;
        Start();
        Stop();
    }

    internal partial bool RestartCpu()
    {
        lock (_mutex)
        {
            if (_state != State.Running)
                return false;
            GetSh4Executor().Start();
            return true;
        }
    }

    internal partial Sh4Execution GetSh4Executor()
    {
#if !SH4_DYNAREC_NONE
        if (DreamcastOptions.DynarecEnabled.Value)
            return _recompiler!;
#endif
        return _interpreter!;
    }
}
```

#### `Dreamcast.Execution.Workers.cs`

```csharp
using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private DreamcastExecutionWorker? _vblankProducer;

    internal partial void Start()
    {
        if (!DreamcastOptions.ThreadedRendering.Value || !DreamcastOptions.VblankPacing.Value)
            StopVblankProducer();
        if (_state == State.Running)
            return;
        if (_state != State.Loaded)
        {
            Trace.TraceWarning($"Unexpected emu state {(int)_state}");
            return;
        }

        _state = State.Running;
        Sh4.SetMemoryHandlers();
        ConfigureSessionFramebuffer();
        Sh4.SetUpSerialPort();
        Sh4.ProtectWatchedMemory();

        if (DreamcastOptions.ThreadedRendering.Value && !DreamcastOptions.VblankPacing.Value)
        {
            lock (_mutex)
            {
                ReleaseCpuExecutionOwner();
                GetSh4Executor().Start();
                _continuousProducer = new DreamcastExecutionWorker(
                    RunThread, CancelVblankExecution, Holly.GraphicsWakeRenderConsumer,
                    ReleaseCpuExecutionOwner);
                try { _continuousGeneration = _continuousProducer.Request(); }
                catch
                {
                    try { _continuousProducer.Dispose(); }
                    finally { _continuousProducer = null; }
                    throw;
                }
            }
        }
        else
        {
            _stopRequested = false;
            DreamcastAudioOutput.Reset();
        }

        DreamcastEvents.Broadcast(DreamcastEvent.Resume);
    }

    internal partial void Stop()
    {
        if (_state != State.Running)
        {
            try { StopVblankProducer(); }
            finally { StopContinuousProducer(); }
            return;
        }
        if (DreamcastOptions.GGPOEnable.Value)
            DreamcastHost.EndNetworkHandshake?.Invoke();

        try
        {
            lock (_mutex)
            {
                _state = State.Loaded;
                GetSh4Executor().Stop();
            }
        }
        finally
        {
            try { StopVblankProducer(); }
            finally { StopContinuousProducer(); }
        }
        if (DreamcastOptions.ThreadedRendering.Value && !DreamcastOptions.VblankPacing.Value)
        {
            if (_continuousProducer?.IsWorkerThread == true)
            {
                StopContinuousProducer();
                return;
            }
            try
            {
                Holly.GraphicsCancelEmulationWait();
            }
            finally
            {
                try
                {
                    CheckStatus(true);
                }
                catch (DreamcastException error)
                {
                    Trace.TraceWarning(error.Message);
                    throw;
                }
            }
            DreamcastFirmwareStorage.SaveFiles();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
        }
        else
        {
#if ANDROID
            _stopRequested = true;
#else
            DreamcastAudioOutput.Reset();
            DreamcastFirmwareStorage.SaveFiles();
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
#endif
        }
    }

    private void RunThread()
    {
        Thread.CurrentThread.Name ??= "SegaEmu-emu";
        DreamcastAudioOutput.Reset();
        try
        {
            while ((_state == State.Running || _singleStep || _stepRangeTo != 0)
                && _continuousProducer?.ExitRequested != true)
            {
                _startTime = Sh4.GetClockCycles();
                RunInternal();
                if (!Ggpo.NextFrame())
                    break;
            }
        }
        catch
        {
            SetNetworkState(false);
            GetSh4Executor().Stop();
            throw;
        }
        finally
        {
            DreamcastAudioOutput.Reset();
        }
    }

    private partial bool CheckStatus(bool wait)
    {
        try
        {
            DreamcastExecutionWorker? result;
            long generation;
            lock (_mutex)
            {
                result = _continuousProducer;
                generation = _continuousGeneration;
            }
            if (result is not null)
            {
                if (!wait && !result.IsCompleted(generation))
                    return true;
                try { result.Complete(generation); }
                finally { StopContinuousProducer(); }
            }
            return false;
        }
        catch
        {
            DreamcastEvents.Broadcast(DreamcastEvent.Pause);
            _state = State.Error;
            throw;
        }
    }

    private void CancelVblankExecution()
    {
        try { GetSh4Executor().Stop(); }
        finally
        {
            try { AicaChip.RequestExecutionExit(); }
            finally { Holly.GraphicsCancelEmulationWait(); }
        }
    }

    private void StopVblankProducer()
    {
        DreamcastExecutionWorker? producer;
        lock (_mutex)
            producer = _vblankProducer;
        if (producer is null)
            return;
        try
        {
            producer.Dispose();
        }
        finally
        {
            lock (_mutex)
                if (ReferenceEquals(_vblankProducer, producer) && !producer.IsAlive)
                    _vblankProducer = null;
        }
    }

    private void StopContinuousProducer()
    {
        DreamcastExecutionWorker? producer;
        lock (_mutex) producer = _continuousProducer;
        if (producer is null) return;
        try { producer.Dispose(); }
        finally
        {
            lock (_mutex)
                if (ReferenceEquals(_continuousProducer, producer) && !producer.IsAlive)
                    _continuousProducer = null;
        }
    }

    private bool TryRunOnExecutionOwner(Action action)
    {
        DreamcastExecutionWorker? producer;
        long generation;
        bool continuous;
        lock (_mutex)
        {
            continuous = _continuousProducer is not null;
            producer = _continuousProducer ?? _vblankProducer;
            generation = _continuousGeneration;
        }
        if (producer is null || producer.IsWorkerThread) return false;
        try
        {
            if (!continuous)
            {
                producer.InvokeOwner(action);
                return true;
            }
            producer.InvokeOwner(() =>
            {
                action();
                if (_state == State.Running) GetSh4Executor().Start();
            });
            producer.Complete(generation);
            lock (_mutex)
                if (_state == State.Running && ReferenceEquals(_continuousProducer, producer))
                    _continuousGeneration = producer.Request();
            return true;
        }
        catch
        {
            if (continuous) StopContinuousProducer();
            else StopVblankProducer();
            throw;
        }
    }

    private void DrainVblankProducer()
    {
        if (_vblankProducer?.IsWorkerThread == true) return;
        try { _vblankProducer?.Drain(); }
        finally { StopVblankProducer(); }
    }

    private void ReleaseCpuExecutionOwner()
    {
        try { _recompiler?.ReleaseExecutionResources(); }
        finally
        {
            try { AicaChip.ReleaseExecutionResources(); }
            finally { _runner.Term(); }
        }
    }
}
```

#### `Constants/Dreamcast.Video.Scheduling.Constants.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastVideoSchedulingConstants
{
    internal const ulong UnpacedVblankBudgetMilliseconds = 50;
}
```

#### `Dreamcast.Video.Scheduling.cs`

```csharp
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal partial bool Render()
    {
        if (!DreamcastOptions.ThreadedRendering.Value || !DreamcastOptions.VblankPacing.Value)
            StopVblankProducer();
        if (!DreamcastOptions.ThreadedRendering.Value)
        {
            StopContinuousProducer();
            if (_stopRequested)
            {
                _stopRequested = false;
                DreamcastAudioOutput.Reset();
                DreamcastFirmwareStorage.SaveFiles();
                DreamcastEvents.Broadcast(DreamcastEvent.Pause);
                return false;
            }
            if (_state != State.Running)
                return false;
            Run();
            return true;
        }
        if (DreamcastOptions.VblankPacing.Value)
            return RenderVblankBudget();
        if (!CheckStatus())
            return false;
        if (_state != State.Running)
            return false;
        return Holly.GraphicsSingleFrame(true);
    }

    private bool RenderVblankBudget()
    {
        DreamcastExecutionWorker producer;
        long generation;
        lock (_mutex)
        {
            if (_state != State.Running)
                return false;
            if (_vblankProducer is { IsAlive: false } finished)
            {
                finished.Dispose();
                _vblankProducer = null;
            }
            if (_vblankProducer is null)
            {
                ReleaseCpuExecutionOwner();
                _vblankProducer = new DreamcastExecutionWorker(
                    Run, CancelVblankExecution, Holly.GraphicsWakeRenderConsumer,
                    ReleaseCpuExecutionOwner);
            }
            producer = _vblankProducer;
            generation = producer.Request();
        }
        Exception? renderFailure = null;
        try
        {
            Holly.GraphicsRenderUntilProducerStops(() => producer.IsCompleted(generation));
        }
        catch (Exception error)
        {
            renderFailure = error;
            _state = State.Error;
            CancelVblankExecution();
            throw;
        }
        finally
        {
            bool producerFailed = true;
            try
            {
                producer.Complete(generation);
                producerFailed = false;
            }
            catch (Exception executionFailure) when (renderFailure is not null)
            {
                throw new AggregateException(renderFailure, executionFailure);
            }
            finally
            {
                if (producerFailed || renderFailure is not null || _state == State.Error)
                {
                    _state = State.Error;
                    StopVblankProducer();
                }
            }
        }

        return true;
    }

    internal partial void VBlank()
    {
        DreamcastEvents.Broadcast(DreamcastEvent.VBlank);
        _runner.ExecuteTasks();
        if (!DreamcastOptions.VblankPacing.Value
            && unchecked(Sh4.GetClockCycles() - _startTime) <= DreamcastVideoSchedulingConstants.UnpacedVblankBudgetMilliseconds * (Sh4Machine.MainClock / 1000))
            return;
        if (Ggpo.Active())
            Ggpo.EndOfFrame();
        else if (!DreamcastOptions.ThreadedRendering.Value || DreamcastOptions.VblankPacing.Value)
            GetSh4Executor().Stop();
    }
}
```

#### `Dreamcast.State.Restore.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal partial void LoadState(DreamcastStateDeserializer reader)
    {
        if (TryRunOnExecutionOwner(() => LoadState(reader))) return;
        DrainVblankProducer();
        if (!Holly.GraphicsHasPreloadedCustomTextures())
        {
            Holly.GraphicsTerminateCustomTextures();
            Holly.GraphicsInitCustomTextures();
        }
        Sh4.FlushMmuTable();
#if !SH4_DYNAREC_NONE
        _recompiler!.ResetCompiledBlocks();
#endif
        Sh4.UnprotectWatchedMemory();
        Sh4.ResetMemoryWatch();

        DreamcastAudioOutput.Reset();
        DreamcastStateSerializer.Deserialize(reader);

        Sh4.SetMmuState();
        GetSh4Executor().ResetCache();
        DreamcastEvents.Broadcast(DreamcastEvent.LoadState);
    }
}
```

#### `Events/Services/Dreamcast.Events.cs`

```csharp
namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastEvents
{
    internal delegate void Callback(DreamcastEvent kind, nint argument);

    private static readonly DreamcastEvents Instance = new();
    private readonly List<(Callback Callback, nint Argument)>[] _callbacks = new List<(Callback, nint)>[(int)DreamcastEvent.Max + 1];

    private DreamcastEvents()
    {
        for (int i = 0; i < _callbacks.Length; i++)
            _callbacks[i] = [];
    }

    internal static void Listen(DreamcastEvent kind, Callback callback, nint argument = 0) =>
        Instance.Register(kind, callback, argument);

    internal static void Unlisten(DreamcastEvent kind, Callback callback, nint argument = 0) =>
        Instance.Unregister(kind, callback, argument);

    internal static void Broadcast(DreamcastEvent kind) => Instance.BroadcastInternal(kind);

    private Action<DreamcastEvent>? _machineReaction;

    internal static void BindMachine(Action<DreamcastEvent> reaction) => Instance._machineReaction = reaction;

    internal static void UnbindMachine(Action<DreamcastEvent> reaction)
    {
        if (Instance._machineReaction == reaction)
            Instance._machineReaction = null;
    }

    private void Register(DreamcastEvent kind, Callback callback, nint argument)
    {
        Unregister(kind, callback, argument);
        _callbacks[(int)kind].Add((callback, argument));
    }

    private void Unregister(DreamcastEvent kind, Callback callback, nint argument)
    {
        var callbacks = _callbacks[(int)kind];
        int index = callbacks.IndexOf((callback, argument));
        if (index >= 0)
            callbacks.RemoveAt(index);
    }

    private void BroadcastInternal(DreamcastEvent kind)
    {
        _machineReaction?.Invoke(kind);
        foreach ((Callback callback, nint argument) in _callbacks[(int)kind])
            callback(kind, argument);
    }
}
```

#### `Dreamcast.Hardware.Events.cs`

```csharp
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void BindHardwareEvents() => DreamcastEvents.BindMachine(HandleHardwareEvent);

    private void UnbindHardwareEvents() => DreamcastEvents.UnbindMachine(HandleHardwareEvent);

    private void HandleHardwareEvent(DreamcastEvent kind)
    {
        switch (kind)
        {
            case DreamcastEvent.Start:
                MapleMachine.NotifyStart();
                break;
            case DreamcastEvent.Terminate:
                MapleMachine.NotifyTerminate();
                DreamcastAudioOutput.Reset();
                break;
            case DreamcastEvent.LoadState:
                MapleMachine.NotifyLoadState();
                break;
        }
        Holly?.GraphicsBroadcast((PvrMachineEvent)kind);
    }
}
```

#### `Dreamcast.Emulator.cs`

```csharp
using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Naomi.Hardware.Serial;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Memory;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal NaomiSerialIds BoardSerialIds { get; } = new();
    internal HollyChip Holly { get; private set; } = null!;
    internal Sh4Machine Sh4 { get; } = new();
    internal AicaMachine AicaChip { get; } = new();
    private readonly DreamcastMemoryMap _memoryMap;
    private readonly DreamcastAudioClock _audioClock;

    private DreamcastEmulator()
    {
        _audioClock = new DreamcastAudioClock(Sh4, AicaChip);
        _memoryMap = new DreamcastMemoryMap(Sh4, BoardSerialIds, AicaChip);
    }

    private readonly GdRomMedia _gdRomMedia = new();
    internal static readonly DreamcastEmulator Instance = new();

    internal partial void Reset(bool hard)
    {
        if (TryRunOnExecutionOwner(() => Reset(hard))) return;
        DrainVblankProducer();
        if (hard)
        {
            DreamcastHost.EndNetworkHandshake?.Invoke();
            Sh4.UnprotectWatchedMemory();
            Sh4.ResetMemoryWatch();
        }
        Sh4.ResetScheduler(hard);
        Holly.GraphicsReset(hard);
        AicaChip.Reset(hard);
        if (hard)
        {
            DreamcastMapleVmu.ResetTone();
            GdRom.Media.ResetAudioSamples();
        }
        _audioClock.Reset(hard);
        GetSh4Executor().Reset(true);
        Sh4.ResetMemory(hard);
    }

    internal partial void Init()
    {
        if (_state is not (State.Uninitialized or State.Terminated))
        {
            Sh4Machine.Verify(_state == State.Init);
            return;
        }

        DreamcastConsoleState.ResetDma();
        Sh4.BindMemoryMap(_memoryMap);
        var hollyHost = new DreamcastHollyHost(Sh4, AicaChip, RequestReset);
        Holly = new HollyChip(hollyHost, MapleMachine.Bus);
        bool initialized = false;
        try
        {
            BindHardwareEvents();
            BindHardware(hollyHost);
            Sh4.ReserveAddressSpace();
            SetPlatform(Sh4PlatformSystem.Dreamcast);
            Hardware.GDROM.GdRom.Media = _gdRomMedia;
            Holly.AttachG1Device(Hardware.GDROM.GdRom.BusDevice);
            DreamcastDiscDrive.Init();
            Holly.GraphicsInit();
            AicaChip.Init();
            DreamcastMapleVmu.ResetTone();
            GdRom.Media.ResetAudioSamples();
            AicaChip.ReadExternalAudio = GdRom.Media.ReadAudioSample;
            _audioClock.Init();
            Sh4.InitializeMemory();
            Sh4.BindExternalClockSlots(() => new Sh4SchedulerSaveSlots(
                _audioClock.SampleSchedulerId, _audioClock.RtcSchedulerId,
                Holly.G1EventId, Holly.MapleEventId, Holly.G2EventId,
                Holly.GraphicsRenderEndEventId, Holly.GraphicsVblankEventId));
            DreamcastReios.Init();

#if !SH4_DYNAREC_NONE
            _recompiler = Sh4.CreateRecompiler();
            _recompiler.Initialize();
            if (DreamcastOptions.DynarecEnabled.Value)
                Trace.TraceInformation("Using Recompiler");
            else
#endif
                Trace.TraceInformation("Using Interpreter");
            _interpreter = Sh4.CreateInterpreter();
            _interpreter.Initialize();
            _state = State.Init;
            initialized = true;
        }
        finally
        {
            if (!initialized)
            {
                try { Holly.Dispose(); }
                finally { UnbindHardwareEvents(); }
            }
        }
    }

    internal static partial Sh4PlatformSystem GetGamePlatform(string filename)
    {
        if (DreamcastSettings.Naomi.Slave)
            return Sh4PlatformSystem.Naomi;
        if (filename.Length == 0)
            return Sh4PlatformSystem.Dreamcast;
        string extension = DreamcastHostStorage.GetFileExtension(filename);
        if (extension.Length == 0)
            return Sh4PlatformSystem.Dreamcast;
        if (extension is "zip" or "7z" or "bin" or "dat" or "lst")
            return DreamcastHost.RequireArcadeDevices().GetPlatform(filename);
        return Sh4PlatformSystem.Dreamcast;
    }

    internal partial void Term()
    {
        try
        {
            UnloadGame();
            if (_state == State.Init)
            {
                Sh4.TerminateDebugger();
                if (_interpreter is { } interpreter)
                {
                    try { interpreter.Terminate(); }
                    finally { _interpreter = null; }
                }
                if (_recompiler is { } recompiler)
                {
                    try { recompiler.Terminate(); }
                    finally { _recompiler = null; }
                }
                Holly.GraphicsTerminateCustomTextures();
                DreamcastReios.Term();
                try { _audioClock.Term(); }
                finally
                {
                    try { AicaChip.Term(); }
                    finally { AicaChip.ReadExternalAudio = null; }
                }
                Holly.GraphicsTerm();
                Sh4.TerminateMemory();
                DreamcastDiscDrive.Term();
                DreamcastHost.EndNetworkSession?.Invoke();
                _state = State.Terminated;
            }
        }
        finally
        {
            try
            {
                try { StopVblankProducer(); }
                finally
                {
                    try { StopContinuousProducer(); }
                    finally { _runner.Term(); }
                }
            }
            finally
            {
                try { _audioClock.Term(); }
                finally
                {
                    AicaChip.ReadExternalAudio = null;
                    try { Holly?.Dispose(); }
                    finally
                    {
                        try { Sh4.ReleaseAddressSpace(); }
                        finally { UnbindHardwareEvents(); }
                    }
                }
            }
        }
    }

    internal partial void RequestReset()
    {
        _resetRequested = true;
        if (DreamcastOptions.GGPOEnable.Value)
            DreamcastHost.EndNetworkHandshake?.Invoke();
        GetSh4Executor().Stop();
    }

}
```

#### Partial ajouté dans `Dreamcast.Network.cs`

```csharp
internal sealed partial class DreamcastEmulator
{
    internal partial void SetNetworkState(bool online)
    {
        if (TryRunOnExecutionOwner(() => SetNetworkState(online))) return;
        if (DreamcastSettings.Network.Online != online)
        {
            DreamcastSettings.Network.Online = online;
            Debug.WriteLine($"Network state {(online ? 1 : 0)}");
            ConfigureOnlineSession(online);
            DreamcastEvents.Broadcast(DreamcastEvent.Network);
        }
        DreamcastSettings.Input.FastForwardMode &= !online;
    }
}
```

Validation : revue statique et contrôle du diff uniquement ; compilation, comportement et performances non mesurés dans ce lot.
