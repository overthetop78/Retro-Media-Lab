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
