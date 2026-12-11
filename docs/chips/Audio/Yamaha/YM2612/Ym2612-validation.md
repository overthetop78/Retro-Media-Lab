# Suivi d’exécution YM2612

Référence : `Ym2612-audit.md`, pièce jointe abdedcc9-a438-45ca-990d-75b666b6eaef. Suivre les sections 1, 2 puis 3 ; la table finale de priorités ne change pas leur ordre. Aucun autre composant à optimiser, aucun benchmark de machine entière demandé. Les résultats sont consolidés ici ; un seul journal de travail `artifacts/ym2612-validation.log`, écrasé entre commandes et supprimé à la clôture.

- [x] 0. Référence et contrôles nécessaires.
  - [x] Modifier `tests/RetroMediaLab.Chips.Tests/SegaEmu/AudioMixingTests.cs` : ajouter aux contrôles YM2612 existants les reprises PCM/contextes des huit algorithmes et trois variantes ; ajouter une seule mesure temporaire ciblée du coût par échantillon et de la construction, avec empreintes PCM complètes.
  - [x] Inscrire ici les références Debug/Release, protocole identique, sans lancer les autres tests audio ni une compilation globale.
- [x] 1. Architecture pure.
  - [x] Créer `Constants/Ym2612.Tables.cs`, les six fichiers `Models/Ym2612.{State,ChannelState,OperatorState,TimerState,SpecialChannelState,OpnState}.cs` et `Enums/Ym2612.Variant.cs` depuis les déclarations existantes, sous le namespace YM2612.
  - [x] Créer les fichiers Services/Generators, Registers, Synthesis et les sept fichiers Services racine exactement listés dans l’audit ; déplacer les méthodes sans modifier leur corps, y compris les fonctions CSM dans Timers.
  - [x] Modifier les quatre appelants SegaEmu et le test AudioMixing pour le namespace racine ; supprimer les cinq anciens fichiers Instruction après répartition complète, appliquer l’indentation.
  - [x] Comparer PCM/contextes et coût Debug/Release du découpage ; garder les corps des boucles et leurs appels inchangés.
- [x] 2. Corrections fonctionnelles, dans l’ordre.
  - [x] Modifier `Services/Ym2612.cs` : constructeur Configure(Discrete) puis Reset ; tester son équivalence à une initialisation explicite.
  - [x] Modifier Configure dans ce même fichier : refuser types négatifs ou supérieurs à Enhanced avant mutation ; compléter les contrôles existants.
  - [x] Modifier `Services/Ym2612.Context.cs` : valider TA/TB, TAL/TBL et TAC/TBC avant ReadYM2612, à partir des plages réellement produites par les timers ; contrôler le rejet sans mutation et les frontières valides.
  - [x] Modifier `Models/Ym2612.TimerState.cs`, `Services/Ym2612.Initialization.cs` et `.Context.cs` : rendre dt_tab commune et non restaurable, conserver les 1024 octets historiques canoniques ; vérifier isolation et reprise PCM.
  - [x] Inscrire ici les résultats des corrections, les contrôles ciblés et les coûts Debug/Release.
- [x] 3. Optimisations prescrites, dans l’ordre.
  - [x] 3.1 Modifier les générateurs, registres, fréquences et canaux : remplacer les ArrayPointer d’objets par références/tableaux directs, conserver les séquences physiques et channelIndex == 2 ; mesurer ce lot.
  - [x] 3.2 Modifier ChannelState et Connection/Channel : connexions via indices dans _signals, supprimer les cinq propriétés pointeurs et la référence détenue par chaque canal ; mesurer ce lot.
  - [x] 3.3 Modifier OperatorState, Registers/Frequency/Phase : désaccordage via DetuneIndex et DetuneTable, sans propriété DT ni référence _detune ; mesurer ce lot.
  - [x] 3.4 Modifier les tables et Initialization : tl_tab/sin_tab/lfo_pm_table statiques initialisées une fois, utiliser directement les données lfo_pm_output_data ; mesurer calculs et construction.
  - [x] 3.5 Modifier Audio et Update public : Span/indexation stéréo directe, supprimer le pointeur du tampon audio ; mesurer et vérifier absence totale d’ArrayPointer au terme du lot.
  - [x] 3.6 Modifier Channel : références aux quatre opérateurs conservées une fois par canal dans l’ordre 0,2,1,3 et indice de masque local ; mesurer séparément.
  - [x] 3.7 Modifier Audio : saturation par canal dans la boucle de mixage, mêmes limites −8192/8191 et même ordre des additions ; mesurer séparément.
  - [x] 3.8 Modifier Tables/Configuration : deux tables statiques de 32 masques identiques aux affectations actuelles, sélection lors de Configure ; contrôler tous les masques et les variantes, mesurer si le chemin d’exécution est touché.
