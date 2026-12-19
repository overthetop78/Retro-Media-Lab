# VDP Sega — validation des corrections de rendu

Référence de code : `757c535b0`. Intervention A3 du document `Tests.Machines.Surcouts.Corrections.md` fourni par l’utilisateur. Les sous-points sont appliqués et mesurés séparément.

## A3.1 — Combinaison des plans

Fichier modifié : `src/RetroMediaLab.Chips/Video/Sega/VDP/Vdp.Rendering.cs`, méthode `merge`. Chaque appel prépare les spans du premier plan, du second plan, de la sortie et de la table. La boucle conserve l’index `(second[x] << 8) | first[x]` et l’ordre lecture/écriture. La constante `MergeLutEntries = 0x10000` est dans `Constants/Vdp.Rendering.Constants.cs`.

Les six tables, leurs règles de priorité et les appelants sont inchangés. Le remplacement fourni traite une largeur non positive comme une ligne vide. Aucun changement du filtre NTSC, du compositing 32X ou des notifications de sortie.

### Validation fonctionnelle

Fichier permanent : `tests/RetroMediaLab.Chips.Tests/SegaEmu/VdpOutputTests.cs`.

- Pour chacune des six tables, comparaison aux entrées LUT indexées directement, sur les 65 536 couples possibles d’indices. La boucle de référence du test n’utilise ni `merge` ni `ArrayPointer`.
- Sortie séparée puis sortie aliasée avec le second plan ; offsets non nuls et sentinelles autour de la plage de sortie.
- Largeurs matérielles 256, 320 et 336 pixels, avec et sans alias.
- Largeurs 0 et −1 : destination conservée.
- Tests existants de couleurs, LCD, bordures, lignes entrelacées et ordre des notifications, pour les sorties 8/15/16/32 bits.

Résultats après modification : **20/20 en Debug et 20/20 en Release**, sans tests ignorés. Le fichier est compilé isolément ; le projet global Chips.Tests contient des références SH-2 obsolètes hors périmètre.

### Protocole intrinsèque

Appel de la vraie méthode privée, liée une seule fois à un delegate avant le chronométrage. Largeurs 256/320/336, sortie distincte puis aliasée. Chauffe de 1 000 lignes par scénario, cinq échantillons de 5 000 lignes par passage, ordre A/B/B/A. Les deux passages d’une version donnent dix échantillons par scénario. Le contenu initial de la sortie est rétabli avant chaque échantillon.

A utilise la DLL Chips courante immédiatement avant A3.1 ; B utilise celle recompilée après le remplacement. Les autres modifications du worktree sont communes aux deux versions. Le SHA-256 de la DLL réellement chargée et de la sortie finale est enregistré pour chaque passage. Tiered compilation et ReadyToRun sont désactivés dans les seuls processus de mesure. Le benchmark relève les ns/ligne et les allocations de la boucle. Aucun gain FPS n’est encore établi.

### Mesure A3.1 — Debug

SHA-256 A : `B945DAFE641941B480CE1DB74CDC76821B9892254EA977AC7DB4210AB6154CF3`. SHA-256 B : `D6543CF70A58C26C15B6CF48CD75F83A10B7F29547CFD28CB089AE5CFB9E2ECF`.

| Largeur | Alias sortie/second plan | Avant médiane ns/ligne | Après médiane ns/ligne | Écart | Avant min–max ns | Après min–max ns | Octets après |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 256 | False | 24283,500 | 1384,020 | -94,30 % | 22532,020–26972,680 | 1335,520–1617,480 | 0 |
| 256 | True | 25151,270 | 1364,410 | -94,58 % | 22604,580–26177,180 | 1339,460–1646,460 | 0 |
| 320 | False | 30470,240 | 1702,060 | -94,41 % | 28666,900–31832,200 | 1655,260–1759,000 | 0 |
| 320 | True | 30877,710 | 1683,960 | -94,55 % | 28519,760–32472,140 | 1656,820–1741,120 | 0 |
| 336 | False | 31959,290 | 1794,310 | -94,39 % | 29661,440–33311,860 | 1733,460–1846,940 | 0 |
| 336 | True | 31941,730 | 1808,740 | -94,34 % | 29631,840–33725,660 | 1734,880–2064,140 | 0 |

