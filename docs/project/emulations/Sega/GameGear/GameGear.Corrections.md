# Sega Game Gear - constats et pistes

## Reference reutilisee

Lemmings (World), cartouche originale `G:/Retro/Consoles/SEGA/Game Gear/Lemmings (World).gg`. Configuration GameGear et contexte `References/Input.GameGear.Lemmings.Reference.json` et `.state` deja verifies en jeu : Just Dig, creuseur attribue, stock passe de 10 a 9, terrain effectivement creuse. Profil regional de la reference conserve ; la cadence video nominale sera relevee du coeur. BIOS original `GameGear BIOS (E-U).rom` lu directement dans AppData par FirmwarePaths ; SHA-256 attendu `8C8A21335038285CFA03DC076100C1F0BFADF3E4FF70796F11F3DFAAAB60EEE2` verifie avant initialisation. Aucune copie de BIOS dans le banc.

Le banc propre restaure le contexte historique, exige une recapture identique octet pour octet et publie une trame commune en interpreteur avant selection du mode Z80 ; chauffe 10 s puis mesure 30 s. Sequence video est incrementee apres execution complete de la trame VDP, frameskip desactive. Les anciennes captures et mesures de tests d'entree restent conservees ; leur protocole differe. Aucune modification de production.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 310,643 | 37,518 |
| DebugOptimized | 4973,338 | 251,905 |
| Release | 5004,113 | 251,724 |

## Preparation validee

Le build Windows x64 compile, le BIOS original correspond a l'empreinte attendue, LoadState accepte la reference historique et SaveState reproduit exactement ses octets. La capture actuelle confirme Lemmings Just Dig et le terrain creuse. Le contexte original reste inchange ; une seule trame commune est executee en interpreteur pour publier l'image initiale avant la selection du moteur de mesure. Le probleme d'espace disque de preparation est consigne dans le suivi general, sans correction du code emule.

## Profil historique a corriger avant validation finale