- [x] 4. Validation et clôture.
  - [x] Exécuter uniquement les contrôles YM2612 concernés et les contrôles machine FM déjà existants, Debug/Release ; compiler SegaEmu ciblé pour vérifier les références.
  - [x] Retirer la méthode de mesure temporaire d’AudioMixingTests et supprimer `artifacts/ym2612-validation.log` après consolidation ; conserver seulement les contrôles de non-régression utiles.
  - [x] Vérifier diff, absence d’Instruction et d’ArrayPointer dans YM2612, format binaire, indentation et bilan avant/après ; aucun commit sans demande.

### initial-Debug

Coût médian : 14387.59 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0'].

```json
{"windows": [["0", "15490,819", "0", "5835966724830F00E40D5847CE0659A7614EDFDAD50112931313C5C9BC820975"], ["1", "14465,739", "0", "7F4AF65695CB9E48D0411D3A3CF279737235DAA9F3DFC3FA28C523552971C4A8"], ["2", "13984,859", "0", "D7A352C6231D37EC20912AF30BA7E89702D401E37197975E53B8E43B11288F76"], ["3", "14339,746", "0", "50B9CB99841B68111098788D61FDFA9C9F628C140FC5AC0B8D2AE7F67625AD65"], ["4", "14387,590", "0", "53798AEC9CBFF1B796EA8609EFF435181366751512332708BFC675453EBC9A16"]], "golden": [["0", "0", "955600D043BD2C1C794F552D4129268E4FDABD04093BCE7CE1C3406084C29D5D", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"], ["0", "1", "896810BB2CE1ECC3AC2A0326F0F1670BEA442A86E8262A74735BE39EBFB01AFB", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"], ["0", "2", "6CD12063A95D01767076C5FF3C3C70F0908DF1E0CB33BBF82BC4F0E79394586C", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"], ["0", "3", "1BC869B552F3EBB5022482B08904468F45F372D03719F84E68BE8C32B6F9A057", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"], ["0", "4", "F167F63135A8005F99B39CC744DBA57FDB5487881947CA803FB5D0FC1B04FD8B", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"], ["0", "5", "427F0FB472E95D6F6FFAFF92C44F4430724288253C81F710CC9F88D0F89FB189", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"], ["0", "6", "7430A047EAC5413A29573E6794848B6EF4BBDF427C5360FCC39179006E0FD176", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"], ["0", "7", "BEBC53ABFA9F55CBA337585E002B7E19DA3F227A741052CE821F16A2867E0D84", "D4F456A76A39F0D73E9C772D093B1FAB94E3B582DD23EF8F5149DEE2ABAD315E"], ["1", "0", "D0571D32DAC35F353483282C57B2C671FF8ADFFFBD560FC11D8E7FB1C945E1E1", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"], ["1", "1", "71392E37A56315640F804EB244ED979789CCE9788CE81B62C9213482DA783E91", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"], ["1", "2", "5D1549D3C1E39F43D8DCAC8C6D71652F0565EF9C7D95D372844B65987E6B28DF", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"], ["1", "3", "89462D40B122676E3BC16BE0F5FE0A13F944813E3A9BC064BF8872359DDEFC16", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"], ["1", "4", "B0F9BAA7559915FF7D64F0AD9BBC755F831E89ACD09A3AD1D4917935C46F61B6", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"], ["1", "5", "DB707810CDCE220A0B8687F8B9DCAE0BA0E655647B632FDD13F8BCBDC7167D46", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"], ["1", "6", "C124F2800957E8F6AEC2F3008E56DBCC4EDEC2527E02AB62B4DCFA8AA5C54BA5", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"], ["1", "7", "FF6DF8555E542946FCAACE175BD084F982159821BAE192EA7E696A20D25427F5", "D4F456A76A39F0D73E9C772D093B1FAB94E3B582DD23EF8F5149DEE2ABAD315E"], ["2", "0", "503FFA1B297A821B6244A6137D24817DB469DC1121B52341B057203B7FB59044", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"], ["2", "1", "66D83817B0461642D8C02880DA647A3E20F53F82136BA34BC01A5D12FDB72599", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"], ["2", "2", "7B6855F3456783DCE8F7F5471435E8C961ED0CC643C7B6A2912D85B193356CD3", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"], ["2", "3", "C2C1C3FC22B785A7CC3DEDBE61A4ECE6CA1093CC1B721479BF09128116330F14", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"], ["2", "4", "ACCC9B0FFF6D9F00B94A67EDE938EB8B4EF6B67DF974DE5AD1BD350DBEC1D1B9", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"], ["2", "5", "E7F1705E0367C518CFA8F49675C3C11B5A15D62F92DD4993AD4C39313C121E78", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"], ["2", "6", "9512FE41ADC3CDAEC7C39AAE95C0B713C37BAF9664425FB0FCA3542E9B6ADE5F", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"], ["2", "7", "5AC80D2FC3C23BCAC86A853E2C4F1F1B5A96237EBA21E25BDA3A1421C347A551", "7128B385731486FEEEA54153500FEC90D98C52763DECEE4CB179BEE0002F5B4C"]]}
```