### Mesure A3.1 — Release

SHA-256 A : `65C3FAEB6C4476D53AC72A3EEF212343463CAA269D2579245E7FD276F664D128`. SHA-256 B : `CB9D486436C57542934CAC2839486D95061762ED55A21A572D713702C171CFFC`.

| Largeur | Alias sortie/second plan | Avant médiane ns/ligne | Après médiane ns/ligne | Écart | Avant min–max ns | Après min–max ns | Octets après |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 256 | False | 1332,760 | 127,600 | -90,43 % | 1309,280–1517,740 | 124,940–129,900 | 0 |
| 256 | True | 1336,980 | 133,910 | -89,98 % | 1301,500–1500,740 | 131,780–148,320 | 0 |
| 320 | False | 1660,670 | 156,600 | -90,57 % | 1626,440–1848,600 | 154,180–201,800 | 0 |
| 320 | True | 1651,670 | 163,720 | -90,09 % | 1628,180–1680,760 | 162,160–167,760 | 0 |
| 336 | False | 1738,980 | 163,450 | -90,60 % | 1707,660–1895,620 | 161,940–164,680 | 0 |
| 336 | True | 1748,250 | 172,380 | -90,14 % | 1715,080–2131,900 | 169,220–232,400 | 0 |

Les sorties finales sont identiques dans les quatre passages de chaque scénario. Les allocations mesurées après modification valent zéro sur les 50 000 lignes par scénario. Le remplacement A3.1 est conservé pour son bénéfice intrinsèque constaté en Debug et Release ; les FPS en jeu restent à mesurer. Le projet ciblé VDP est réutilisé pour le sous-point A3.2 puis sera supprimé avec ses seuls instruments temporaires.

### Empreintes des sorties communes aux versions A et B

| Configuration | Largeur | Alias | SHA-256 |
| --- | ---: | --- | --- |
| Debug | 256 | False | `E932DAAD2A659F4E17B722855318E53BD08E073E10F9EC945ADE6DE5E96498B5` |
| Debug | 256 | True | `E932DAAD2A659F4E17B722855318E53BD08E073E10F9EC945ADE6DE5E96498B5` |
| Debug | 320 | False | `803FD767C5C1A11165DEBA98C15620D7BA6EC3C1E9811CE13DD3F6A8A8EB2849` |
| Debug | 320 | True | `803FD767C5C1A11165DEBA98C15620D7BA6EC3C1E9811CE13DD3F6A8A8EB2849` |
| Debug | 336 | False | `1ADBC755098CFE3BDFCE3D646E01108FCC917B4953022DD7225F5BB20E106D52` |
| Debug | 336 | True | `1ADBC755098CFE3BDFCE3D646E01108FCC917B4953022DD7225F5BB20E106D52` |
| Release | 256 | False | `E932DAAD2A659F4E17B722855318E53BD08E073E10F9EC945ADE6DE5E96498B5` |
| Release | 256 | True | `E932DAAD2A659F4E17B722855318E53BD08E073E10F9EC945ADE6DE5E96498B5` |
| Release | 320 | False | `803FD767C5C1A11165DEBA98C15620D7BA6EC3C1E9811CE13DD3F6A8A8EB2849` |
| Release | 320 | True | `803FD767C5C1A11165DEBA98C15620D7BA6EC3C1E9811CE13DD3F6A8A8EB2849` |
| Release | 336 | False | `1ADBC755098CFE3BDFCE3D646E01108FCC917B4953022DD7225F5BB20E106D52` |
| Release | 336 | True | `1ADBC755098CFE3BDFCE3D646E01108FCC917B4953022DD7225F5BB20E106D52` |

## A3.2 — Conversion de sortie 32 bits

`remap_line_32` utilise désormais un span de la ligne source et une vue `Span<uint>` limitée à la ligne de sortie. Les six constantes `Remap*` du remplacement fourni sont regroupées dans `Constants/Vdp.Rendering.Constants.cs`. Les calculs de ligne, de parité entrelacée, de palette, d’alpha et de décroissance LCD conservent leurs valeurs ; les autres profondeurs et le chemin NTSC sont inchangés.

### Validation fonctionnelle

