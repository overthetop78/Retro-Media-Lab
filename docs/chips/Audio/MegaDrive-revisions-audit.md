# **Mega Drive — vérification des révisions et benchmarks**

J'ai vérifié `ModelConstants.cs`, `ConfigurationContracts.cs`, `ManagedCore.Options.cs` et `SystemConfiguration.cs` dans RML.

**Actuellement, 18 révisions sont proposées, mais leurs différences matérielles ne sont que partiellement émulées.** Le choix de révision agit sur la FM, le TMSS et le port d'extension. Il ne sélectionne pas encore de variante spécifique du VDP, du PSG, des CPU ou du contrôleur de bus.

## **1. Révisions actuellement implémentées**

Voici exactement ce que RML configure aujourd'hui :

| Modèle | Révision   | FM     | TMSS | Port d'extension |
| ------ | ---------- | ------ | ---- | ---------------- |
| MD1    | VA0        | YM2612 | Non  | Oui              |
| MD1    | VA1        | YM2612 | Non  | Oui              |
| MD1    | VA2        | YM2612 | Non  | Oui              |
| MD1    | VA3        | YM2612 | Non  | Oui              |
| MD1    | VA4        | YM2612 | Non  | Oui              |
| MD1    | VA5        | YM2612 | Non  | Oui              |
| MD1    | VA5 (TMSS) | YM2612 | Oui  | Oui              |
| MD1    | VA6        | YM2612 | Oui  | Oui              |
| MD1    | VA6.5      | YM2612 | Oui  | Non              |
| MD1    | VA6.8      | YM2612 | Oui  | Non              |
| MD1    | VA7        | YM3438 | Oui  | Non              |
| MD2    | VA0        | YM3438 | Oui  | Non              |
| MD2    | VA1        | YM3438 | Oui  | Non              |
| MD2    | VA1.8      | YM3438 | Oui  | Non              |
| MD2    | VA2        | YM2612 | Oui  | Non              |
| MD2    | VA2.3      | YM2612 | Oui  | Non              |
| MD2    | VA3        | YM3438 | Oui  | Non              |
| MD2    | VA4        | YM3438 | Oui  | Non              |

Attention : ce tableau représente **le comportement du code actuel**, pas une validation historique de chaque révision physique.

## **2. Puces physiques différentes selon les révisions**

### **Mega Drive I**

| Révision   | VDP et PSG | FM             | Contrôleur I/O / bus            |
| ---------- | ---------- | -------------- | ------------------------------- |
| VA0        | 315-5313   | YM2612         | Circuits séparés                |
| VA1        | 315-5313   | YM2612         | Circuits séparés                |
| VA2        | 315-5313   | YM2612         | Circuits séparés                |
| VA3        | 315-5313   | YM2612         | Circuits séparés                |
| VA4        | 315-5313/A | YM2612         | Circuits séparés                |
| VA5        | 315-5313/A | YM2612         | 315-5402                        |
| VA5 (TMSS) | 315-5313/A | YM2612         | Variante avec TMSS à identifier |
| VA6        | 315-5313/A | YM2612         | 315-5433                        |
| VA6.5      | 315-5313/A | YM2612         | 315-5433                        |
| VA6.8      | 315-5313/A | YM2612         | 315-5433                        |
| VA7        | FC1004     | YM3438 intégré | FC1004                          |

### **Mega Drive II**

| Révision | VDP, PSG et I/O        | FM             | Particularité                  |
| -------- | ---------------------- | -------------- | ------------------------------ |
| VA0      | 315-5487 / 5660 / 5708 | YM3438 intégré | Variantes régionales           |
| VA1      | 315-5660               | YM3438 intégré | RAM et VRAM consolidées        |
| VA1.8    | 315-5660 et variantes  | YM3438 intégré | Proche de VA1                  |
| VA2      | 315-5786               | YM2612 séparé  | ASIC Toshiba                   |
| VA2.3    | 315-5786 ou 315-5685   | YM2612 séparé  | Deux variantes VDP distinctes  |
| VA3      | 315-5660 / 5700        | YM3438 intégré | ASIC Yamaha                    |
| VA4      | 315-5960               | YM3438 intégré | 68000, Z80 et RAM Z80 intégrés |