YM2612_INIT ns=2412665,625 allocated=167112

### initial-Release

Coût médian : 933.452 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0'].

```json
{"windows": [["0", "949,861", "0", "5835966724830F00E40D5847CE0659A7614EDFDAD50112931313C5C9BC820975"], ["1", "929,562", "0", "7F4AF65695CB9E48D0411D3A3CF279737235DAA9F3DFC3FA28C523552971C4A8"], ["2", "933,452", "0", "D7A352C6231D37EC20912AF30BA7E89702D401E37197975E53B8E43B11288F76"], ["3", "937,540", "0", "50B9CB99841B68111098788D61FDFA9C9F628C140FC5AC0B8D2AE7F67625AD65"], ["4", "914,429", "0", "53798AEC9CBFF1B796EA8609EFF435181366751512332708BFC675453EBC9A16"]], "golden": [["0", "0", "955600D043BD2C1C794F552D4129268E4FDABD04093BCE7CE1C3406084C29D5D", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"], ["0", "1", "896810BB2CE1ECC3AC2A0326F0F1670BEA442A86E8262A74735BE39EBFB01AFB", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"], ["0", "2", "6CD12063A95D01767076C5FF3C3C70F0908DF1E0CB33BBF82BC4F0E79394586C", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"], ["0", "3", "1BC869B552F3EBB5022482B08904468F45F372D03719F84E68BE8C32B6F9A057", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"], ["0", "4", "F167F63135A8005F99B39CC744DBA57FDB5487881947CA803FB5D0FC1B04FD8B", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"], ["0", "5", "427F0FB472E95D6F6FFAFF92C44F4430724288253C81F710CC9F88D0F89FB189", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"], ["0", "6", "7430A047EAC5413A29573E6794848B6EF4BBDF427C5360FCC39179006E0FD176", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"], ["0", "7", "BEBC53ABFA9F55CBA337585E002B7E19DA3F227A741052CE821F16A2867E0D84", "D4F456A76A39F0D73E9C772D093B1FAB94E3B582DD23EF8F5149DEE2ABAD315E"], ["1", "0", "D0571D32DAC35F353483282C57B2C671FF8ADFFFBD560FC11D8E7FB1C945E1E1", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"], ["1", "1", "71392E37A56315640F804EB244ED979789CCE9788CE81B62C9213482DA783E91", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"], ["1", "2", "5D1549D3C1E39F43D8DCAC8C6D71652F0565EF9C7D95D372844B65987E6B28DF", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"], ["1", "3", "89462D40B122676E3BC16BE0F5FE0A13F944813E3A9BC064BF8872359DDEFC16", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"], ["1", "4", "B0F9BAA7559915FF7D64F0AD9BBC755F831E89ACD09A3AD1D4917935C46F61B6", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"], ["1", "5", "DB707810CDCE220A0B8687F8B9DCAE0BA0E655647B632FDD13F8BCBDC7167D46", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"], ["1", "6", "C124F2800957E8F6AEC2F3008E56DBCC4EDEC2527E02AB62B4DCFA8AA5C54BA5", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"], ["1", "7", "FF6DF8555E542946FCAACE175BD084F982159821BAE192EA7E696A20D25427F5", "D4F456A76A39F0D73E9C772D093B1FAB94E3B582DD23EF8F5149DEE2ABAD315E"], ["2", "0", "503FFA1B297A821B6244A6137D24817DB469DC1121B52341B057203B7FB59044", "7BEFCBA1D79FD881FD334E3DB4E06C1011C3205A0F29298785D73332BA2E8201"], ["2", "1", "66D83817B0461642D8C02880DA647A3E20F53F82136BA34BC01A5D12FDB72599", "6FEFEFBBF7AAD3FF472784D59A51EE628EF73C4DC80B823E4965340022DE22B1"], ["2", "2", "7B6855F3456783DCE8F7F5471435E8C961ED0CC643C7B6A2912D85B193356CD3", "576EB0F783B408CB06B153C473412BB05BC56BAE18375AEA832A16BA8513C9F2"], ["2", "3", "C2C1C3FC22B785A7CC3DEDBE61A4ECE6CA1093CC1B721479BF09128116330F14", "E60F048F1647B873F574790C58059C574D42FB225426EAB2D6DE2640FF796678"], ["2", "4", "ACCC9B0FFF6D9F00B94A67EDE938EB8B4EF6B67DF974DE5AD1BD350DBEC1D1B9", "23D02F6A96302E4CED5AF071C274903850EA11181FCD702C35032904EF2B1335"], ["2", "5", "E7F1705E0367C518CFA8F49675C3C11B5A15D62F92DD4993AD4C39313C121E78", "6424F711199982137DB093D877D65D219A14E27F08FF705820FDB4ACE63003E0"], ["2", "6", "9512FE41ADC3CDAEC7C39AAE95C0B713C37BAF9664425FB0FCA3542E9B6ADE5F", "35D7B8ABEB7372F8FC9CA530F427720F6DB19E70F6298AF42CAE3E5E77F55E5A"], ["2", "7", "5AC80D2FC3C23BCAC86A853E2C4F1F1B5A96237EBA21E25BDA3A1421C347A551", "7128B385731486FEEEA54153500FEC90D98C52763DECEE4CB179BEE0002F5B4C"]]}
```

