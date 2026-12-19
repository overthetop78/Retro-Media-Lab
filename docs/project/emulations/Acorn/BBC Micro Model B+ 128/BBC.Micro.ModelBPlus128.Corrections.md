# BBC Micro Model B+ 128

Scénario : MOS 2.00, BASIC II, DFS 2.26, mémoire B+ 128 Kio, WD1770, Elite 1984 [!BOOT] local, lancement par *RUN !BOOT puis vol. État propre à cette configuration et capture avant mesures.

La variante 128 Kio utilise le raccordement B+ existant avec `modelBPlusMemory: 128 * 1024`. Aucun changement de production.

La partie a été enregistrée après lancement et passage en vue gauche, puis rechargée par le banc. Capture vérifiée. Mesures : 10 s de chauffe et 30 s de comptage CRTC ; charge hôte non isolée.

| Configuration | Interpréteur FPS | Dynarec FPS |
|---|---:|---:|
| Release | 342,228 | 47,211 |
| Debug | 50,830 | 10,028 |
| DebugOptimized | 317,215 | 51,143 |

## Constat dynarec
Release : 47,211 FPS contre 342,228 FPS en interpréteur (−86,20 %). État initial et empreinte vidéo identiques ; 470 035 entrées natives pendant la fenêtre. La charge hôte n’est pas isolée. Pistes : coût des callbacks et synchronisations du 6502, accès mémoire de la cartographie B+, nombre d’instructions exécutées par entrée ; ces mesures ne déterminent pas encore leur part respective. Aucun correctif appliqué dans cette campagne.

Six passages terminés, processus fermés normalement. Même sauvegarde (SHA-256 514FE0E56598B4ACA0655C13451CCB6C70E0B675BC4150D3F25192F0E16B4A74) et même vidéo initiale dans les six résultats. Builds conservés dans Reference/Debug, Reference/DebugOptimized et Reference/Release. Les écarts de débit ne sont pas une preuve de divergence fonctionnelle ; aucune comparaison finale de PCM ou de contexte à durée émulée fixe n’a été effectuée dans cette campagne FPS.