Sources :&#x20;

[image](https://www.google.com/s2/favicons?domain=https://consolemods.org\&sz=32)

ConsoleMods Wiki+3

.



**La MD2 VA2.3 mérite deux profils distincts**, puisque le 315-5685 présente des défauts de rendu Shadow/Highlight et raster absents du 315-5786.

### **Autres différences matérielles à intégrer**

| Révision        | Circuit différent   | Fonction                                                |
| --------------- | ------------------- | ------------------------------------------------------- |
| MD1 VA0         | 74LS74 + 74161      | Génération d'horloge vidéo EDCLK                        |
| MD1 VA1         | 315-5339            | Génération EDCLK                                        |
| MD1 VA2         | 315-5345            | Correction de synchronisation DMA                       |
| MD1 VA3 et VA4  | 315-5364            | Arbitrage du bus et EDCLK                               |
| MD1 VA5         | 315-5402            | Contrôle I/O et arbitrage du bus                        |
| MD1 VA6.8       | Fujitsu MB3514      | Encodage vidéo                                          |
| MD1 VA7         | Sony CXA1145M       | Encodage vidéo                                          |
| MD2 VA0 à VA1.8 | LM324 / BA10324AF   | Amplification audio                                     |
| MD2 VA2 à VA4   | 315-5684 (BA6166FS) | Circuit audio analogique                                |
| MD2 VA4         | 315-5960            | Intégration des CPU, du bus et des circuits audio/vidéo |

[image](https://www.google.com/s2/favicons?domain=https://consolemods.org\&sz=32)

ConsoleMods Wiki+2

## **3. Tests FPS sur Sonic**

Effectuer les mesures sur **les 18 révisions**, avec la sélection automatique de la puce FM et les deux moteurs Sample et Cycle.

Le tableau de résultats devra avoir cette structure :

| Modèle | Révision | Puces différentes | Moteur | Debug interp. | Debug dyn. | Release interp. | Release dyn. |
| ------ | -------- | ----------------- | ------ | ------------- | ---------- | --------------- | ------------ |
| MD1    | VA0      | YM2612, 315-5313… | Sample | —             | —          | —               | —            |
| MD1    | VA0      | YM2612, 315-5313… | Cycle  | —             | —          | —               | —            |
| MD1    | VA1      | …                 | Sample | —             | —          | —               | —            |
| MD1    | VA1      | …                 | Cycle  | —             | —          | —               | —            |
| …      | …        | …                 | …      | …             | …          | …               | …            |
| MD2    | VA4      | YM3438, 315-5960  | Sample | —             | —          | —               | —            |
| MD2    | VA4      | YM3438, 315-5960  | Cycle  | —             | —          | —               | —            |

Soit **144 configurations**.

Même ROM de Sonic, même séquence Green Hill, mêmes entrées et mêmes paramètres de rendu. Pour comparer équitablement les révisions, utiliser une fréquence commune ; le PAL ne correspond pas au matériel réel de certaines révisions japonaises ou américaines.

## **4. Ce qu'il manque actuellement dans RML**

| Composant                | Gestion des variantes                             |
| ------------------------ | ------------------------------------------------- |
| FM YM2612/YM3438         | Implémentée                                       |
| VDP                      | À différencier                                    |
| PSG                      | Même variante intégrée pour toutes les Mega Drive |
| Contrôleur I/O           | À différencier                                    |
| Arbitrage du bus         | À différencier                                    |
| Horloge EDCLK            | À différencier                                    |
| Circuit analogique audio | À différencier                                    |
| Encodeur vidéo           | À différencier                                    |
| CPU intégrés             | Différences matérielles à identifier              |

Il faut impérativement que le relevé indique les **variantes réellement utilisées par l'émulateur**, en distinguant celles des consoles physiques qui ne sont pas encore implémentées.

Sinon, les tests risquent de présenter 18 révisions différentes alors qu'en réalité, plusieurs exécutent exactement le même profil matériel.