YM2612_INIT ns=111190,625 allocated=167040

Découpage : 33 méthodes Operations réparties avec corps conservés, six modèles imbriqués nommés selon les fichiers, namespace racine et cinq appelants actualisés. Aucune extraction de nouvelle fonction dans une boucle critique.

### architecture-Debug

Coût médian : 14387.590 → 14515.880 ns/échantillon (+0.89 %), zéro allocation de boucle. Les cinq empreintes intégrales PCM et les 24 empreintes PCM/état sont identiques à la référence.

### architecture-Release

Coût médian : 933.452 → 929.686 ns/échantillon (-0.40 %), zéro allocation de boucle. Les cinq empreintes intégrales PCM et les 24 empreintes PCM/état sont identiques à la référence.

Validation des timers conçue depuis le code existant : TA 0..1023, TAL 1..1024, TB 0..255, TBL 16..4096 multiple de 16. TAC 0..1024 et TBC 0..4096, sans les limiter à la période courante car un changement de registre ne recharge pas immédiatement un compteur actif. Les offsets 2420..2440 sont vérifiés contre WriteFM_ST et le décalage 2408. La table historique de désaccordage occupe 2444..3467 et reste écrite à l’identique ; LoadContext l’ignore avant que les opérateurs continuent d’utiliser la table commune canonique.

### corrections-Debug

Coût médian : 13587.071 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=1852459,375 allocated=167784

### corrections-Release

Coût médian : 989.684 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=122753,125 allocated=165984

Lot 3.1 : parcours de canaux et opérateurs convertis directement ; enveloppe/SSG conservent 0,1,2,3, phase/synthèse conservent leurs indices originaux dont 0,2,1,3. Connexions, DT, masque et tampon audio restent temporairement numériques ArrayPointer pour les points suivants ; aucun autre changement de calcul.

### objects-Debug

Coût médian : 5092.577 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

### objects-Release

Coût médian : 780.206 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

Lot 3.2 : connexions consultées directement dans _signals via les indices existants, sentinelle négative de l’algorithme 5 conservée. Suppression des cinq propriétés ArrayPointer et de la référence _signals portée par chaque canal ; retrait des seuls paramètres constructeurs privés devenus inutilisés.

### connections-Debug

Coût médian : 2923.689 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=1960846,875 allocated=167736

### connections-Release

Coût médian : 184.663 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=116084,375 allocated=165936

### Précision de nomenclature utilisateur pendant le point 3.3
- [x] Renommer les fichiers et types composés en `Ym2612.Channel.State`, `.Operator.State`, `.Timer.State`, `.Opn.State`, `.Channel.Special.State` ; renommer `Ym2612.SsgEnvelope.cs` en `Ym2612.Envelope.Ssg.cs`. Adapter les références en conservant exactement l’état et les calculs. Cette précision utilisateur remplace les noms collés proposés dans l’arborescence de l’audit.