Le fichier permanent `VdpOutputTests.cs` comporte désormais **28 cas réussis en Debug et 28 en Release**. Les huit nouveaux cas couvrent toutes les entrées de palette, des pixels précédents variés, les niveaux LCD 0/128/255, les deux parités entrelacées, les lignes négatives et le retour à la première ligne après modulo. Le pitch de 4 096 octets dépasse la largeur active ; le test compare l’intégralité du framebuffer, y compris les zones non modifiées. L’oracle LCD calcule séparément chaque canal avec une différence positive bornée.

Ces huit nouveaux cas réussissent également sur la DLL antérieure à A3.2 en Debug : leur résultat attendu n’a pas été ajusté au nouveau code. Les tests existants de notification et de sortie 8/15/16/32 bits restent inclus dans les 28 cas.

### Protocole intrinsèque

Réutilisation du projet ciblé VDP. Appels réels à `remap_line_32`, delegate lié hors chronométrage. Largeurs utiles 256 pixels sans bordure et 320 pixels avec deux bordures de 8 pixels ; LCD 0/128/255. Chauffe de 1 000 lignes par scénario, cinq échantillons de 5 000 lignes par passage, ordre A/B/B/A. La source et la palette restent constantes pendant chaque scénario ; le framebuffer initial est rétabli avant chaque échantillon. La mesure LCD décrit donc une ligne répétée qui converge, et non toute la diversité des transitions d’un jeu.

A est la version contenant A3.1 et l’ancien remappage ; B ajoute seulement A3.2. Les empreintes de DLL et des sorties sont relevées. Tiered compilation et ReadyToRun restent désactivés dans les seuls processus du benchmark. Aucun gain FPS n’est déduit de ces mesures intrinsèques.

### Mesure A3.2 — Debug

SHA-256 A : `D6543CF70A58C26C15B6CF48CD75F83A10B7F29547CFD28CB089AE5CFB9E2ECF`. SHA-256 B : `9348F7CCC7DB9F5299344431DC9EBA36112C743F20BF74F92AD4C5E34A93A157`.

| Largeur utile | LCD | Avant médiane ns/ligne | Après médiane ns/ligne | Écart | Avant min–max ns | Après min–max ns | Octets après |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 256 | 0 | 14302,880 | 813,840 | -94,31 % | 12386,140–16777,220 | 812,840–1148,440 | 0 |
| 256 | 128 | 20023,210 | 2700,070 | -86,52 % | 18332,000–21633,940 | 2665,220–2978,600 | 0 |
| 256 | 255 | 19696,810 | 2723,930 | -86,17 % | 18066,600–21420,700 | 2686,760–2916,500 | 0 |
| 320 | 0 | 19035,340 | 1112,270 | -94,16 % | 16238,900–21376,740 | 1060,320–1346,180 | 0 |
| 320 | 128 | 26549,070 | 3675,070 | -86,16 % | 23899,180–27655,200 | 3528,540–3949,300 | 0 |
| 320 | 255 | 25936,960 | 3544,820 | -86,33 % | 23904,340–27773,780 | 3525,200–3657,700 | 0 |

### Mesure A3.2 — Release

SHA-256 A : `CB9D486436C57542934CAC2839486D95061762ED55A21A572D713702C171CFFC`. SHA-256 B : `0E080E6B75D3437DB3007B610FEBB0A4CE88BAA19BB66E8BC1DD96466A67A841`.

| Largeur utile | LCD | Avant médiane ns/ligne | Après médiane ns/ligne | Écart | Avant min–max ns | Après min–max ns | Octets après |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 256 | 0 | 366,430 | 119,700 | -67,33 % | 338,080–437,940 | 119,380–188,580 | 0 |
| 256 | 128 | 730,000 | 450,930 | -38,23 % | 725,880–819,880 | 449,860–519,240 | 0 |
| 256 | 255 | 733,770 | 456,460 | -37,79 % | 727,620–830,320 | 452,120–482,780 | 0 |
| 320 | 0 | 504,340 | 154,950 | -69,28 % | 441,820–634,340 | 154,020–175,600 | 0 |
| 320 | 128 | 976,810 | 588,630 | -39,74 % | 951,520–1022,300 | 588,220–655,680 | 0 |
| 320 | 255 | 979,620 | 593,530 | -39,41 % | 952,920–1216,860 | 590,480–1094,620 | 0 |

