namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

// RAM empruntée au SCSP : le consommateur ne la libère pas et ne conserve pas
// son mapping au-delà de la vie de la puce. FetchMask et DataMask décrivent
// les miroirs respectifs des accès instruction et données.
public readonly record struct ScspSoundMemory(Memory<byte> Ram, uint FetchMask, uint DataMask);
