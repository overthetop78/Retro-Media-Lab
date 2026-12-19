# Acorn System 3 — constats et pistes

## Logiciel et montage

Profil Standard6502 1 MHz, RAM CPU 1 Kio et cartes RAM 2000–3FFF/C000–DFFF, DOS System 3, VDU40 SAA5050 et 8271. Disque original local System 3 Utilities, ouvert via MediaEngine en lecture seule. SPACEIN est un programme en syntaxe Atom BASIC ; le même disque contient ATBASIC à charger en C000 avant le jeu. Aucun octet du logiciel n'est injecté en RAM.

## Saisie du banc

Le DOS et ATBASIC démarrent, mais la capture montre `LOADSPACEIN` : espaces et guillemets ont disparu. Le helper BBC utilisait F24 pour les caractères non alphabétiques ; le clavier System ne possède pas cette source dans sa table ASCII. Son contrat HostCharacters accepte une source imprimable reconnue. Le banc emploie donc Space pour ces caractères et transmet leur caractère exact par HostCharacters, avec relâchement entre chaque saisie. Aucune modification du clavier de production.

Fichier : `artifacts/Tests_Machines/Acorn/Acorn System 3/Benchmarks/Acorn.System3.Fps.Reference.cs`.

### Code remplacé
```csharp
var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
    ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.F24;
```

### Nouveau code
```csharp
var key = character == '\r' ? EmulationKey.Return : char.IsAsciiLetter(character)
    ? Enum.Parse<EmulationKey>(char.ToUpperInvariant(character).ToString()) : EmulationKey.Space;
```

## Qualificateur du jeu

Le huitième octet `x` est un qualificateur System DOS, pas un répertoire BBC. Le premier essai `LOAD "SPACEIN"` cherchait le qualificateur espace et renvoyait File?. L'essai `LOAD "x.SPACEIN"` était incorrect : le nom dépasse la limite de sept caractères et renvoie Name?. Il est retiré.

Le [manuel DOS original, page 5](https://www.theoddys.com/acorn/acorn_system_software/disk_operating_system_%28dos%29/Acorn%20System%20DOS%20Technical%20Manual%20Issue%201%201-9-1980%20%5B7%5D.pdf#page=6) décrit USEY : le prochain accès utilise le qualificateur Y, sans espace après USE. Le [descriptif du catalogue](https://www.theoddys.com/acorn/acorn_system_filing_systems/disk_filing_system/acorn_system_disk_filing_system.html) confirme l'absence de répertoires. Le banc transmet donc `*USEx` avant LOAD.

### Code remplacé
```csharp
Type(machine, "LOAD \"x.SPACEIN\"\r"); Frames(machine, 300);
```

### Nouveau code
```csharp
Type(machine, "*USEx\rLOAD \"SPACEIN\"\r"); Frames(machine, 300);
```

## Scène validée et mesures

`*USEx` puis LOAD fonctionne : la capture montre le canon et les rangées d'aliens en jeu. Le disque et les ROM restent inchangés. Aucune correction de production n'a été nécessaire pour ce lancement. Le contexte machine System n'est pas exposé ; la même recette de démarrage est rejouée avant chaque passage.

Chauffe 10 s puis mesure 30 s, différence du compteur CRTC. Base Git 36107b1f9 + worktree, charge hôte non isolée ; empreintes ROM, disque, CPU et vidéo initiale dans chaque JSON.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Debug | 82,738 | 12,873 |
| DebugOptimized | 697,430 | 76,290 |
| Release | 704,117 | 70,538 |

## Contrôle final et pistes

Six passages terminés sur le profil 6502. Les empreintes initiales CPU et vidéo concordent, ainsi que le disque et les ROM. Zéro entrée native en interpréteur ; Debug dynarec : 7736134 entrées, DebugOptimized : 45767784, Release : 42332890. Les DLL correspondent aux empreintes publiées ; builds et captures conservés.

La lenteur du dynarec reste nette. Dans ce montage, RunFrame appelle Step dans sa boucle CPU ; pistes : granularité des retours natifs, synchronisations et callbacks du 6502, puis pression sur les blocs. Les compteurs ne suffisent pas à isoler chacun de ces coûts. Aucune nouvelle optimisation appliquée pendant cette campagne. Le profil 6809 optionnel n'est pas le scénario mesuré. Ces passages ne constituent pas une validation exhaustive du jeu ou du PCM.