Les premieres mesures rapportent NominalFrameRate = 49,7014591857706 Hz. Le JSON historique impose `segaemu_region_detect=pal`. `Media/Loading/LoadRom.Region.cs`, GetRegion, applique cette selection a region_code, puis vdp_pal et system_clock, sans exception Game Gear. Le banc doit utiliser un profil adapte a la Game Gear standard plutot que reconduire ce choix de test historique. [Discussion technique SMS Power](https://www.smspower.org/forums/8474-RasterizationTiming) : la Game Gear standard n'a pas de variante PAL ; [table de cadences](https://emulation.gametechwiki.com/index.php/Resolution) : environ 59,922751 Hz. Le code de reference Mednafen local `src/sms/system.cpp` initialise son affichage NTSC.

Les premiers chiffres seront conserves ci-dessous comme diagnostic du profil historique et ne seront pas les references finales de la Game Gear standard. Correction limitee aux options du banc, sans changement du registre VDP, du BIOS ni d'un algorithme de production :

Avant :
```csharp
var options = new Dictionary<string, string>(settings.Options ?? new Dictionary<string, string>()) { ["segaemu_frameskip"] = "disabled" };
```
Apres :
```csharp
var options = new Dictionary<string, string>(settings.Options ?? new Dictionary<string, string>())
{
    ["segaemu_frameskip"] = "disabled",
    ["segaemu_region_detect"] = "ntsc-u"
};
```

La recapture exacte, le rendu et la cadence seront verifies avant remplacement des valeurs. Le fait que la configuration generale permette de forcer 50 Hz sur Game Gear reste une piste pour l'audit de ses options, sans correction speculative de production dans cette campagne.

### Mesures diagnostiques du profil historique 49,701459 Hz

| Configuration | Interprete FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 291.252 | 31.812 |
| DebugOptimized | 4412.399 | 207.661 |
| Release | 4569.565 | 223.569 |

Valeurs historiques conservees ; elles ne sont pas comparees comme un gain au profil nominal corrige, car les horloges et le nombre de lignes changent.

## Reprise nominale et contexte historique

La premiere tentative avec le profil ntsc-u est refusee par la recapture exacte du contexte historique. Le controle n'est pas retire. Sega.Board.State.LoadState preserve explicitement la version materielle courante de IoRegisters[0] apres lecture des registres sauvegardes ; une difference de configuration regionale peut donc rendre un ancien contexte non identique. Un diagnostic des offsets sera releve, sans patch du fichier. La scene nominale sera preparee par demarrage normal et entrees du jeu, puis CaptureState/SaveState actuel.

Ajout au banc avant le chargement de l'ancien contexte, pour la preparation explicite :
```csharp
if (configuration == "PrepareBoot")
{
    for (int frame = 0; frame < 600; frame++) Frame(core);
    Capture(core.LatestVideoFrame!, "GameGear.Lemmings.Boot");
    Console.WriteLine($"Cold boot nominal {core.FramesPerSecond:F9} Hz.");
    return 0;
}
```

## Diagnostic regional etabli et contexte nominal

La comparaison integrale donne exactement deux differences sur 324446 octets : offset 0x2011 E0->C0 et offset 0x4F2D3 E0->C0. Ce sont les identifications regionales conservees par l'API du coeur, pas une alteration du jeu. Le demarrage normal en ntsc-u confirme 59,922743404 Hz.

Il est donc inutile de rejouer les commandes pour retrouver cette scene : le banc enregistre la recapture de l'API dans un nouveau contexte complet, uniquement si les differences sont exactement ces deux octets attendus, puis recharge ce nouveau contexte et exige a nouveau l'identite integrale. L'original et son JSON restent inchanges. Aucun patch de RAM, de BIOS ou du fichier source, aucune modification de l'algorithme de sauvegarde. Le rejeu clavier precedemment prevu est remplace par cette reprise controlee du mecanisme existant.

Avant :
```csharp
            byte[] state = File.ReadAllBytes(Reference + ".state");
            if (Hash(state) != reference.RootElement.GetProperty("StateSha256").GetString()) throw new InvalidDataException("Reference hash differs.");
            core.LoadState(state);
            byte[] restored = core.SaveState();
```
Apres :
```csharp
            string nominalState = Root + "/States/GameGear.Lemmings.Nominal.state";
            string nominalManifest = Root + "/States/GameGear.Lemmings.Nominal.json";
            bool prepareRegion = configuration == "PrepareRegion";
            byte[] state = File.ReadAllBytes(prepareRegion ? Reference + ".state" : nominalState);
            string expectedState;
            if (prepareRegion) expectedState = reference.RootElement.GetProperty("StateSha256").GetString()!;
            else
            {
                using var manifest = JsonDocument.Parse(File.ReadAllText(nominalManifest));
                expectedState = manifest.RootElement.GetProperty("StateSha256").GetString()!;
            }
            if (Hash(state) != expectedState) throw new InvalidDataException("Reference hash differs.");
            core.LoadState(state);
            byte[] restored = core.SaveState();
            if (prepareRegion)
            {
                int[] differences = Enumerable.Range(0, state.Length).Where(i => state[i] != restored[i]).ToArray();
                if (state.Length != restored.Length || !differences.SequenceEqual(new[] { 0x2011, 0x4F2D3 })
                    || differences.Any(i => state[i] != 0xE0 || restored[i] != 0xC0))
                    throw new InvalidDataException("Unexpected change outside regional hardware identification.");
                Directory.CreateDirectory(Root + "/States");
                File.WriteAllBytes(nominalState, restored);
                File.WriteAllText(nominalManifest, JsonSerializer.Serialize(new
                {
                    Region = "ntsc-u", SourceStateSha256 = Hash(state), StateSha256 = Hash(restored),
                    RegionIdentificationOffsets = differences, NominalFrameRate = core.FramesPerSecond
                }, new JsonSerializerOptions { WriteIndented = true }));
                state = restored;
                core.LoadState(state);
                restored = core.SaveState();
            }
```

Le contexte nominal cree par SaveState a pour SHA-256 `CF6574CC7447008C4AC9F9C4F58E340F478BC7D88DF80E74D672BD46F62A6CF1`. Son manifeste conserve l'empreinte source et les deux offsets regionaux. Sa recapture integrale est identique apres rechargement ; la capture retrouve Just Dig et la cadence nominale est 59,922743404 Hz. Les six mesures suivantes remplacent les references du profil PAL diagnostique. Aucune modification du coeur.

## Controle final du profil nominal et pistes

Les six valeurs finales correspondent a 59,922743404 Hz, au meme contexte nominal et au meme BIOS original. Recapture exacte, empreintes des DLL conservees concordantes, durees d'au moins 30 s et images terminees positives. CPU/video initiaux communs `33BFD872488C2D1E808AB08E6ADDA68C91E3BE12F7B8A72015BEE8770036D4B2` / `625EE5BE4BFA637ADDA5F609ACB238C6AE8966AFB97DD3E9114586789ACDDBFA`. Zero entree native en interpreteur ; 16 023 719 / 107 518 173 / 107 398 550 en dynarec Debug / DebugOptimized / Release. Aucune erreur a la mesure ou a la liberation. Le contexte source reste conserve.

Le dynarec reste nettement plus lent dans les trois configurations. Release : 107 398 550 entrees pour 7 552 images, environ 14 200 entrees/image. Pistes a profiler : granularite des blocs, retours dispatcher, synchronisations et acces bus. Le compteur ne mesure pas un nombre d'instructions ni de callbacks. L'option permettant un profil 50 Hz sur Game Gear doit aussi etre examinee dans un chantier de configuration ; seul le banc est corrige ici. Aucun cout causal isole et aucune optimisation speculative appliquee.

Limites : charge hote non maitrisee ; chauffe et mesure en temps reel avancent des nombres differents d'images emulees selon le mode. Le jeu peut atteindre des phases differentes. L'identite du point de depart ne prouve pas une charge invitee identique sur toute la duree ; ces FPS ne constituent pas une mesure intrinseque du Z80 ni une preuve de regression d'un commit. Les valeurs du profil PAL diagnostique restent distinctes et ne sont pas utilisees comme comparaison de gain.