### Empreintes du remappage communes aux versions A et B

| Configuration | Largeur utile | LCD | SHA-256 du framebuffer |
| --- | ---: | ---: | --- |
| Debug | 256 | 0 | `A78D50F6737D24E62A3BCEF7D84A31543EB96EE1352C283952032EBE81C6238A` |
| Debug | 256 | 128 | `A78D50F6737D24E62A3BCEF7D84A31543EB96EE1352C283952032EBE81C6238A` |
| Debug | 256 | 255 | `A78D50F6737D24E62A3BCEF7D84A31543EB96EE1352C283952032EBE81C6238A` |
| Debug | 320 | 0 | `EF5DA961F9C02A0A170B8D2BC2709F7F168D0A5C8D688C031200057DB321E1A4` |
| Debug | 320 | 128 | `EF5DA961F9C02A0A170B8D2BC2709F7F168D0A5C8D688C031200057DB321E1A4` |
| Debug | 320 | 255 | `EF5DA961F9C02A0A170B8D2BC2709F7F168D0A5C8D688C031200057DB321E1A4` |
| Release | 256 | 0 | `A78D50F6737D24E62A3BCEF7D84A31543EB96EE1352C283952032EBE81C6238A` |
| Release | 256 | 128 | `A78D50F6737D24E62A3BCEF7D84A31543EB96EE1352C283952032EBE81C6238A` |
| Release | 256 | 255 | `A78D50F6737D24E62A3BCEF7D84A31543EB96EE1352C283952032EBE81C6238A` |
| Release | 320 | 0 | `EF5DA961F9C02A0A170B8D2BC2709F7F168D0A5C8D688C031200057DB321E1A4` |
| Release | 320 | 128 | `EF5DA961F9C02A0A170B8D2BC2709F7F168D0A5C8D688C031200057DB321E1A4` |
| Release | 320 | 255 | `EF5DA961F9C02A0A170B8D2BC2709F7F168D0A5C8D688C031200057DB321E1A4` |

Les sorties finales sont identiques dans les quatre passages de chaque scénario. Les allocations mesurées après modification valent zéro sur les 50 000 lignes par scénario. Le remplacement A3.2 est conservé pour son bénéfice intrinsèque constaté sur cette charge en Debug et Release. Les FPS des jeux et le compositing 32X restent à vérifier avec les bancs de machines existants ; les références historiques ne sont pas remplacées par ces mesures locales.

### Code remplacé A3.1

```csharp
    private void merge(ArrayPointer<byte> srca, ArrayPointer<byte> srcb, ArrayPointer<byte> dst, ArrayPointer<byte> table, int width)
    {
        unchecked
        {
            do {
            (dst++)[0] = table[(int)(((unchecked((int)((srcb++)[0])) << 8) | unchecked((int)((srca++)[0]))))];
            } while (((--width) != 0));
        }
    }
```

### Code appliqué A3.1

```csharp
    private void merge(ArrayPointer<byte> srca, ArrayPointer<byte> srcb,
        ArrayPointer<byte> dst, ArrayPointer<byte> table, int width)
    {
        if (width <= 0) return;
        ReadOnlySpan<byte> a = srca.Bytes(width);
        ReadOnlySpan<byte> b = srcb.Bytes(width);
        Span<byte> output = dst.Bytes(width);
        ReadOnlySpan<byte> lookup = table.Bytes(MergeLutEntries);

        for (int x = 0; x < width; x++)
            output[x] = lookup[(b[x] << 8) | a[x]];
    }
```

### Code remplacé A3.2

