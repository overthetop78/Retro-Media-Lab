namespace RetroMediaLab.MediaEngine.Constants;

/// <summary>
/// Fournit les extensions de fichiers d’images disque reconnues, lues ou produites par <c>RetroMediaLab.MediaEngine</c>.
/// </summary>
public static class DiskImageFileExtensions
{
    public const string Jfd = ".jfd";
    /// <summary>Image de pistes MFM physiques du projet MFM Emulator.</summary>
    public const string Emu = ".emu";
    /// <summary>Extension des fichiers de données des images de disque dur Acorn Winchester.</summary>
    public const string Dat = ".dat";

    /// <summary>Extension des descripteurs de géométrie associés aux images Acorn Winchester.</summary>
    public const string Dsc = ".dsc";

    /// <summary>Extension des conteneurs Apple 2IMG.</summary>
    public const string TwoMg = ".2mg";

    /// <summary>Extension des conteneurs de pistes 86F.</summary>
    public const string I86f = ".86f";

    /// <summary>Extension des images ADF Acorn ou Amiga.</summary>
    public const string Adf = ".adf";

    /// <summary>Extension des images Acorn ADFS au format S de 160 Kio.</summary>
    public const string Ads = ".ads";

    /// <summary>Extension des images Acorn ADFS au format M de 320 Kio.</summary>
    public const string Adm = ".adm";

    /// <summary>Extension des images Acorn ADFS au format L de 640 Kio.</summary>
    public const string Adl = ".adl";
    /// <summary>Extension historique des images brutes ADFS L de 640 Kio.</summary>
    public const string AcornAdfs640 = ".640";
    /// <summary>Extension historique des images DOS Plus de 800 Kio du Master 512.</summary>
    public const string AcornDosPlus800 = ".800";

    /// <summary>Extension des images Atari ATR.</summary>
    public const string Atr = ".atr";

    /// <summary>Extension des images de disquettes Atari protégées ATX.</summary>
    public const string Atx = ".atx";

    /// <summary>Extension des images sectorielles brutes Atari 8 bits.</summary>
    public const string Xfd = ".xfd";

    /// <summary>Extension générique de certaines images binaires brutes.</summary>
    public const string Bin = ".bin";

    /// <summary>Extension des conteneurs SNATCH-IT CP2.</summary>
    public const string Cp2 = ".cp2";

    /// <summary>Extension des images Apple II DOS 3.2 à treize secteurs par piste.</summary>
    public const string D13 = ".d13";

    /// <summary>Extension des images Commodore 1541 D64.</summary>
    public const string D64 = ".d64";

    /// <summary>Extension des images Commodore 1571 D71.</summary>
    public const string D71 = ".d71";

    /// <summary>Extension des images Commodore 1581 D81.</summary>
    public const string D81 = ".d81";

    /// <summary>Extension explicite des conteneurs Apple DiskCopy 4.2.</summary>
    public const string Dc42 = ".dc42";

    /// <summary>Extension des images sectorielles Apple II en ordre DOS.</summary>
    public const string Do = ".do";

    /// <summary>Extension des images BBC DFS double face.</summary>
    public const string Dsd = ".dsd";

    /// <summary>Extension générique DSK partagée par plusieurs formats d’images disque.</summary>
    public const string Dsk = ".dsk";

    /// <summary>Extension des conteneurs CPCEMU DSK étendus.</summary>
    public const string Edsk = ".edsk";

    /// <summary>Extension IMA des images sectorielles compatibles IBM.</summary>
    public const string Ima = ".ima";

    /// <summary>Extension historique des conteneurs Apple DiskCopy.</summary>
    public const string Image = ".image";

    /// <summary>Extension des conteneurs Dave Dunfield ImageDisk.</summary>
    public const string Imd = ".imd";

    /// <summary>Extension des images de pistes HxC Floppy Emulator.</summary>
    public const string Hfe = ".hfe";

    /// <summary>Extension des captures de flux multipistes HxC Stream.</summary>
    public const string HxcStream = ".hxcstream";

    /// <summary>Extension used by raw hard disk images without a container header.</summary>
    public const string Hdd = ".hdd";

    /// <summary>Extension used by raw hard disk files on several emulated systems.</summary>
    public const string Hdf = ".hdf";

    /// <summary>Extension générique IMG partagée par plusieurs formats d’images disque.</summary>
    public const string Img = ".img";

    /// <summary>Extension des conteneurs Atari ST MSA.</summary>
    public const string Msa = ".msa";

    /// <summary>Extension des images de pistes nibblisées Apple II.</summary>
    public const string Nib = ".nib";

    /// <summary>Extension des images sectorielles Apple II en ordre ProDOS.</summary>
    public const string Po = ".po";

