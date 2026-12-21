# BBC Micro Model A — corrections à effectuer

Aucune erreur de compilation propre à la machine dans le nouveau build. Les deux avertissements sont documentés dans [SN7438](../../../../chips/Logic/TexasInstruments/SN74xx/SN7438/Sn7438.Compilation.Corrections.md) et [SH-4](../../../../chips/CPU/Hitachi/SH4/Sh4.Compilation.Corrections.md). Leur présence a été acceptée pour la campagne FPS.


## Pourquoi le passage Debug dynarec s’arrête-t-il pendant la chauffe ?

Le passage du commit `7a1a4323e` échoue avec `Invalid intermediate representation` avant la mesure. La sortie avant lecture mémoire du frontend 6502 est marquée comme si l’effet avait déjà eu lieu. Le problème et le code proposé sont décrits dans [le document 6502](../../../../chips/CPU/MOS/Mos6502/Mos6502.Compilation.Corrections.md).

Aucune modification de la machine ou du moteur commun n’est proposée pour contourner ce rejet. La correction du frontend 6502 et les deux corrections d’avertissements sont appliquées. Les passages suivants attendent un nouveau build ; la case Debug dynarec reste vide.