Lot 3.3 : DetuneIndex affecté directement, six lectures de phase/fréquence accèdent à DetuneTable par indice ; propriété DT, référence _detune et paramètres de construction associés supprimés. La table historique reste sérialisée depuis sa version statique canonique. Les types et fichiers suivent désormais la nomenclature segmentée précisée par l’utilisateur.

### detune-Debug

Coût médian : 1833.655 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=1950987,500 allocated=167544

### detune-Release

Coût médian : 190.758 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=136650,000 allocated=165744

Lot 3.4 : tl_tab, sin_tab et lfo_pm_table sont statiques readonly, initialisées une fois dans le constructeur statique. La table de désaccordage est déjà commune depuis 2.4. Les masques restent provisoirement propres à l’instance et remplis à uint.MaxValue avant Configure, pour conserver leurs 32 valeurs jusqu’au point 3.8. La copie lfo_pm_output_data.ToArray est retirée, avec lecture directe du span constant.

### shared-tables-Debug

Coût médian : 1855.620 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=15984,375 allocated=5656

### shared-tables-Release

Coût médian : 180.917 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=3118,750 allocated=3856

Lot 3.5 : Update conserve son contrôle de longueur public ; YM2612Update écrit directement les deux sorties stéréo dans le Span. Les seuls pointeurs restants concernent les masques explicitement traités aux points 3.6/3.8, pas le tampon audio. La vérification finale d’absence de tout ArrayPointer est effectuée après ces points, sans anticiper leur implémentation.

### audio-span-Debug

Coût médian : 1850.893 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=18850,000 allocated=5656

### audio-span-Release

Coût médian : 188.338 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=3362,500 allocated=3856

Lot 3.6 : quatre références d’opérateurs locales, ordre physique 0,2,1,3 ; les évaluations de synthèse conservent leur ordre précédent et les indices de masque originaux. Les appels du canal spécial restent dans la branche channelIndex == 2, avec les mêmes fréquences spéciales. Le pointeur de masque de chan_calc est remplacé par maskIndex, sans modifier les valeurs de masque.

### cached-operators-Debug

Coût médian : 1440.317 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=13737,500 allocated=5656

### cached-operators-Release

Coût médian : 171.556 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=2762,500 allocated=3856

Lot 3.7 : six blocs de saturation retirés ; Math.Clamp appliqué au même échantillon de canal au début de la boucle de mixage, limites −8192/8191 et ordre 0..5 conservés. Le routage, la correction Discrete et les divisions de volume gardent leur ordre d’origine.

### saturation-mix-Debug

Coût médian : 1069.652 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=14150,000 allocated=5656

### saturation-mix-Release

Coût médian : 162.172 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=2846,875 allocated=3856

Lot 3.8 : les 16 affectations de chacune des deux branches de configuration ont servi à générer les deux tableaux de 32 masques. Sélection par référence, sans mutation des tableaux partagés ; les trois variantes et les changements successifs de variante sont contrôlés, avec isolation de deux instances. Plus aucune référence à ArrayPointer dans YM2612.

### configuration-masks-Debug

Coût médian : 1088.324 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=13231,250 allocated=5504

### configuration-masks-Release

Coût médian : 157.053 ns/échantillon ; allocations fenêtres : ['0', '0', '0', '0', '0']. Empreintes PCM complètes et 24 états identiques à la référence valide.

YM2612_INIT ns=2500,000 allocated=3704

### Contrôles finaux directement liés aux chemins déplacés
- [x] Modifier `AudioMixingTests.cs` : figer les 24 empreintes PCM/état initiales comme attentes des contrôles existants, sans nouveau fichier ; couvrir les reprises exactes du mode trois slots et du CSM, le débordement/acquittement Timer B et les trois niveaux DAC −8192/0/8128 du mode Integrated. Ces contrôles exercent les branches du canal spécial et du DAC conservées pendant la suppression des pointeurs, sans changer ces comportements.

Validation fonctionnelle finale Debug : 34 cas réussis, mesure temporaire exclue. Les 24 attentes PCM/état originales sont désormais des assertions permanentes ; canaux individuels, constructeur, variantes, timers invalides/frontières, désaccordage canonique, masques, trois slots, CSM et DAC sont contrôlés.