    /// <summary>Extension used by QEMU Copy-On-Write version 1 images.</summary>
    public const string Qcow = ".qcow";

    /// <summary>Extension used by QEMU Copy-On-Write version 2 images.</summary>
    public const string Qcow2 = ".qcow2";

    /// <summary>Extension used by headerless raw media images.</summary>
    public const string Raw = ".raw";

    /// <summary>Extension des captures de flux SuperCard Pro.</summary>
    public const string Scp = ".scp";

    /// <summary>Extension des images BBC DFS simple face.</summary>
    public const string Ssd = ".ssd";

    /// <summary>Extension des images sectorielles Atari ST.</summary>
    public const string St = ".st";

    /// <summary>Extension des conteneurs Sydex TeleDisk.</summary>
    public const string Td0 = ".td0";

    /// <summary>Extension des conteneurs Apple WOZ.</summary>
    public const string Woz = ".woz";

    /// <summary>Extension used by Microsoft Virtual Hard Disk images.</summary>
    public const string Vhd = ".vhd";

    /// <summary>Extension used by Microsoft Virtual Hard Disk v2 images.</summary>
    public const string Vhdx = ".vhdx";

    /// <summary>Extension used by VirtualBox Disk Images.</summary>
    public const string Vdi = ".vdi";

    /// <summary>Extension used by VMware virtual disk images and descriptors.</summary>
    public const string Vmdk = ".vmdk";

    /// <summary>Extension used by MAME Compressed Hunks of Data images.</summary>
    public const string Chd = ".chd";

    /// <summary>Extension used by raw optical data track images.</summary>
    public const string Iso = ".iso";

    /// <summary>Extension des images ISO brutes Nintendo GameCube/Wii.</summary>
    public const string Gcm = ".gcm";

    /// <summary>Extension des images de disque Nintendo Wii U non compressées.</summary>
    public const string Wud = ".wud";

    /// <summary>Extension des images de disque Nintendo Wii U indexées.</summary>
    public const string Wux = ".wux";

    /// <summary>Extension used by CUE sheet descriptors.</summary>
    public const string Cue = ".cue";

    /// <summary>Extension used by CloneCD descriptors.</summary>
    public const string Ccd = ".ccd";

    /// <summary>Extension used by CloneCD subchannel data.</summary>
    public const string Sub = ".sub";

    /// <summary>Extension of DiscJuggler optical images.</summary>
    public const string Cdi = ".cdi";

    /// <summary>Extension used by Alcohol media descriptors.</summary>
    public const string Mds = ".mds";

    /// <summary>Extension used by Alcohol media data files.</summary>
    public const string Mdf = ".mdf";

    /// <summary>Extension des descripteurs de pistes optiques Dreamcast GDI.</summary>
    public const string Gdi = ".gdi";

    /// <summary>Extension des fichiers audio Waveform Audio.</summary>
    public const string Wav = ".wav";
    /// <summary>Extension CAS partagée par plusieurs formats d’images de tape.</summary>
    public const string Cas = ".cas";
    /// <summary>Extension des images de tape TZX.</summary>
    public const string Tzx = ".tzx";
    /// <summary>Extension des images de tape Amstrad CPC au format CDT.</summary>
    public const string Cdt = ".cdt";
    /// <summary>Extension des images de tape TSX.</summary>
    public const string Tsx = ".tsx";
    /// <summary>Extension TAP partagée par plusieurs formats d’images de tape.</summary>
    public const string Tap = ".tap";
    /// <summary>Extension des conteneurs Unified Emulator Format, notamment utilisés pour les tapes Acorn.</summary>
    public const string Uef = ".uef";
    /// <summary>Extension des enregistrements de signal tape Compressed Square Wave.</summary>
    public const string Csw = ".csw";

    /// <summary>Extension des cartouches Amstrad Plus/GX4000.</summary>
    public const string Cpr = ".cpr";

    /// <summary>Extension des ROM brutes Amstrad CPC.</summary>
    public const string Rom = ".rom";