```csharp
    private void remap_line_32(int line)
    {
        unchecked
        {
            int width = (bitmap.viewport.w + (2 * bitmap.viewport.x));
            ArrayPointer<byte> src = (new ArrayPointer<byte>(linebuf, (int)(0) * 512) + (int)((32 - bitmap.viewport.x)));
            line = ((line + bitmap.viewport.y) % unchecked((int)(lines_per_frame)));
            if ((line < 0)) return;
            if (((interlaced != 0) && (config.render != 0))) {
            line = ((line * 2) + unchecked((int)(odd_frame)));
            }
            {
            ArrayPointer<uint> dst = new ArrayPointer<byte>(bitmap.data, (int)((line * bitmap.pitch))).Cast<uint>();
            if ((config.lcd != 0)) {
            do {
            {
            uint pixel_out = pixel[(int)((src++)[0])];
            uint pixel_old = dst[0];
            byte r = unchecked((byte)(((pixel_out & unchecked((uint)(16711680))) >> 16)));
            byte g = unchecked((byte)(((pixel_out & unchecked((uint)(65280))) >> 8)));
            byte b = unchecked((byte)(((pixel_out & unchecked((uint)(255))) >> 0)));
            int r_decay = unchecked((int)((((pixel_old & unchecked((uint)(16711680))) >> 16) - unchecked((uint)(r)))));
            int g_decay = unchecked((int)((((pixel_old & unchecked((uint)(65280))) >> 8) - unchecked((uint)(g)))));
            int b_decay = unchecked((int)((((pixel_old & unchecked((uint)(255))) >> 0) - unchecked((uint)(b)))));
            if ((r_decay > 0)) r += unchecked((byte)(((config.lcd * r_decay) >> 8)));
            if ((g_decay > 0)) g += unchecked((byte)(((config.lcd * g_decay) >> 8)));
            if ((b_decay > 0)) b += unchecked((byte)(((config.lcd * b_decay) >> 8)));
            (dst++)[0] = unchecked((uint)(((((255 << 24) | (unchecked((int)(r)) << 16)) | (unchecked((int)(g)) << 8)) | unchecked((int)(b)))));
            }
            ;
            } while (((--width) != 0));
            } else {
            do {
            (dst++)[0] = pixel[(int)((src++)[0])];
            } while (((--width) != 0));
            }
            }
        }
    }
```

### Code appliqué A3.2

```csharp
    private void remap_line_32(int line)
    {
        unchecked
        {
            int width = bitmap.viewport.w + 2 * bitmap.viewport.x;
            line = (line + bitmap.viewport.y) % (int)lines_per_frame;
            if (line < 0 || width <= 0) return;
            if (interlaced != 0 && config.render != 0)
                line = line * 2 + (int)odd_frame;

            ReadOnlySpan<byte> source = linebuf.AsSpan(
                RemapLineOrigin - bitmap.viewport.x, width);
            Span<uint> output = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(
                bitmap.data.AsSpan(line * bitmap.pitch, checked(width * sizeof(uint))));
            var lcd = config.lcd;
            if (lcd == 0)
            {
                for (int x = 0; x < width; x++)
                    output[x] = pixel[source[x]];
                return;
            }

            for (int x = 0; x < width; x++)
            {
                uint value = pixel[source[x]];
                uint previous = output[x];
                byte red = (byte)((value >> RemapRedShift) & RemapChannelMask);
                byte green = (byte)((value >> RemapGreenShift) & RemapChannelMask);
                byte blue = (byte)(value & RemapChannelMask);
                int redDecay = (int)((previous >> RemapRedShift) & RemapChannelMask) - red;
                int greenDecay = (int)((previous >> RemapGreenShift) & RemapChannelMask) - green;
                int blueDecay = (int)(previous & RemapChannelMask) - blue;
                if (redDecay > 0) red += (byte)((lcd * redDecay) >> RemapDecayShift);
                if (greenDecay > 0) green += (byte)((lcd * greenDecay) >> RemapDecayShift);
                if (blueDecay > 0) blue += (byte)((lcd * blueDecay) >> RemapDecayShift);
                output[x] = RemapAlphaMask | ((uint)red << RemapRedShift) |
                    ((uint)green << RemapGreenShift) | blue;
            }
        }
    }
```

### Constantes du rendu ajoutées

Fichier : `Constants/Vdp.Rendering.Constants.cs`.

```csharp
namespace RetroMediaLab.Chips.Video.Sega.VDP;

public sealed partial class Vdp
{
    private const int MergeLutEntries = 0x10000;

    private const int RemapLineOrigin = 32;
    private const int RemapRedShift = 16;
    private const int RemapGreenShift = 8;
    private const int RemapDecayShift = 8;
    private const uint RemapChannelMask = 0xff;
    private const uint RemapAlphaMask = 0xff000000;
}
```