Validation fonctionnelle finale Release : 34 cas réussis, mesure temporaire exclue. Les 24 attentes PCM/état originales sont désormais des assertions permanentes ; canaux individuels, constructeur, variantes, timers invalides/frontières, désaccordage canonique, masques, trois slots, CSM et DAC sont contrôlés.

Intégration SegaEmu Debug : compilation ciblée réussie ; cas FM de la machine Mega Drive réussi, quatre sauvegardes/restaurations successives, PCM complet et état machine strictement identiques. Aucun autre cas de source audio lancé.

Intégration SegaEmu Release : compilation ciblée réussie ; cas FM de la machine Mega Drive réussi, quatre sauvegardes/restaurations successives, PCM complet et état machine strictement identiques. Aucun autre cas de source audio lancé.

## Bilan final

Coût intrinsèque de la puce, pas FPS machine : six canaux, Integrated/algorithme 7, LFO et une enveloppe SSG actifs ; chauffe puis nouvelle instance, préparation fixe de 4096 échantillons, cinq fenêtres de 65536 échantillons, empreinte complète incluse. Tiering désactivé seulement dans le processus de diagnostic, mêmes conditions avant/après ; Debug sans optimisation, Release optimisé.

| Mesure | Avant | Après | Écart de coût |
|---|---:|---:|---:|
| Debug, ns/échantillon | 14387,590 | 1088,324 | −92,44 % |
| Release, ns/échantillon | 933,452 | 157,053 | −83,17 % |
| Construction chaude Debug, ns/instance | 2412665,625 | 13231,250 | tables partagées |
| Construction chaude Release, ns/instance | 111190,625 | 2500,000 | tables partagées |
| Allocation de construction Debug, octets/instance | 167112 | 5504 | −161608 octets |
| Allocation de construction Release, octets/instance | 167040 | 3704 | −163336 octets |
| Allocation dans la boucle, octets | 0 | 0 | inchangé |

Chaque étape conserve les cinq empreintes intégrales PCM et les 24 états/PCM de référence. Les petites variations locales de quelques pourcents ne sont pas présentées comme des gains autonomes ; aucune amélioration de FPS machine n’est revendiquée.

Validation finale : **34 cas fonctionnels réussis dans chaque build**, et le cas FM Mega Drive avec quatre reprises exactes, Debug et Release. Les 24 références initiales sont des assertions permanentes. Format binaire conservé à 3624 octets, table matérielle historique canonique comprise. Les sources SegaEmu compilent dans les deux builds ciblés.

26 fichiers C# organisés et indentés ; aucun Instruction ni ArrayPointer dans YM2612, aucun ancien namespace dans les appelants SegaEmu. Banc temporaire retiré du test existant, aucun nouveau fichier permanent de tests, journal de travail unique supprimé après consolidation. Aucun autre composant optimisé, aucun fallback ajouté, aucun commit effectué. Le contrôle final des références utilise les octets pour respecter les anciens fichiers du dépôt qui ne sont pas tous encodés en UTF-8 ; aucun encodage de ces fichiers étrangers au lot n’est modifié.

Ce bilan valide le périmètre et les scénarios explicitement décrits par l’audit ; il ne prétend pas démontrer une conformité exhaustive au silicium.

## Complément demandé : FPS sur jeu

- [x] Modifier temporairement `AudioStateSourceTests.cs` : Sonic The Hedgehog (USA, Europe), région PAL forcée, YM2612 Discrete, PSG et reste de la machine actifs. Quatre modes : Debug/Release × interpréteur/dynarec natif x64 (68000 et Z80). Machine SegaEmu complète, rendu logiciel brut, sans interface RML, WPF ou sortie sonore matérielle.
- [x] Créer une seule référence de scène dans `artifacts/sessions/Sega/MegaDrive/SonicTheHedgehog/{states,images,inputs}` : préparation bornée 600 images, Start à 300..307, vérifier la capture Green Hill et l’activité FM. Conserver l’état et la séquence pour les prochaines mesures.
- [x] Produire temporairement les deux DLL Chips/Sega avant audit depuis HEAD (66b161ebb), Debug/Release, dans `artifacts/ym2612-game-reference` ; seuls les cinq anciens fichiers Instruction et les quatre raccordements SegaEmu sont substitués, sources restaurées dans finally. Aucun autre commit ni composant historique mesuré.
- [x] Mesurer avant/après les quatre modes : chauffe JIT de 3 s, rechargement du même état à chaque passage, mêmes entrées nulles, 50 images fixes puis 200 mesurées en dix fenêtres de vingt, cinq passages et médiane des FPS moyens. Conserver min/max associés et comparer PCM complet, cycles, image et état avant/après par mode.
- [x] Inscrire ici les résultats et leurs limites ; supprimer le code de test, les DLL et sources temporaires et le journal unique après consolidation, sans campagne fonctionnelle supplémentaire.