    /// <summary>Extension des images de cartouche Nintendo Entertainment System.</summary>
    public const string Nes = ".nes";
    /// <summary>Extension des images de disquette Famicom Disk System.</summary>
    public const string Fds = ".fds";
    /// <summary>Extension SFC des images de cartouche Super Nintendo.</summary>
    public const string Sfc = ".sfc";
    /// <summary>Extension SMC des images de cartouche Super Nintendo.</summary>
    public const string Smc = ".smc";
    /// <summary>Extension des images de cartouche Nintendo 64 au format N64.</summary>
    public const string N64 = ".n64";
    /// <summary>Extension des images de cartouche Nintendo 64 au format Z64.</summary>
    public const string Z64 = ".z64";
    /// <summary>Extension des images de cartouche Nintendo 64 au format V64.</summary>
    public const string V64 = ".v64";
    /// <summary>Extension des images de cartouche Nintendo Game Boy.</summary>
    public const string Gb = ".gb";
    /// <summary>Extension GBC des images de cartouche Nintendo Game Boy Color.</summary>
    public const string Gbc = ".gbc";
    /// <summary>Extension des images de cartouche Nintendo Game Boy Advance.</summary>
    public const string Gba = ".gba";
    /// <summary>Extension des images de cartouche Nintendo DS.</summary>
    public const string Nds = ".nds";
    /// <summary>Extension des simulations Nintendo Game &amp; Watch.</summary>
    public const string Mgw = ".mgw";
    /// <summary>Extension des images de cartouche Nintendo 3DS.</summary>
    public const string ThreeDs = ".3ds";
    /// <summary>Extension des archives installables Nintendo 3DS au format CIA.</summary>
    public const string Cia = ".cia";
    /// <summary>Extension des exécutables homebrew Nintendo 3DS au format 3DSX.</summary>
    public const string ThreeDsx = ".3dsx";
    /// <summary>Extension des images CCI Nintendo 3DS.</summary>
    public const string Cci = ".cci";
    /// <summary>Extension des images CXI Nintendo 3DS.</summary>
    public const string Cxi = ".cxi";
    /// <summary>Extension des exécutables AXF Nintendo 3DS.</summary>
    public const string Axf = ".axf";
    /// <summary>Extension des exécutables ELF Nintendo 3DS.</summary>
    public const string Elf = ".elf";
    /// <summary>Extension des contenus APP Nintendo 3DS.</summary>
    public const string App = ".app";
    /// <summary>Extension des ROM Sega Master System.</summary>
    public const string Sms = ".sms";
    /// <summary>Extension SG des ROM Sega SG-1000.</summary>
    public const string Sg = ".sg";
    /// <summary>Extension des ROM SG-1000 et Sega My Card.</summary>
    public const string Mv = ".mv";
    /// <summary>Extension MD des ROM Sega Mega Drive.</summary>
    public const string Md = ".md";
    /// <summary>Extension des ROM Mega Drive au format MDX.</summary>
    public const string Mdx = ".mdx";
    /// <summary>Extension des ROM Mega Drive issues des distributions Sega Classics.</summary>
    public const string Sgd = ".sgd";
    /// <summary>Extension des ROM Mega Drive au format SMD.</summary>
    public const string Smd = ".smd";
    /// <summary>Extension des ROM Mega Drive au format BMS.</summary>
    public const string Bms = ".bms";
    /// <summary>Extension des ROM Mega Drive au format 68K.</summary>
    public const string SixtyEightK = ".68k";
    /// <summary>Extension GEN des ROM Sega Mega Drive.</summary>
    public const string Gen = ".gen";
    /// <summary>Extension des ROM Sega Game Gear.</summary>
    public const string Gg = ".gg";
    /// <summary>Extension des ROM Sega 32X.</summary>
    public const string ThirtyTwoX = ".32x";
    /// <summary>Extension des ROM Atari 2600.</summary>
    public const string A26 = ".a26";
    /// <summary>Extension des ROM Atari 5200.</summary>
    public const string A52 = ".a52";
    /// <summary>Extension des ROM Atari 7800.</summary>
    public const string A78 = ".a78";
    /// <summary>Extension des ROM NEC PC Engine.</summary>
    public const string Pce = ".pce";
    /// <summary>Extension des ROM NEC SuperGrafx.</summary>
    public const string Sgx = ".sgx";
    /// <summary>Extension des ROM Nintendo Virtual Boy.</summary>
    public const string Vb = ".vb";
    /// <summary>Extension des ROM Bandai WonderSwan.</summary>
    public const string Ws = ".ws";
    /// <summary>Extension des ROM Bandai WonderSwan Color.</summary>
    public const string Wsc = ".wsc";
    /// <summary>Extension CGB des ROM Nintendo Game Boy Color.</summary>
    public const string Cgb = ".cgb";

    /// <summary>Extension des fichiers Creative Voice.</summary>
    public const string Voc = ".voc";

    /// <summary>Extension des fichiers audio MPEG Audio Layer III.</summary>
    public const string Mp3 = ".mp3";
    public const string Ogg = ".ogg";
    /// <summary>Extension des fichiers audio Free Lossless Audio Codec.</summary>
    public const string Flac = ".flac";
    /// <summary>Extension des fichiers audio Advanced Audio Coding.</summary>
    public const string Aac = ".aac";
    /// <summary>Extension des conteneurs MPEG-4 destinés à l’audio.</summary>
    public const string M4a = ".m4a";
    /// <summary>Extension des fichiers Windows Media Audio.</summary>
    public const string Wma = ".wma";
}