Contrôle visuel : l’état à 600 images est encore l’écran titre ; les mesures de ce premier essai ne sont pas retenues comme FPS d’une scène jouable.
- [x] Modifier le seul contrôle temporaire : charger cet état, maintenir Start 16 images puis avancer 284 images, actualiser la capture et l’état ; exécuter uniquement cette préparation bornée avant toute nouvelle matrice FPS.

Scène confirmée visuellement après la reprise bornée : Green Hill, Sonic et HUD visibles. Référence conservée à 900 images de préparation totale, inputs JSON actualisés. Le premier écran titre n’est pas utilisé dans la comparaison.

### Jeu before-Debug

```json
[{"native": true, "min": 29.562, "mean": 32.398, "max": 33.507, "pcm": "289B0C520EEFE70AA26E5FDB4E387E5DD2927C320E33880AAB7AFE6698C5CEE1", "image": "0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C", "state": "5A78C513CC6902A11D539F52C390D7D8BB559158DDE1941440EACEB61636ABF1", "cycles": 214092000, "samples": 177460, "nominalHz": 49.701, "engine": "RetroMediaLab.Chips.Audio.Yamaha.YM2612.Instruction.Ym2612", "keys": 0, "passes": [32.708, 31.906, 33.034, 32.398, 31.392]}, {"native": false, "min": 23.828, "mean": 27.466, "max": 29.535, "pcm": "289B0C520EEFE70AA26E5FDB4E387E5DD2927C320E33880AAB7AFE6698C5CEE1", "image": "0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C", "state": "5A78C513CC6902A11D539F52C390D7D8BB559158DDE1941440EACEB61636ABF1", "cycles": 214092000, "samples": 177460, "nominalHz": 49.701, "engine": "RetroMediaLab.Chips.Audio.Yamaha.YM2612.Instruction.Ym2612", "keys": 0, "passes": [28.151, 28.921, 26.603, 27.466, 27.26]}]
```

### Jeu after-Debug

```json
[{"native": true, "min": 45.151, "mean": 47.745, "max": 50.232, "pcm": "289B0C520EEFE70AA26E5FDB4E387E5DD2927C320E33880AAB7AFE6698C5CEE1", "image": "0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C", "state": "5A78C513CC6902A11D539F52C390D7D8BB559158DDE1941440EACEB61636ABF1", "cycles": 214092000, "samples": 177460, "nominalHz": 49.701, "engine": "RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612", "keys": 16, "passes": [43.126, 47.723, 47.745, 48.193, 48.843]}, {"native": false, "min": 32.447, "mean": 38.325, "max": 41.855, "pcm": "289B0C520EEFE70AA26E5FDB4E387E5DD2927C320E33880AAB7AFE6698C5CEE1", "image": "0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C", "state": "5A78C513CC6902A11D539F52C390D7D8BB559158DDE1941440EACEB61636ABF1", "cycles": 214092000, "samples": 177460, "nominalHz": 49.701, "engine": "RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612", "keys": 12, "passes": [38.325, 42.034, 37.987, 40.212, 36.777]}]
```

### Jeu before-Release

```json
[{"native": true, "min": 696.258, "mean": 741.592, "max": 781.424, "pcm": "289B0C520EEFE70AA26E5FDB4E387E5DD2927C320E33880AAB7AFE6698C5CEE1", "image": "0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C", "state": "5A78C513CC6902A11D539F52C390D7D8BB559158DDE1941440EACEB61636ABF1", "cycles": 214092000, "samples": 177460, "nominalHz": 49.701, "engine": "RetroMediaLab.Chips.Audio.Yamaha.YM2612.Instruction.Ym2612", "keys": 16, "passes": [800.277, 741.592, 720.757, 789.244, 609.099]}, {"native": false, "min": 563.079, "mean": 659.603, "max": 759.065, "pcm": "289B0C520EEFE70AA26E5FDB4E387E5DD2927C320E33880AAB7AFE6698C5CEE1", "image": "0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C", "state": "5A78C513CC6902A11D539F52C390D7D8BB559158DDE1941440EACEB61636ABF1", "cycles": 214092000, "samples": 177460, "nominalHz": 49.701, "engine": "RetroMediaLab.Chips.Audio.Yamaha.YM2612.Instruction.Ym2612", "keys": 12, "passes": [643.438, 746.58, 659.603, 585.117, 700.172]}]
```

### Jeu after-Release

```json
[{"native": true, "min": 784.163, "mean": 857.452, "max": 977.04, "pcm": "289B0C520EEFE70AA26E5FDB4E387E5DD2927C320E33880AAB7AFE6698C5CEE1", "image": "0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C", "state": "5A78C513CC6902A11D539F52C390D7D8BB559158DDE1941440EACEB61636ABF1", "cycles": 214092000, "samples": 177460, "nominalHz": 49.701, "engine": "RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612", "keys": 16, "passes": [896.6, 856.475, 857.452, 882.041, 855.521]}, {"native": false, "min": 676.414, "mean": 805.941, "max": 916.645, "pcm": "289B0C520EEFE70AA26E5FDB4E387E5DD2927C320E33880AAB7AFE6698C5CEE1", "image": "0CE0D8ADCCD6342650BB1681FC0F487562ED493A84B58CE014A9DB3232A9CA1C", "state": "5A78C513CC6902A11D539F52C390D7D8BB559158DDE1941440EACEB61636ABF1", "cycles": 214092000, "samples": 177460, "nominalHz": 49.701, "engine": "RetroMediaLab.Chips.Audio.Yamaha.YM2612.Ym2612", "keys": 20, "passes": [798.167, 804.974, 805.941, 846.91, 852.674]}]
```

## FPS jeu — Sonic The Hedgehog, Green Hill PAL

Machine Mega Drive complète dans SegaEmu, rendu logiciel brut, audio émulé actif mais sans WASAPI, interface RML ou WPF. Variante YM2612 Discrete, PSG actif. PAL mesuré à 49,701 Hz. Le mode dynarec sélectionne les routes natives x64 du 68000 et du Z80 ; le mode interpréteur désactive les deux options de blocs dynamiques/natifs. Chaque valeur moyenne ci-dessous est la médiane de cinq passages ; minimum et maximum sont ceux des dix fenêtres du passage médian. Même état jouable, entrées nulles, 50 images fixes de chauffe puis 200 mesurées ; chauffe JIT préalable de 3 s, réglages JIT normaux pour ces FPS.

| Build | CPU | Ancien min / moyen / max FPS | Nouveau min / moyen / max FPS | Écart moyen |
|---|---|---:|---:|---:|
| Debug | Interpréteur | 23.83 / 27.47 / 29.54 | 32.45 / 38.33 / 41.85 | +39.54 % |
| Debug | Dynarec natif x64 | 29.56 / 32.40 / 33.51 | 45.15 / 47.74 / 50.23 | +47.37 % |
| Release | Interpréteur | 563.08 / 659.60 / 759.07 | 676.41 / 805.94 / 916.64 | +22.19 % |
| Release | Dynarec natif x64 | 696.26 / 741.59 / 781.42 | 784.16 / 857.45 / 977.04 | +15.62 % |

Les quarante passages sont déterministes pour leurs signatures et les quatre paires avant/après conservent le PCM complet, l’image finale et l’état final. Chaque fenêtre mesurée de 200 images produit 177 460 trames audio stéréo et 214 092 000 cycles maître. Les dynarecs et interpréteurs sont comparés chacun à leur propre référence ; aucune équivalence globale non vérifiée entre moteurs n’est supposée. Les signatures et les cinq valeurs individuelles sont conservées dans les blocs JSON ci-dessus.

La référence avant audit est reconstruite depuis HEAD/66b161ebb avec les cinq anciens fichiers YM2612 Instruction et les quatre raccordements SegaEmu de ce commit. Les nouveaux types non utilisés restent présents dans l’assembly Chips de référence, mais le type effectivement exécuté est vérifié comme Instruction.Ym2612 ; le nouveau utilise le namespace racine. Aucune autre version historique n’est mesurée. Les sources sont restaurées dans finally et les sorties finales DLL/PDB/références de compilation reconstruites ; les DLL de test sont remises à la version actuelle dans finally.

ROM SHA-256 : `46160BAA06362C711C9F1A5017CB7371026444936C8AF5E93A78996CF32FF2A6`. La référence de jeu, sa capture validée et son protocole restent dans `artifacts/sessions/Sega/MegaDrive/SonicTheHedgehog`. Les mesures de l’écran titre initial ont été écartées. Aucun correctif de production supplémentaire ni nouvelle campagne fonctionnelle n’a été lancé pour cette mesure.
