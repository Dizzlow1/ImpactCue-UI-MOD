using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal sealed class WeaponIconDefinition
    {
        internal readonly string Key;
        internal readonly string ResourceName;
        internal readonly string[] TemplateIds;
        internal readonly string[] Aliases;
        internal Texture2D Texture;
        internal bool LoadAttempted;
        internal Rect VisibleUv = new Rect(0f, 0f, 1f, 1f);
        internal float VisibleAspect = 1f;

        internal WeaponIconDefinition(string key, string resourceName, string[] templateIds, string[] aliases)
        {
            Key = key;
            ResourceName = resourceName;
            TemplateIds = templateIds ?? Array.Empty<string>();
            Aliases = aliases ?? Array.Empty<string>();
        }
    }

    internal static class WeaponIconRegistry
    {
        private const int MaxEmbeddedImageBytes = 2 * 1024 * 1024;
        private static readonly Dictionary<string, WeaponIconDefinition> ByTemplateId =
            new Dictionary<string, WeaponIconDefinition>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, WeaponIconDefinition> ByAlias =
            new Dictionary<string, WeaponIconDefinition>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, WeaponIconDefinition> ResolvedNameCache =
            new Dictionary<string, WeaponIconDefinition>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<int, WeaponIconDefinition> LoadedByTextureId =
            new Dictionary<int, WeaponIconDefinition>();
        private static readonly Dictionary<string, Texture2D> LoadedByResourceName =
            new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private static readonly Assembly ResourceAssembly = typeof(WeaponIconRegistry).Assembly;
        private const int ResolvedNameCacheSoftLimit = 512;

        private static bool _initialized;
        private static readonly WeaponIconDefinition[] Definitions =
        {
            D("mosin_infantry", "ImpactCue.WeaponIcons.Mosin.png",
                new[] { "5bfd297f0db834001a669119" }, "Mosin Infantry", "Mosin 7.62x54R bolt-action rifle (Infantry)", "Mosin (Infantry)"),
            D("rpk16", "ImpactCue.WeaponIcons.RPK16.png",
                new[] { "5beed0f50db834001c062b12" }, "RPK-16", "RPK16", "RPK-16 5.45x39 light machine gun"),
            D("saiga12k", "ImpactCue.WeaponIcons.Saiga12K.png",
                new[] { "576165642459773c7a400233" }, "Saiga-12K", "Saiga12K", "Saiga-12K 12ga semi-automatic shotgun", "Saiga-12K ver.10"),
            D("pp9klin", "ImpactCue.WeaponIcons.PP9Klin.png",
                new[] { "57f4c844245977379d5c14d1" }, "PP-9", "PP9", "Klin", "PP-9 Klin", "PP-9 Klin 9x18PMM submachine gun"),
            D("type20", "ImpactCue.WeaponIcons.Type20.png",
                new[] { "6a3bffbebc377285900b85cf" }, "Type 20", "Howa Type 20", "Howa Type 20 5.56x45 assault rifle"),
            D("pm", "ImpactCue.WeaponIcons.PM.png",
                new[] { "5448bd6b4bdc2dfc2f8b4569" }, "PM", "Makarov PM", "PM 9x18PM pistol"),
            D("mdr762", "ImpactCue.WeaponIcons.MDR762.png",
                new[] { "5dcbd56fdbd3d91b3e5468d5" }, "MDR 7.62", "MDR 7.62x51", "DT MDR 7.62", "Desert Tech MDR 7.62x51", "MDR 7.62x51 assault rifle"),
            D("hk416a5", "ImpactCue.WeaponIcons.HK416A5.png",
                new[] { "5bb2475ed4351e00853264e3" }, "HK 416A5", "HK416A5", "HK 416", "HK 416A5 5.56x45 assault rifle"),
            D("sig_mcx", "ImpactCue.WeaponIcons.SIGMCX.png",
                new[] { "5fbcc1d9016cce60e8341ab3" }, "SIG MCX", "MCX", "MCX .300 BLK", "SIG MCX .300 Blackout", "SIG MCX .300 Blackout assault rifle"),
            D("mk47_mutant", "ImpactCue.WeaponIcons.Mk47Mutant.png",
                new[] { "606587252535c57a13424cfd" }, "Mk47", "Mk47 Mutant", "CMMG Mk47 Mutant", "CMMG Mk47 Mutant 7.62x39 assault rifle"),
            D("hk_g36", "ImpactCue.WeaponIcons.HKG36.png",
                new[] { "623063e994fc3f7b302a9696" }, "G36", "HK G36", "HK G36 5.56x45 assault rifle"),
            D("scar_l", "ImpactCue.WeaponIcons.SCARL.png",
                new[] { "6184055050224f204c1da540", "618428466ef05c2ce828f218" }, "SCAR-L", "Mk 16", "Mk16", "FN SCAR-L", "SCAR-L 5.56x45 assault rifle", "SCAR-L 5.56x45 assault rifle (FDE)"),
            D("rd704", "ImpactCue.WeaponIcons.RD704.png",
                new[] { "628a60ae6b1d481ff772e9c8" }, "RD-704", "RD704", "Rifle Dynamics RD-704", "Rifle Dynamics RD-704 7.62x39 assault rifle"),
            D("velociraptor", "ImpactCue.WeaponIcons.Velociraptor.png",
                new[] { "674d6121c09f69dfb201a888" }, "Velociraptor", "Velociraptor .300 BLK", "Aklys Defense Velociraptor", "Aklys Defense Velociraptor .300 Blackout assault rifle"),
            D("scar_h_x17", "ImpactCue.WeaponIcons.SCARHX17.png",
                new[] { "676176d362e0497044079f4c" }, "X-17", "X17", "SCAR-H X-17", "FN SCAR-H X-17", "FN SCAR-H X-17 7.62x51 assault rifle"),
            D("p226r", "ImpactCue.WeaponIcons.P226R.png",
                new[] { "56d59856d2720bd8418b456a" }, "P226R", "SIG P226R", "SIG P226R 9x19 pistol"),
            D("pb", "ImpactCue.WeaponIcons.PB.png",
                new[] { "56e0598dd2720bb5668b45a6" }, "PB", "PB 9x18PM", "PB 9x18PM silenced pistol"),
            D("tt33", "ImpactCue.WeaponIcons.TT33.png",
                new[] { "571a12c42459771f627b58a0" }, "TT", "TT-33", "Tokarev TT-33", "TT-33 7.62x25 TT pistol"),
            D("mp443_grach", "ImpactCue.WeaponIcons.MP443Grach.png",
                new[] { "576a581d2459771e7b1bc4f1" }, "MP-443", "MP-443 Grach", "Grach", "Yarygin MP-443 Grach", "Yarygin MP-443 Grach 9x19 pistol"),
            D("sr1mp", "ImpactCue.WeaponIcons.SR1MP.png",
                new[] { "59f98b4986f7746f546d2cef" }, "SR-1MP", "SR1MP", "Gyurza", "Serdyukov SR-1MP Gyurza", "Serdyukov SR-1MP Gyurza 9x21 pistol"),
            D("aps", "ImpactCue.WeaponIcons.APS.png",
                new[] { "5a17f98cfcdbcb0980087290" }, "APS", "Stechkin APS", "Stechkin APS 9x18PM machine pistol"),
            D("five_seven", "ImpactCue.WeaponIcons.FiveSeven.png",
                new[] { "5d3eb3b0a4b93615055e84d2", "5d67abc1a4b93614ec50137f" }, "FN 5-7", "FN 5-7 FDE", "Five-seveN", "FiveSeven", "Five-seveN MK2", "FN Five-seveN MK2", "FN Five-seveN MK2 5.7x28 pistol", "FN Five-seveN MK2 5.7x28 pistol (FDE)"),
            D("pl15", "ImpactCue.WeaponIcons.PL15.png",
                new[] { "602a9740da11d6478d5a06dc" }, "PL-15", "PL15", "Lebedev PL-15", "PL-15 9x19 pistol"),
            D("rhino200ds", "ImpactCue.WeaponIcons.Rhino200DS.png",
                new[] { "624c2e8614da335f1e034d8c" }, "CR 200DS", "Rhino 200DS", "Chiappa Rhino 200DS", "Chiappa Rhino 200DS 9x19 revolver"),
            D("rhino50ds", "ImpactCue.WeaponIcons.Rhino50DS.png",
                new[] { "61a4c8884f95bc3b2c5dc96f" }, "CR 50DS", "Rhino 50DS", "Chiappa Rhino 50DS", "Chiappa Rhino 50DS .357 revolver"),
            D("deagle_l5_357", "ImpactCue.WeaponIcons.DesertEagleL5357.png",
                new[] { "669fa409933e898cce0c2166" }, "Desert Eagle L5 .357", "DE L5 .357", "Magnum Research Desert Eagle L5 .357", "Magnum Research Desert Eagle L5 .357 pistol"),
            D("apb", "ImpactCue.WeaponIcons.APB.png",
                new[] { "5abccb7dd8ce87001773e277" }, "APB", "Stechkin APB", "APB 9x18PM silenced machine pistol", "APB 9x18PM suppressed machine pistol"),
            D("deagle_l5_50", "ImpactCue.WeaponIcons.DesertEagleL550AE.png",
                new[] { "669fa3f88abd2662d80eee77" }, "Desert Eagle L5 .50 AE", "DE L5 .50 AE", "Magnum Research Desert Eagle L5 .50 AE", "Magnum Research Desert Eagle L5 .50 AE pistol"),
            D("deagle_l6_50", "ImpactCue.WeaponIcons.DesertEagleL650AE.png",
                new[] { "669fa39b48fc9f8db6035a0c" }, "Desert Eagle L6 .50 AE", "DE L6 .50 AE", "Magnum Research Desert Eagle L6 .50 AE", "Magnum Research Desert Eagle L6 .50 AE pistol"),
            D("deagle_mkxix_50", "ImpactCue.WeaponIcons.DesertEagleMkXIX50AE.png",
                new[] { "668fe5a998b5ad715703ddd6" }, "Desert Eagle Mk XIX .50 AE", "DE Mk XIX .50 AE", "Desert Eagle Mk XIX", "Magnum Research Desert Eagle Mk XIX .50 AE", "Magnum Research Desert Eagle Mk XIX .50 AE pistol"),
            D("glock17", "ImpactCue.WeaponIcons.Glock17.png",
                new[] { "5a7ae0c351dfba0017554310" }, "Glock 17", "Glock17", "G17", "Glock 17 9x19 pistol"),
            D("glock18c", "ImpactCue.WeaponIcons.Glock18C.png",
                new[] { "5b1fa9b25acfc40018633c01" }, "Glock 18C", "Glock18C", "G18C", "Glock 18C 9x19 machine pistol"),
            D("glock19x", "ImpactCue.WeaponIcons.Glock19X.png",
                new[] { "63088377b5cd696784087147" }, "Glock 19X", "Glock19X", "G19X", "Glock 19X 9x19 pistol"),
            D("hk_usp", "ImpactCue.WeaponIcons.HKUSP.png",
                new[] { "6193a720f8ee7e52e42109ed" }, "HK USP", "USP", "USP .45", "HK USP .45 ACP", "HK USP .45 ACP pistol"),
            D("m1911a1", "ImpactCue.WeaponIcons.M1911A1.png",
                new[] { "5e81c3cbac2bb513793cdc75" }, "M1911A1", "M1911", "Colt M1911A1", "Colt M1911A1 .45 ACP pistol"),
            D("m45a1", "ImpactCue.WeaponIcons.M45A1.png",
                new[] { "5f36a0e5fbf956000b716b65" }, "M45A1", "Colt M45A1", "Colt M45A1 .45 ACP pistol"),
            D("m9a3", "ImpactCue.WeaponIcons.M9A3.png",
                new[] { "5cadc190ae921500103bb3b6" }, "M9A3", "Beretta M9A3", "Beretta M9A3 9x19 pistol", "M9A3 9x19 pistol"),
            D("mp133", "ImpactCue.WeaponIcons.MP133.png",
                new[] { "54491c4f4bdc2db1078b4568" }, "MP-133", "MP133", "MP-133 12ga", "MP-133 12ga pump-action shotgun"),
            D("mp153", "ImpactCue.WeaponIcons.MP153.png",
                new[] { "56dee2bdd2720bc8328b4567" }, "MP-153", "MP153", "MP-153 12ga", "MP-153 12ga semi-auto shotgun", "MP-153 12ga semi-automatic shotgun"),
            D("mp155", "ImpactCue.WeaponIcons.MP155.png",
                new[] { "606dae0ab0e443224b421bb7" }, "MP-155", "MP155", "MP-155 12ga", "MP-155 12ga semi-automatic shotgun"),
            D("mts25512", "ImpactCue.WeaponIcons.MTs25512.png",
                new[] { "60db29ce99594040e04c4a27" }, "MTs-255-12", "MTs25512", "MTs-255-12 12ga shotgun"),
            D("m870", "ImpactCue.WeaponIcons.M870.png",
                new[] { "5a7828548dc32e5a9c28b516" }, "M870", "Remington M870", "Remington Model 870", "Remington Model 870 12ga pump-action shotgun"),
            D("m590a1", "ImpactCue.WeaponIcons.M590A1.png",
                new[] { "5e870397991fd70db46995c8" }, "590A1", "M590A1", "Mossberg 590A1", "Mossberg 590A1 12ga pump-action shotgun"),
            D("benelli_m3", "ImpactCue.WeaponIcons.BenelliM3.png",
                new[] { "6259b864ebedf17603599e88" }, "M3 Super 90", "Benelli M3", "Benelli M3 Super 90", "Benelli M3 Super 90 12ga dual-mode shotgun"),
            D("mp43_1c", "ImpactCue.WeaponIcons.MP43_1C.png",
                new[] { "5580223e4bdc2d1c128b457f" }, "MP-43-1C", "MP43-1C", "MP-43-1C 12ga double-barrel shotgun"),
            D("toz106", "ImpactCue.WeaponIcons.TOZ106.png",
                new[] { "5a38e6bac4a2826c6e06d79b" }, "TOZ-106", "TOZ106", "TOZ-106 20ga bolt-action shotgun"),
            D("ks23m", "ImpactCue.WeaponIcons.KS23M.png",
                new[] { "5e848cc2988a8701445df1e8" }, "KS-23M", "KS23M", "TOZ KS-23M", "TOZ KS-23M 23x75mm pump-action shotgun"),
            D("mp43_sawedoff", "ImpactCue.WeaponIcons.MP43SawedOff.png",
                new[] { "64748cb8de82c85eaf0a273a" }, "MP-43 Sawed-off", "MP43 Sawed-off", "Sawed-off", "MP-43 12ga sawed-off double-barrel shotgun"),
            D("aa12_gen1", "ImpactCue.WeaponIcons.AA12Gen1.png",
                new[] { "66ffa9b66e19cc902401c5e8" }, "AA-12 Gen 1", "AA12 Gen 1", "MPS Auto Assault-12 Gen 1", "MPS Auto Assault-12 Gen 1 12ga automatic shotgun"),
            D("aa12_gen2", "ImpactCue.WeaponIcons.AA12Gen2.png",
                new[] { "67124dcfa3541f2a1f0e788b" }, "AA-12 Gen 2", "AA12 Gen 2", "MPS Auto Assault-12 Gen 2", "MPS Auto Assault-12 Gen 2 12ga automatic shotgun"),
            D("mp18", "ImpactCue.WeaponIcons.MP18.png",
                new[] { "61f7c9e189e6fb1a5e3ea78d" }, "MP-18", "MP18", "MP-18 7.62x54R", "MP-18 7.62x54R single-shot rifle"),
            D("rpd", "ImpactCue.WeaponIcons.RPD.png",
                new[] { "6513ef33e06849f06c0957ca" }, "RPD", "Degtyarev RPD", "Degtyarev RPD 7.62x39 machine gun"),
            D("rpdn", "ImpactCue.WeaponIcons.RPDN.png",
                new[] { "65268d8ecb944ff1e90ea385" }, "RPDN", "Degtyarev RPDN", "Degtyarev RPDN 7.62x39 machine gun"),
            D("pkm", "ImpactCue.WeaponIcons.PKM.png",
                new[] { "64637076203536ad5600c990" }, "PKM", "Kalashnikov PKM", "Kalashnikov PKM 7.62x54R machine gun"),
            D("pkp", "ImpactCue.WeaponIcons.PKP.png",
                new[] { "64ca3d3954fc657e230529cc" }, "PKP", "PKP Pecheneg", "Kalashnikov PKP", "Kalashnikov PKP 7.62x54R infantry machine gun"),
            D("m60e6", "ImpactCue.WeaponIcons.M60E6.png",
                new[] { "661ceb1b9311543c7104149b" }, "M60E6", "U.S. Ordnance M60E6", "U.S. Ordnance M60E6 7.62x51 light machine gun"),
            D("m60e4", "ImpactCue.WeaponIcons.M60E4.png",
                new[] { "65fb023261d5829b2d090755" }, "M60E4", "Mk 43 Mod 1", "U.S. Ordnance M60E4", "U.S. Ordnance M60E4 7.62x51 light machine gun"),
            D("m4a1", "ImpactCue.WeaponIcons.M4A1.png",
                new[] { "5447a9cd4bdc2dbd208b4567" }, "M4A1", "Colt M4A1", "Colt M4A1 5.56x45 assault rifle"),
            D("adar215", "ImpactCue.WeaponIcons.ADAR215.png",
                new[] { "5c07c60e0db834002330051f" }, "ADAR 2-15", "ADAR2-15", "ADAR 2-15 5.56x45 carbine"),
            D("tx15", "ImpactCue.WeaponIcons.TX15DML.png",
                new[] { "5d43021ca4b9362eab4b5e25" }, "TX-15 DML", "TX15 DML", "Lone Star TX-15 DML", "Lone Star TX-15 DML 5.56x45 carbine"),
            D("mcx_spear", "ImpactCue.WeaponIcons.MCXSPEAR.png",
                new[] { "65290f395ae2ae97b80fdf2d" }, "SIG MCX SPEAR", "MCX SPEAR", "SIG MCX SPEAR 6.8x51 assault rifle"),
            D("vpo136", "ImpactCue.WeaponIcons.VPO136.png",
                new[] { "59e6152586f77473dc057aa1" }, "VPO-136", "VPO136", "Molot VPO-136", "Molot VPO-136 Vepr-KM 7.62x39 carbine"),
            D("vpo209", "ImpactCue.WeaponIcons.VPO209.png",
                new[] { "59e6687d86f77411d949b251" }, "VPO-209", "VPO209", "Molot Arms VPO-209", "Molot Arms VPO-209 .366 TKM carbine"),
            D("saiga9", "ImpactCue.WeaponIcons.Saiga9.png",
                new[] { "59f9cabd86f7743a10721f46" }, "Saiga-9", "Saiga9", "Saiga-9 9x19", "Saiga-9 9x19 carbine"),
            D("radian_model1", "ImpactCue.WeaponIcons.RadianModel1.png",
                new[] { "6895bb82c4519957df062f82" }, "Radian Model 1", "Radian Model 1 FA", "Radian Weapons Model 1", "Radian Weapons Model 1 FA 5.56x45 assault rifle"),
            D("qbz191", "ImpactCue.WeaponIcons.QBZ191.png",
                new[] { "69f9ebbcaae020b0db02f65d" }, "QBZ-191", "QBZ191", "Norinco QBZ-191", "Norinco QBZ-191 5.8x42 assault rifle"),
            D("sr25", "ImpactCue.WeaponIcons.SR25.png",
                new[] { "5df8ce05b11454561e39243b" }, "SR-25", "SR25", "Knight Armament SR-25", "Knight Armament Company SR-25 7.62x51 marksman rifle"),
            D("rsass", "ImpactCue.WeaponIcons.RSASS.png",
                new[] { "5a367e5dc4a282000e49738f" }, "RSASS", "Remington RSASS", "Remington R11 RSASS", "Remington R11 RSASS 7.62x51 marksman rifle"),
            D("m1a", "ImpactCue.WeaponIcons.M1A.png",
                new[] { "5aafa857e5b5b00018480968" }, "M1A", "Springfield M1A", "Springfield Armory M1A", "Springfield Armory M1A 7.62x51 rifle"),
            D("svds", "ImpactCue.WeaponIcons.SVDS.png",
                new[] { "5c46fbd72e2216398b5a8c9c" }, "SVDS", "SVD-S", "SVD-S 7.62x54R", "SVDS 7.62x54R sniper rifle"),
            D("svt40", "ImpactCue.WeaponIcons.SVT40.png",
                new[] { "643ea5b23db6f9f57107d9fd" }, "SVT-40", "SVT40", "Tokarev SVT-40", "Tokarev SVT-40 7.62x54R rifle"),
            D("avt40", "ImpactCue.WeaponIcons.AVT40.png",
                new[] { "6410733d5dd49d77bd07847e" }, "AVT-40", "AVT40", "Tokarev AVT-40", "Tokarev AVT-40 7.62x54R automatic rifle"),
            D("sks", "ImpactCue.WeaponIcons.SKS.png",
                new[] { "574d967124597745970e7c94" }, "SKS", "Simonov SKS", "Simonov SKS 7.62x39 carbine"),
            D("op_sks", "ImpactCue.WeaponIcons.OPSKS.png",
                new[] { "587e02ff24597743df3deaeb" }, "OP-SKS", "OPSKS", "Molot OP-SKS", "Molot Arms Simonov OP-SKS 7.62x39 carbine"),
            D("vpo101", "ImpactCue.WeaponIcons.VPO101.png",
                new[] { "5c501a4d2e221602b412b540" }, "VPO-101", "VPO101", "Vepr-Hunter", "Molot Arms VPO-101 Vepr-Hunter 7.62x51 carbine"),
            D("vpo215", "ImpactCue.WeaponIcons.VPO215.png",
                new[] { "5de652c31b7e3716273428be" }, "VPO-215", "VPO215", "Gornostay", "Molot Arms VPO-215 Gornostay .366 TKM bolt-action rifle"),
            D("t5000", "ImpactCue.WeaponIcons.T5000M.png",
                new[] { "5df24cf80dee1b22f862e9bc" }, "T-5000", "T-5000M", "ORSIS T-5000M", "ORSIS T-5000M 7.62x51 bolt-action sniper rifle"),
            D("dvl10", "ImpactCue.WeaponIcons.DVL10.png",
                new[] { "588892092459774ac91d4b11" }, "DVL-10", "DVL10", "Lobaev DVL-10", "Lobaev Arms DVL-10 7.62x51 bolt-action sniper rifle"),
            D("m700", "ImpactCue.WeaponIcons.M700.png",
                new[] { "5bfea6e90db834001b7347f3" }, "M700", "Remington M700", "Remington Model 700", "Remington Model 700 7.62x51 bolt-action sniper rifle"),
            D("sv98", "ImpactCue.WeaponIcons.SV98.png",
                new[] { "55801eed4bdc2d89578b4588" }, "SV-98", "SV98", "Izhmash SV-98", "Izhmash SV-98 7.62x54R bolt-action sniper rifle"),
            D("mosin_sniper", "ImpactCue.WeaponIcons.Mosin.png",
                new[] { "5ae08f0a5acfc408fb1398a1" }, "Mosin Sniper", "Mosin 7.62x54R bolt-action rifle (Sniper)", "Mosin (Sniper)"),
            D("rfb", "ImpactCue.WeaponIcons.RFB.png",
                new[] { "5f2a9575926fd9352339381f" }, "RFB", "Kel-Tec RFB", "Kel-Tec RFB 7.62x51 rifle"),
            D("g28", "ImpactCue.WeaponIcons.G28.png",
                new[] { "6176aca650224f204c1da3fb" }, "G28", "HK G28", "Heckler & Koch G28", "HK G28 7.62x51 marksman rifle"),
            D("mk18_mjolnir", "ImpactCue.WeaponIcons.Mk18Mjolnir.png",
                new[] { "5fc22d7c187fea44d52eda44" }, "Mk-18", "Mk18", "Mk-18 Mjölnir", "Mk-18 Mjolnir", "SWORD International Mk-18 .338 LM marksman rifle"),
            D("vss_vintorez", "ImpactCue.WeaponIcons.VSSVintorez.png",
                new[] { "57838ad32459774a17445cd2" }, "VSS", "VSS Vintorez", "Vintorez", "VSS Vintorez 9x39 special sniper rifle"),
            D("sig_mpx", "ImpactCue.WeaponIcons.SIGMPX.png",
                new[] { "58948c8e86f77409493f7266" }, "MPX", "SIG MPX", "SIG Sauer MPX", "SIG MPX 9x19 submachine gun"),
            D("hk_mp5", "ImpactCue.WeaponIcons.HKMP5.png",
                new[] { "5926bb2186f7744b1c6c6e60" }, "MP5", "HK MP5", "Heckler & Koch MP5", "HK MP5 9x19 submachine gun", "HK MP5 9x19 submachine gun (Navy 3 Round Burst)"),
            D("hk_mp5k_n", "ImpactCue.WeaponIcons.HKMP5KN.png",
                new[] { "5d2f0d8048f0356c925bc3b0" }, "MP5K-N", "MP5K", "HK MP5K-N", "HK MP5K", "HK MP5K 9x19 submachine gun"),
            D("hk_mp7a1", "ImpactCue.WeaponIcons.HKMP7A1.png",
                new[] { "5ba26383d4351e00334c93d9" }, "MP7A1", "HK MP7A1", "Heckler & Koch MP7A1", "HK MP7A1 4.6x30 submachine gun"),
            D("hk_mp7a2", "ImpactCue.WeaponIcons.HKMP7A2.png",
                new[] { "5bd70322209c4d00d7167b8f" }, "MP7A2", "HK MP7A2", "Heckler & Koch MP7A2", "HK MP7A2 4.6x30 submachine gun"),
            D("fn_p90", "ImpactCue.WeaponIcons.FNP90.png",
                new[] { "5cc82d76e24e8d00134b4b83" }, "P90", "FN P90", "FN P90 5.7x28 submachine gun"),
            D("kriss_vector_9x19", "ImpactCue.WeaponIcons.KRISSVector9x19.png",
                new[] { "5fc3f2d5900b1d5091531e57" }, "Vector 9x19", "KRISS Vector 9x19", "KRISS Vector Gen.2 9x19", "TDI KRISS Vector Gen.2 9x19 submachine gun"),
            D("kriss_vector_45", "ImpactCue.WeaponIcons.KRISSVector45ACP.png",
                new[] { "5fb64bc92b1b027b1f50bcf2" }, "Vector .45ACP", "Vector .45 ACP", "KRISS Vector .45 ACP", "KRISS Vector Gen.2 .45 ACP", "TDI KRISS Vector Gen.2 .45 ACP submachine gun"),
            D("hk_ump_45", "ImpactCue.WeaponIcons.HKUMP45.png",
                new[] { "5fc3e272f8b6a877a729eac5" }, "UMP 45", "UMP .45", "HK UMP", "HK UMP .45", "HK UMP .45 ACP submachine gun"),
            D("pp19_vityaz", "ImpactCue.WeaponIcons.PP1901Vityaz.png",
                new[] { "59984ab886f7743e98271174" }, "PP-19-01", "PP-19-01 Vityaz", "PP-19-01 Vityaz-SN", "Vityaz-SN", "PP-19-01 Vityaz 9x19 submachine gun"),
            D("pp91_kedr", "ImpactCue.WeaponIcons.PP91Kedr.png",
                new[] { "57d14d2524597714373db789" }, "PP-91", "PP-91 Kedr", "Kedr", "PP-91 Kedr 9x18PM submachine gun"),
            D("pp9101_kedrb", "ImpactCue.WeaponIcons.PP9101KedrB.png",
                new[] { "57f3c6bd24597738e730fa2f" }, "PP-91-01", "PP-91-01 Kedr-B", "Kedr-B", "PP-91-01 Kedr-B 9x18PM submachine gun"),
            D("ppsh41", "ImpactCue.WeaponIcons.PPSh41.png",
                new[] { "5ea03f7400685063ec28bfa8" }, "PPSh-41", "PPSH-41", "PPSh41", "PPSh-41 7.62x25 submachine gun", "Shpagin PPSh-41"),
            D("sr2m_veresk", "ImpactCue.WeaponIcons.SR2M.png",
                new[] { "62e14904c2699c0ec93adc47" }, "SR-2M", "SR2M", "SR-2M Veresk", "SR2M Veresk", "SR-2M Veresk 9x21 submachine gun", "CP-2M Veresk", "СР-2М Вереск"),
            D("kbp_9a91", "ImpactCue.WeaponIcons.9A91.png",
                new[] { "644674a13d52156624001fbc" }, "9A-91", "9A91", "KBP 9A-91", "KBP 9A-91 9x39 compact assault rifle"),
            D("mp9", "ImpactCue.WeaponIcons.MP9.png",
                new[] { "5e00903ae9dc277128008b87" }, "MP9", "B&T MP9", "B&T MP9 9x19 submachine gun", "Brugger & Thomet MP9", "Brügger & Thomet MP9"),
            D("mp9n", "ImpactCue.WeaponIcons.MP9N.png",
                new[] { "5de7bd7bfd6b4e6e2276dc25" }, "MP9-N", "MP9N", "B&T MP9-N", "B&T MP9-N 9x19 submachine gun", "Brugger & Thomet MP9-N", "Brügger & Thomet MP9-N"),
            D("stm9_gen2", "ImpactCue.WeaponIcons.STM9Gen2.png",
                new[] { "60339954d62c9b14ed777c06" }, "STM-9", "STM9", "STM-9 Gen.2", "STM-9 Gen2", "Soyuz-TM STM-9 Gen.2", "Soyuz-TM STM-9 Gen.2 9x19 carbine"),
            D("iwi_uzi", "ImpactCue.WeaponIcons.UZI.png",
                new[] { "66992b349950f5f4cd06029f" }, "UZI", "IWI UZI", "IWI UZI 9x19 submachine gun", "Israel Weapon Industries UZI"),
            D("iwi_uzi_pro", "ImpactCue.WeaponIcons.UZIPro.png",
                new[] { "6680304edadb7aa61d00cef0" }, "UZI PRO Pistol", "UZI PRO", "IWI UZI PRO", "IWI UZI PRO Pistol", "IWI UZI PRO Pistol 9x19 submachine gun", "UPP9S"),
            D("sa58", "ImpactCue.WeaponIcons.SA58.png",
                new[] { "5b0bbe4e5acfc40dc528a72d" }, "SA-58", "SA58", "DS Arms SA-58", "DS Arms SA58 7.62x51 assault rifle"),
            D("mdr556", "ImpactCue.WeaponIcons.MDR556.png",
                new[] { "5c488a752e221602b412af63" }, "MDR 5.56", "MDR556", "DT MDR 5.56", "Desert Tech MDR 5.56x45", "Desert Tech MDR 5.56x45 assault rifle"),
            D("axmc", "ImpactCue.WeaponIcons.AXMC.png",
                new[] { "627e14b21713922ded6f2c15" }, "AXMC", "AI AXMC", "Accuracy International AXMC", "Accuracy International AXMC .338 LM bolt-action sniper rifle"),
            D("asval", "ImpactCue.WeaponIcons.ASVAL.png",
                new[] { "57c44b372459772d2b39b8ce" }, "AS VAL", "ASVAL", "AS VAL 9x39 assault rifle"),
            D("ak101", "ImpactCue.WeaponIcons.AK101.png",
                new[] { "5ac66cb05acfc40198510a10" }, "AK-101", "AK101", "Kalashnikov AK-101", "Kalashnikov AK-101 5.56x45 assault rifle"),
            D("ak102", "ImpactCue.WeaponIcons.AK102.png",
                new[] { "5ac66d015acfc400180ae6e4" }, "AK-102", "AK102", "Kalashnikov AK-102", "Kalashnikov AK-102 5.56x45 assault rifle"),
            D("ak103", "ImpactCue.WeaponIcons.AK103.png",
                new[] { "5ac66d2e5acfc43b321d4b53" }, "AK-103", "AK103", "Kalashnikov AK-103", "Kalashnikov AK-103 7.62x39 assault rifle"),
            D("ak104", "ImpactCue.WeaponIcons.AK104.png",
                new[] { "5ac66d725acfc43b321d4b60" }, "AK-104", "AK104", "Kalashnikov AK-104", "Kalashnikov AK-104 7.62x39 assault rifle"),
            D("ak105", "ImpactCue.WeaponIcons.AK105.png",
                new[] { "5ac66d9b5acfc4001633997a" }, "AK-105", "AK105", "Kalashnikov AK-105", "Kalashnikov AK-105 5.45x39 assault rifle"),
            D("ak12", "ImpactCue.WeaponIcons.AK12.png",
                new[] { "6499849fc93611967b034949" }, "AK-12", "AK12", "Kalashnikov AK-12", "Kalashnikov AK-12 5.45x39 assault rifle"),
            D("ak545", "ImpactCue.WeaponIcons.AK545.png",
                new[] { "628b5638ad252a16da6dd245" }, "AK-545", "AK545", "SAG AK-545", "Sureshot Armament Group AK-545", "SAG AK-545 5.45x39 carbine"),
            D("ak545_short", "ImpactCue.WeaponIcons.AK545Short.png",
                new[] { "628b9c37a733087d0d7fe84b" }, "AK-545 Short", "AK545 Short", "AK545Short", "SAG AK-545 Short", "Sureshot Armament Group AK-545 Short", "SAG AK-545 Short 5.45x39 carbine"),
            D("ak74", "ImpactCue.WeaponIcons.AK74.png",
                new[] { "5bf3e03b0db834001d2c4a9c" }, "AK-74", "AK74", "Kalashnikov AK-74", "Kalashnikov AK-74 5.45x39 assault rifle"),
            D("ak74m", "ImpactCue.WeaponIcons.AK74M.png",
                new[] { "5ac4cd105acfc40016339859" }, "AK-74M", "AK74M", "Kalashnikov AK-74M", "Kalashnikov AK-74M 5.45x39 assault rifle"),
            D("ak74n", "ImpactCue.WeaponIcons.AK74N.png",
                new[] { "5644bd2b4bdc2d3b4c8b4572" }, "AK-74N", "AK74N", "Kalashnikov AK-74N", "Kalashnikov AK-74N 5.45x39 assault rifle"),
            D("akm", "ImpactCue.WeaponIcons.AKM.png",
                new[] { "59d6088586f774275f37482f" }, "AKM", "Kalashnikov AKM", "Kalashnikov AKM 7.62x39 assault rifle"),
            D("akmn", "ImpactCue.WeaponIcons.AKM.png",
                new[] { "5a0ec13bfcdbcb00165aa685" }, "AKMN", "AKMN 6P1N2", "Kalashnikov AKMN", "Kalashnikov AKMN 7.62x39 assault rifle"),
            D("akms", "ImpactCue.WeaponIcons.AKMS.png",
                new[] { "59ff346386f77477562ff5e2" }, "AKMS", "Kalashnikov AKMS", "Kalashnikov AKMS 7.62x39 assault rifle"),
            D("akmsn", "ImpactCue.WeaponIcons.AKMS.png",
                new[] { "5abcbc27d8ce8700182eceeb" }, "AKMSN", "AKMSN 6P4N2", "Kalashnikov AKMSN", "Kalashnikov AKMSN 7.62x39 assault rifle"),
            D("aks74", "ImpactCue.WeaponIcons.AKS74.png",
                new[] { "5bf3e0490db83400196199af" }, "AKS-74", "AKS74", "Kalashnikov AKS-74", "Kalashnikov AKS-74 5.45x39 assault rifle"),
            D("aks74n", "ImpactCue.WeaponIcons.AKS74N.png",
                new[] { "5ab8e9fcd8ce870019439434" }, "AKS-74N", "AKS74N", "Kalashnikov AKS-74N", "Kalashnikov AKS-74N 5.45x39 assault rifle"),
            D("aks74u", "ImpactCue.WeaponIcons.AKS74U.png",
                new[] { "57dc2fa62459775949412633" }, "AKS-74U", "AKS74U", "Kalashnikov AKS-74U", "Kalashnikov AKS-74U 5.45x39 assault rifle"),
            D("aks74ub", "ImpactCue.WeaponIcons.AKS74UB.png",
                new[] { "5839a40f24597726f856b511" }, "AKS-74UB", "AKS74UB", "Kalashnikov AKS-74UB", "Kalashnikov AKS-74UB 5.45x39 assault rifle"),
            D("aks74un", "ImpactCue.WeaponIcons.AKS74UN.png",
                new[] { "583990e32459771419544dd2" }, "AKS-74UN", "AKS74UN", "Kalashnikov AKS-74UN", "Kalashnikov AKS-74UN 5.45x39 assault rifle"),
            D("ak308", "ImpactCue.WeaponIcons.AK308.png",
                new[] { "689166b6c2d6fa42e7044756" }, "AK-308", "AK308", "Kalashnikov AK-308", "Kalashnikov AK-308 7.62x51 assault rifle"),
            D("ash12", "ImpactCue.WeaponIcons.ASh12.png",
                new[] { "5cadfbf7ae92152ac412eeef" }, "ASh-12", "ASH-12", "ASh12", "ASh-12 12.7x55 assault rifle"),
            D("rsh12", "ImpactCue.WeaponIcons.RSh12.png",
                new[] { "633ec7c2a6918cb895019c6c" }, "RSh-12", "RSh12", "RSh-12 12.7x55", "RSh-12 12.7x55 revolver"),
            D("toy_gun_20x1mm", "ImpactCue.WeaponIcons.ToyGun20x1mm.png",
                new[] { "66015072e9f84d5680039678" }, "20x1mm toy gun", "Toy gun", "Blicky", "20x1mm Blicky"),
            D("aug_a1", "ImpactCue.WeaponIcons.AUGA1.png",
                new[] { "62e7c4fba689e8c9c50dfc38" }, "AUG A1", "Steyr AUG A1", "Steyr AUG A1 5.56x45 assault rifle"),
            D("aug_a3", "ImpactCue.WeaponIcons.AUGA3.png",
                new[] { "63171672192e68c5460cebc5", "6718817435e3cfd9550d2c27" }, "AUG A3", "AUG A3 Black", "Steyr AUG A3", "Steyr AUG A3 5.56x45 assault rifle", "Steyr AUG A3 5.56x45 assault rifle (Black)"),
            D("vsk94", "ImpactCue.WeaponIcons.VSK94.png",
                new[] { "645e0c6b3b381ede770e1cc9" }, "VSK-94", "VSK94", "KBP VSK-94", "KBP VSK-94 9x39 rifle"),
            D("sr3m", "ImpactCue.WeaponIcons.SR3M.png",
                new[] { "651450ce0e00edc794068371" }, "SR-3M", "SR3M", "SR-3M 9x39 compact assault rifle"),
            D("trg_m10", "ImpactCue.WeaponIcons.TRGM10.png",
                new[] { "673cab3e03c6a20581028bc1" }, "TRG M10", "TRGM10", "Sako TRG M10", "Sako TRG M10 .338 LM bolt-action sniper rifle"),
            D("ak50", "ImpactCue.WeaponIcons.AK50.png",
                new[] { "67d0576f29f580ebc10efd08" }, "AK-50", "AK50", "TheAKGuy AK-50", "TheAKGuy AK-50 .50 BMG sniper rifle"),
            D("scar_h", "ImpactCue.WeaponIcons.SCARH.png",
                new[] { "6183afd850224f204c1da514" }, "Mk 17", "Mk17", "SCAR-H", "FN SCAR-H", "FN SCAR-H 7.62x51 assault rifle"),
            D("iwi_uzi_pro_smg", "ImpactCue.WeaponIcons.UZIProSMG.png",
                new[] { "668e71a8dadf42204c032ce1" }, "UZI PRO SMG", "UZIPro SMG", "IWI UZI PRO SMG", "IWI UZI PRO SMG 9x19"),
            D("sp81", "ImpactCue.WeaponIcons.SP81.png",
                new[] { "620109578d82e67e7911abf2" }, "SP-81", "SP81", "ZiD SP-81", "ZiD SP-81 26x75 signal pistol"),
            D("saiga12k_fa", "ImpactCue.WeaponIcons.Saiga12KFA.png",
                new[] { "674fe9a75e51f1c47c04ec23" }, "Saiga-12K FA", "Saiga12K FA", "Saiga-12K Full Auto", "Saiga-12K 12ga automatic shotgun"),
            D("pm_t", "ImpactCue.WeaponIcons.PMT.png",
                new[] { "579204f224597773d619e051" }, "PM (t)", "PM(t)", "Makarov PM (t)", "Makarov PM (t) 9x18PM pistol"),
            D("gp34", "ImpactCue.WeaponIcons.GP34.png",
                new[] { "5648b62b4bdc2d9d488b4585" }, "GP-34", "GP34", "GP-34 underbarrel grenade launcher"),
            D("gp25", "ImpactCue.WeaponIcons.GP25.png",
                new[] { "62e7e7bbe6da9612f743f1e0" }, "GP-25", "GP25", "GP-25 Kostyor", "GP-25 Kostyor 40mm underbarrel grenade launcher"),
            D("m203", "ImpactCue.WeaponIcons.M203.png",
                new[] { "6357c98711fb55120211f7e1" }, "M203", "M203 40mm", "M203 40mm underbarrel grenade launcher"),
            D("m32a1_msgl", "ImpactCue.WeaponIcons.M32A1.png",
                new[] { "6275303a9f372d6ea97f9ec7" }, "M32A1", "M32A1 MSGL", "MSGL", "M32A1 MSGL 40mm grenade launcher"),
            D("fn40gl_mk2", "ImpactCue.WeaponIcons.FN40GL.png",
                new[] { "5e81ebcd8e146c7080625e15", "639af924d0446708ee62294e", "639c3fbbd0446708ee622ee9" }, "FN40GL", "FN40GL Mk2", "FN40GL Mk2 grenade launcher"),
            D("ags30", "ImpactCue.WeaponIcons.AGS30.png",
                new[] { "5d52cc5ba4b9367408500062" }, "AGS-30", "AGS30", "AGS-30 30x29mm automatic grenade launcher"),
            D("nsv_utyos", "ImpactCue.WeaponIcons.NSVUtyos.png",
                new[] { "5cdeb229d7f00c000e7ce174" }, "NSV Utyos", "NSV", "Utyos", "NSV Utyos 12.7x108 heavy machine gun"),
            D("pktm", "ImpactCue.WeaponIcons.PKTM.png",
                new[] { "657857faeff4c850222dff1b" }, "PKTM", "Kalashnikov PKTM", "Kalashnikov PKTM 7.62x54R Modernized Tank Machine Gun"),
            D("er_fulcrum_bayonet", "ImpactCue.WeaponIcons.ERFulcrumBayonet.png",
                new[] { "54491bb74bdc2d09088b4567" }, "ER FULCRUM BAYONET", "ER Fulcrum Bayonet", "FULCRUM BAYONET", "Extrema Ratio Fulcrum Bayonet"),
            D("bars_a2607", "ImpactCue.WeaponIcons.BarsA2607.png",
                new[] { "57e26ea924597715ca604a09", "57e26fc7245977162a14b800" }, "A-2607", "Bars A-2607", "Bars A-2607 knife", "Bars A-2607 Damascus knife", "Bars A-2607 95Kh18 knife"),
            D("red_rebel", "ImpactCue.WeaponIcons.RedRebel.png",
                new[] { "5c0126f40db834002a125382" }, "RedRebel", "Red Rebel", "Red Rebel ice pick"),
            D("kiba_tomahawk", "ImpactCue.WeaponIcons.KibaTomahawk.png",
                new[] { "57cd379a24597778e7682ecf" }, "KATT", "Kiba Arms Tactical Tomahawk", "Kiba Tactical Tomahawk"),
            D("antique_axe", "ImpactCue.WeaponIcons.AntiqueAxe.png",
                new[] { "5bc9c1e2d4351e00367fbcf0" }, "Antique Axe", "Antique axe"),
            D("mpl50", "ImpactCue.WeaponIcons.MPL50.png",
                new[] { "5bead2e00db834001c062938" }, "MPL-50", "MPL50", "MPL-50 entrenching tool", "MPL-50 Entrenching Tool"),
            D("6kh5_bayonet", "ImpactCue.WeaponIcons.6Kh5Bayonet.png",
                new[] { "5bffdc370db834001d23eca8" }, "6Kh5", "6Kh5 Bayonet", "6Kh5 bayonet"),
            D("miller_m2", "ImpactCue.WeaponIcons.MillerM2.png",
                new[] { "5bffdd7e0db834001b734a1a", "68d16e9f2711340d6b0d4786" }, "M-2", "M2", "Miller Bros. Blades M-2 Tactical Sword", "Miller Bros. Blades M-2 tactical sword", "Miller Bros. Blades M-2 Tactical Sword (Brown)"),
            D("crash_axe", "ImpactCue.WeaponIcons.CrashAxe.png",
                new[] { "5bffe7930db834001b734a39" }, "SCA", "Crash Axe", "Crash axe"),
            D("sp8", "ImpactCue.WeaponIcons.SP8.png",
                new[] { "5c010e350db83400232feec7" }, "SP-8", "SP8", "SP-8 survival machete", "SP-8 Survival Machete"),
            D("camper_axe", "ImpactCue.WeaponIcons.CamperAxe.png",
                new[] { "5c012ffc0db834001d23f03f" }, "Camper", "Camper Axe", "Camper axe"),
            D("freeman_crowbar", "ImpactCue.WeaponIcons.FreemanCrowbar.png",
                new[] { "5c07df7f0db834001b73588a" }, "Crowbar", "Freeman Crowbar", "Freeman crowbar"),
            D("cultist_knife", "ImpactCue.WeaponIcons.CultistKnife.png",
                new[] { "5fc64ea372b0dd78d51159dc" }, "Cultist Knife", "Cultist knife", "CultistKnife"),
            D("taiga1", "ImpactCue.WeaponIcons.Taiga1.png",
                new[] { "601948682627df266209af05" }, "Taiga-1", "Taiga1", "UVSR Taiga-1", "UVSR Taiga-1 survival machete"),
            D("sog_voodoo_hawk", "ImpactCue.WeaponIcons.SOGVoodooHawk.png",
                new[] { "63920105a83e15700a00f168" }, "Hawk", "SOG Voodoo Hawk", "SOG Voodoo Hawk tactical tomahawk", "SOG Voodoo Hawk Tactical Tomahawk"),
            D("old_hand_scythe", "ImpactCue.WeaponIcons.OldHandScythe.png",
                new[] { "63495c500c297e20065a08b1" }, "Scythe", "Old hand scythe", "Old Hand Scythe"),
            D("m48_kukri", "ImpactCue.WeaponIcons.M48Kukri.png",
                new[] { "65ca457b4aafb5d7fc0dcb5d" }, "M48 Kukri", "M48 Tactical Kukri", "United Cutlery M48 Tactical Kukri"),
            D("akula", "ImpactCue.WeaponIcons.Akula.png",
                new[] { "674d90b55704568fe60bc8f5" }, "Akula", "Akula Push Dagger", "Akula push dagger"),
            D("apok_twg", "ImpactCue.WeaponIcons.APOKTWG.png",
                new[] { "664a5428d5e33a713b622379" }, "TWG", "APOK Tactical Wasteland Gladius", "Tactical Wasteland Gladius"),
            D("pr_taran", "ImpactCue.WeaponIcons.PRTaran.png",
                new[] { "6540d2162ae6d96b540afcaf" }, "PR-Taran", "PR Taran", "PR-Taran Special Police Baton", "PR-Taran police baton"),
            D("finka", "ImpactCue.WeaponIcons.Finka.png",
                new[] { "68f244ae22c8979ee308f4d8" }, "Finka", "NKVD Finka", "NKVD Finka Knife", "NKVD Finka knife"),
            D("kabar_usmc", "ImpactCue.WeaponIcons.KABARUSMC.png",
                new[] { "6a3935772db31ca1c800fe26" }, "USMC", "KA-BAR USMC Fighter", "KA-BAR USMC Fighter knife", "KA-BAR USMC Fighter Knife"),
            D("jagdkommando", "ImpactCue.WeaponIcons.Jagdkommando.png",
                new[] { "6a39358c658f5889ba050ef3" }, "Jagdkommando", "Microtech Jagdkommando", "Microtech Jagdkommando knife", "Microtech Jagdkommando Knife")
        };

        private static WeaponIconDefinition D(string key, string resourceName, string[] templateIds, params string[] aliases)
        {
            return new WeaponIconDefinition(key, resourceName, templateIds, aliases);
        }

        internal static void Initialize()
        {
            if (_initialized)
                return;

            ByTemplateId.Clear();
            ByAlias.Clear();
            for (var i = 0; i < Definitions.Length; i++)
            {
                var definition = Definitions[i];
                for (var t = 0; t < definition.TemplateIds.Length; t++)
                {
                    var id = definition.TemplateIds[t];
                    if (!string.IsNullOrWhiteSpace(id))
                        ByTemplateId[id.Trim()] = definition;
                }

                for (var a = 0; a < definition.Aliases.Length; a++)
                {
                    var alias = Normalize(definition.Aliases[a]);
                    if (!string.IsNullOrEmpty(alias))
                        ByAlias[alias] = definition;
                }
            }

            _initialized = true;
            Plugin.Debug("Weapon icon registry ready: " + Definitions.Length + " icon definitions, " + ByTemplateId.Count + " template ids.");
        }

        internal static Texture2D Resolve(string templateId, string weaponName)
        {
            var definition = FindDefinition(templateId, weaponName);
            return definition != null ? LoadTexture(definition) : null;
        }

        internal static bool HasDefinition(string templateId, string weaponName)
        {
            return FindDefinition(templateId, weaponName) != null;
        }

        private static WeaponIconDefinition FindDefinition(string templateId, string weaponName)
        {
            Initialize();

            WeaponIconDefinition definition = null;
            if (!string.IsNullOrEmpty(templateId))
            {
                if (!ByTemplateId.TryGetValue(templateId, out definition) &&
                    templateId.Length > 0 &&
                    (char.IsWhiteSpace(templateId[0]) || char.IsWhiteSpace(templateId[templateId.Length - 1])))
                {
                    ByTemplateId.TryGetValue(templateId.Trim(), out definition);
                }
            }

            if (definition == null && !string.IsNullOrWhiteSpace(weaponName))
            {
                if (!ResolvedNameCache.TryGetValue(weaponName, out definition))
                {
                    var normalizedName = Normalize(weaponName);
                    ByAlias.TryGetValue(normalizedName, out definition);
                    if (definition == null && normalizedName.Length >= 4)
                    {
                        var bestLength = 0;
                        WeaponIconDefinition best = null;
                        foreach (var pair in ByAlias)
                        {
                            if (pair.Key.Length < 4 || pair.Key.Length <= bestLength)
                                continue;
                            if (normalizedName.IndexOf(pair.Key, StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                            bestLength = pair.Key.Length;
                            best = pair.Value;
                        }

                        definition = best;
                    }

                    if (ResolvedNameCache.Count >= ResolvedNameCacheSoftLimit)
                        ResolvedNameCache.Clear();
                    ResolvedNameCache[weaponName] = definition;
                }
            }

            return definition;
        }

        internal static Rect GetVisibleUv(Texture2D texture)
        {
            if (texture == null)
                return new Rect(0f, 0f, 1f, 1f);

            if (LoadedByTextureId.TryGetValue(texture.GetInstanceID(), out var definition))
                return definition.VisibleUv;

            return new Rect(0f, 0f, 1f, 1f);
        }

        internal static float GetVisibleAspect(Texture2D texture)
        {
            if (texture == null)
                return 1f;

            if (LoadedByTextureId.TryGetValue(texture.GetInstanceID(), out var definition) &&
                definition.VisibleAspect > 0.01f)
                return definition.VisibleAspect;

            return texture.height > 0 ? (float)texture.width / texture.height : 1f;
        }

        private static void GetPrecomputedVisibleBounds(string key, out Rect visibleUv, out float visibleAspect)
        {
            switch (key)
            {
                case "mosin_infantry": visibleUv = new Rect(0.049804688f, 0.345703125f, 0.900390625f, 0.304687500f); visibleAspect = 5.910256410f; return;
                case "rpk16": visibleUv = new Rect(0.050781250f, 0.226562500f, 0.897460938f, 0.546875000f); visibleAspect = 3.282142857f; return;
                case "saiga12k": visibleUv = new Rect(0.050781250f, 0.308593750f, 0.898437500f, 0.464843750f); visibleAspect = 3.865546218f; return;
                case "pp9klin": visibleUv = new Rect(0.189453125f, 0.294921875f, 0.620117188f, 0.498046875f); visibleAspect = 2.490196078f; return;
                case "type20": visibleUv = new Rect(0.049804688f, 0.220703125f, 0.899414062f, 0.554687500f); visibleAspect = 3.242957746f; return;
                case "pm": visibleUv = new Rect(0.305664062f, 0.205078125f, 0.387695312f, 0.589843750f); visibleAspect = 1.314569536f; return;
                case "mdr762": visibleUv = new Rect(0.029296875f, 0.210937500f, 0.941406250f, 0.578125000f); visibleAspect = 3.256756757f; return;
                case "hk416a5": visibleUv = new Rect(0.029296875f, 0.208984375f, 0.941406250f, 0.582031250f); visibleAspect = 3.234899329f; return;
                case "sig_mcx": visibleUv = new Rect(0.029296875f, 0.173828125f, 0.941406250f, 0.650390625f); visibleAspect = 2.894894895f; return;
                case "mk47_mutant": visibleUv = new Rect(0.029296875f, 0.193359375f, 0.941406250f, 0.611328125f); visibleAspect = 3.079872204f; return;
                case "hk_g36": visibleUv = new Rect(0.029296875f, 0.216796875f, 0.941406250f, 0.566406250f); visibleAspect = 3.324137931f; return;
                case "scar_l": visibleUv = new Rect(0.029296875f, 0.208984375f, 0.941406250f, 0.580078125f); visibleAspect = 3.245791246f; return;
                case "rd704": visibleUv = new Rect(0.029296875f, 0.177734375f, 0.941406250f, 0.644531250f); visibleAspect = 2.921212121f; return;
                case "velociraptor": visibleUv = new Rect(0.029296875f, 0.193359375f, 0.941406250f, 0.613281250f); visibleAspect = 3.070063694f; return;
                case "scar_h_x17": visibleUv = new Rect(0.029296875f, 0.222656250f, 0.941406250f, 0.554687500f); visibleAspect = 3.394366197f; return;
                case "p226r": visibleUv = new Rect(0.166015625f, 0.058593750f, 0.667968750f, 0.882812500f); visibleAspect = 1.513274336f; return;
                case "pb": visibleUv = new Rect(0.029296875f, 0.095703125f, 0.941406250f, 0.806640625f); visibleAspect = 2.334140436f; return;
                case "tt33": visibleUv = new Rect(0.164062500f, 0.058593750f, 0.670898438f, 0.882812500f); visibleAspect = 1.519911504f; return;
                case "mp443_grach": visibleUv = new Rect(0.185546875f, 0.058593750f, 0.627929688f, 0.882812500f); visibleAspect = 1.422566372f; return;
                case "sr1mp": visibleUv = new Rect(0.166015625f, 0.058593750f, 0.666992188f, 0.882812500f); visibleAspect = 1.511061947f; return;
                case "aps": visibleUv = new Rect(0.149414062f, 0.058593750f, 0.701171875f, 0.882812500f); visibleAspect = 1.588495575f; return;
                case "five_seven": visibleUv = new Rect(0.157226562f, 0.058593750f, 0.685546875f, 0.882812500f); visibleAspect = 1.553097345f; return;
                case "pl15": visibleUv = new Rect(0.162109375f, 0.058593750f, 0.675781250f, 0.882812500f); visibleAspect = 1.530973451f; return;
                case "rhino200ds": visibleUv = new Rect(0.178710938f, 0.058593750f, 0.642578125f, 0.882812500f); visibleAspect = 1.455752212f; return;
                case "rhino50ds": visibleUv = new Rect(0.087890625f, 0.058593750f, 0.824218750f, 0.882812500f); visibleAspect = 1.867256637f; return;
                case "deagle_l5_357": visibleUv = new Rect(0.140625000f, 0.058593750f, 0.718750000f, 0.882812500f); visibleAspect = 1.628318584f; return;
                case "apb": visibleUv = new Rect(0.029296875f, 0.128906250f, 0.941406250f, 0.742187500f); visibleAspect = 2.536842105f; return;
                case "deagle_l5_50": visibleUv = new Rect(0.141601562f, 0.058593750f, 0.715820312f, 0.882812500f); visibleAspect = 1.621681416f; return;
                case "deagle_l6_50": visibleUv = new Rect(0.082031250f, 0.058593750f, 0.835937500f, 0.882812500f); visibleAspect = 1.893805310f; return;
                case "deagle_mkxix_50": visibleUv = new Rect(0.119140625f, 0.058593750f, 0.760742188f, 0.882812500f); visibleAspect = 1.723451327f; return;
                case "glock17": visibleUv = new Rect(0.166992188f, 0.058593750f, 0.666015625f, 0.882812500f); visibleAspect = 1.508849558f; return;
                case "glock18c": visibleUv = new Rect(0.155273438f, 0.058593750f, 0.689453125f, 0.882812500f); visibleAspect = 1.561946903f; return;
                case "glock19x": visibleUv = new Rect(0.213867188f, 0.058593750f, 0.572265625f, 0.882812500f); visibleAspect = 1.296460177f; return;
                case "hk_usp": visibleUv = new Rect(0.153320312f, 0.058593750f, 0.693359375f, 0.882812500f); visibleAspect = 1.570796460f; return;
                case "m1911a1": visibleUv = new Rect(0.150390625f, 0.058593750f, 0.699218750f, 0.882812500f); visibleAspect = 1.584070796f; return;
                case "m45a1": visibleUv = new Rect(0.157226562f, 0.058593750f, 0.684570312f, 0.882812500f); visibleAspect = 1.550884956f; return;
                case "m9a3": visibleUv = new Rect(0.156250000f, 0.058593750f, 0.687500000f, 0.882812500f); visibleAspect = 1.557522124f; return;
                case "mp133": visibleUv = new Rect(0.029296875f, 0.322265625f, 0.941406250f, 0.355468750f); visibleAspect = 5.296703297f; return;
                case "mp153": visibleUv = new Rect(0.029296875f, 0.333984375f, 0.941406250f, 0.330078125f); visibleAspect = 5.704142012f; return;
                case "mp155": visibleUv = new Rect(0.029296875f, 0.341796875f, 0.941406250f, 0.314453125f); visibleAspect = 5.987577640f; return;
                case "mts25512": visibleUv = new Rect(0.029296875f, 0.199218750f, 0.941406250f, 0.539062500f); visibleAspect = 3.492753623f; return;
                case "m870": visibleUv = new Rect(0.029296875f, 0.195312500f, 0.941406250f, 0.535156250f); visibleAspect = 3.518248175f; return;
                case "m590a1": visibleUv = new Rect(0.029296875f, 0.302734375f, 0.941406250f, 0.394531250f); visibleAspect = 4.772277228f; return;
                case "benelli_m3": visibleUv = new Rect(0.029296875f, 0.320312500f, 0.941406250f, 0.357421875f); visibleAspect = 5.267759563f; return;
                case "mp43_1c": visibleUv = new Rect(0.029296875f, 0.326171875f, 0.941406250f, 0.345703125f); visibleAspect = 5.446327684f; return;
                case "toz106": visibleUv = new Rect(0.029296875f, 0.291015625f, 0.941406250f, 0.416015625f); visibleAspect = 4.525821596f; return;
                case "ks23m": visibleUv = new Rect(0.029296875f, 0.308593750f, 0.941406250f, 0.380859375f); visibleAspect = 4.943589744f; return;
                case "mp43_sawedoff": visibleUv = new Rect(0.029296875f, 0.281250000f, 0.941406250f, 0.439453125f); visibleAspect = 4.284444444f; return;
                case "aa12_gen1": visibleUv = new Rect(0.029296875f, 0.144531250f, 0.941406250f, 0.712890625f); visibleAspect = 2.641095890f; return;
                case "aa12_gen2": visibleUv = new Rect(0.029296875f, 0.181640625f, 0.941406250f, 0.638671875f); visibleAspect = 2.948012232f; return;
                case "mp18": visibleUv = new Rect(0.029296875f, 0.330078125f, 0.941406250f, 0.339843750f); visibleAspect = 5.540229885f; return;
                case "rpd": visibleUv = new Rect(0.029296875f, 0.255859375f, 0.941406250f, 0.488281250f); visibleAspect = 3.856000000f; return;
                case "rpdn": visibleUv = new Rect(0.029296875f, 0.246093750f, 0.941406250f, 0.505859375f); visibleAspect = 3.722007722f; return;
                case "pkm": visibleUv = new Rect(0.029296875f, 0.257812500f, 0.941406250f, 0.482421875f); visibleAspect = 3.902834008f; return;
                case "pkp": visibleUv = new Rect(0.029296875f, 0.275390625f, 0.941406250f, 0.447265625f); visibleAspect = 4.209606987f; return;
                case "m60e6": visibleUv = new Rect(0.029296875f, 0.216796875f, 0.941406250f, 0.566406250f); visibleAspect = 3.324137931f; return;
                case "m60e4": visibleUv = new Rect(0.029296875f, 0.199218750f, 0.941406250f, 0.601562500f); visibleAspect = 3.129870130f; return;
                case "m4a1": visibleUv = new Rect(0.029296875f, 0.185546875f, 0.941406250f, 0.626953125f); visibleAspect = 3.003115265f; return;
                case "adar215": visibleUv = new Rect(0.029296875f, 0.287109375f, 0.941406250f, 0.425781250f); visibleAspect = 4.422018349f; return;
                case "tx15": visibleUv = new Rect(0.029296875f, 0.291015625f, 0.941406250f, 0.416015625f); visibleAspect = 4.525821596f; return;
                case "mcx_spear": visibleUv = new Rect(0.029296875f, 0.205078125f, 0.941406250f, 0.589843750f); visibleAspect = 3.192052980f; return;
                case "vpo136": visibleUv = new Rect(0.029296875f, 0.226562500f, 0.941406250f, 0.546875000f); visibleAspect = 3.442857143f; return;
                case "vpo209": visibleUv = new Rect(0.029296875f, 0.228515625f, 0.941406250f, 0.541015625f); visibleAspect = 3.480144404f; return;
                case "saiga9": visibleUv = new Rect(0.029296875f, 0.187500000f, 0.941406250f, 0.625000000f); visibleAspect = 3.012500000f; return;
                case "radian_model1": visibleUv = new Rect(0.029296875f, 0.205078125f, 0.941406250f, 0.589843750f); visibleAspect = 3.192052980f; return;
                case "qbz191": visibleUv = new Rect(0.029296875f, 0.156250000f, 0.941406250f, 0.687500000f); visibleAspect = 2.738636364f; return;
                case "sr25": visibleUv = new Rect(0.029296875f, 0.265625000f, 0.941406250f, 0.468750000f); visibleAspect = 4.016666667f; return;
                case "rsass": visibleUv = new Rect(0.029296875f, 0.294921875f, 0.941406250f, 0.408203125f); visibleAspect = 4.612440191f; return;
                case "m1a": visibleUv = new Rect(0.029296875f, 0.306640625f, 0.941406250f, 0.386718750f); visibleAspect = 4.868686869f; return;
                case "svds": visibleUv = new Rect(0.029296875f, 0.355468750f, 0.941406250f, 0.289062500f); visibleAspect = 6.513513514f; return;
                case "svt40": visibleUv = new Rect(0.029296875f, 0.359375000f, 0.941406250f, 0.279296875f); visibleAspect = 6.741258741f; return;
                case "avt40": visibleUv = new Rect(0.029296875f, 0.318359375f, 0.941406250f, 0.361328125f); visibleAspect = 5.210810811f; return;
                case "sks": visibleUv = new Rect(0.029296875f, 0.335937500f, 0.941406250f, 0.328125000f); visibleAspect = 5.738095238f; return;
                case "op_sks": visibleUv = new Rect(0.029296875f, 0.332031250f, 0.941406250f, 0.333984375f); visibleAspect = 5.637426901f; return;
                case "vpo101": visibleUv = new Rect(0.029296875f, 0.332031250f, 0.941406250f, 0.333984375f); visibleAspect = 5.637426901f; return;
                case "vpo215": visibleUv = new Rect(0.029296875f, 0.343750000f, 0.941406250f, 0.312500000f); visibleAspect = 6.025000000f; return;
                case "t5000": visibleUv = new Rect(0.029296875f, 0.349609375f, 0.941406250f, 0.298828125f); visibleAspect = 6.300653595f; return;
                case "dvl10": visibleUv = new Rect(0.029296875f, 0.353515625f, 0.941406250f, 0.292968750f); visibleAspect = 6.426666667f; return;
                case "m700": visibleUv = new Rect(0.029296875f, 0.349609375f, 0.941406250f, 0.300781250f); visibleAspect = 6.259740260f; return;
                case "sv98": visibleUv = new Rect(0.029296875f, 0.339843750f, 0.941406250f, 0.320312500f); visibleAspect = 5.878048780f; return;
                case "mosin_sniper": visibleUv = new Rect(0.049804688f, 0.345703125f, 0.900390625f, 0.304687500f); visibleAspect = 5.910256410f; return;
                case "rfb": visibleUv = new Rect(0.029296875f, 0.154296875f, 0.941406250f, 0.691406250f); visibleAspect = 2.723163842f; return;
                case "g28": visibleUv = new Rect(0.029296875f, 0.224609375f, 0.941406250f, 0.550781250f); visibleAspect = 3.418439716f; return;
                case "mk18_mjolnir": visibleUv = new Rect(0.029296875f, 0.333984375f, 0.941406250f, 0.332031250f); visibleAspect = 5.670588235f; return;
                case "vss_vintorez": visibleUv = new Rect(0.029296875f, 0.324218750f, 0.941406250f, 0.351562500f); visibleAspect = 5.355555556f; return;
                case "sig_mpx": visibleUv = new Rect(0.029296875f, 0.074218750f, 0.941406250f, 0.849609375f); visibleAspect = 2.216091954f; return;
                case "hk_mp5": visibleUv = new Rect(0.029296875f, 0.107421875f, 0.941406250f, 0.785156250f); visibleAspect = 2.398009950f; return;
                case "hk_mp5k_n": visibleUv = new Rect(0.206054688f, 0.058593750f, 0.587890625f, 0.882812500f); visibleAspect = 1.331858407f; return;
                case "hk_mp7a1": visibleUv = new Rect(0.029296875f, 0.199218750f, 0.941406250f, 0.601562500f); visibleAspect = 3.129870130f; return;
                case "hk_mp7a2": visibleUv = new Rect(0.029296875f, 0.201171875f, 0.941406250f, 0.597656250f); visibleAspect = 3.150326797f; return;
                case "fn_p90": visibleUv = new Rect(0.029296875f, 0.130859375f, 0.941406250f, 0.736328125f); visibleAspect = 2.557029178f; return;
                case "kriss_vector_9x19": visibleUv = new Rect(0.029296875f, 0.179687500f, 0.941406250f, 0.640625000f); visibleAspect = 2.939024390f; return;
                case "kriss_vector_45": visibleUv = new Rect(0.029296875f, 0.181640625f, 0.941406250f, 0.636718750f); visibleAspect = 2.957055215f; return;
                case "hk_ump_45": visibleUv = new Rect(0.029296875f, 0.136718750f, 0.941406250f, 0.724609375f); visibleAspect = 2.598382749f; return;
                case "pp19_vityaz": visibleUv = new Rect(0.029296875f, 0.148437500f, 0.941406250f, 0.701171875f); visibleAspect = 2.685236769f; return;
                case "pp91_kedr": visibleUv = new Rect(0.029296875f, 0.134765625f, 0.941406250f, 0.728515625f); visibleAspect = 2.584450402f; return;
                case "pp9101_kedrb": visibleUv = new Rect(0.029296875f, 0.138671875f, 0.941406250f, 0.720703125f); visibleAspect = 2.612466125f; return;
                case "ppsh41": visibleUv = new Rect(0.029296875f, 0.193359375f, 0.941406250f, 0.613281250f); visibleAspect = 3.070063694f; return;
                case "sr2m_veresk": visibleUv = new Rect(0.031250000f, 0.214843750f, 0.937500000f, 0.570312500f); visibleAspect = 3.287671233f; return;
                case "kbp_9a91": visibleUv = new Rect(0.030273438f, 0.197265625f, 0.939453125f, 0.607421875f); visibleAspect = 3.093247588f; return;
                case "mp9": visibleUv = new Rect(0.032226563f, 0.062500000f, 0.934570313f, 0.875000000f); visibleAspect = 2.136160714f; return;
                case "mp9n": visibleUv = new Rect(0.031250000f, 0.064453125f, 0.937500000f, 0.869140625f); visibleAspect = 2.157303371f; return;
                case "stm9_gen2": visibleUv = new Rect(0.031250000f, 0.191406250f, 0.937500000f, 0.617187500f); visibleAspect = 3.037974684f; return;
                case "iwi_uzi": visibleUv = new Rect(0.031250000f, 0.134765625f, 0.937500000f, 0.730468750f); visibleAspect = 2.566844920f; return;
                case "iwi_uzi_pro": visibleUv = new Rect(0.144531250f, 0.046875000f, 0.709960938f, 0.906250000f); visibleAspect = 1.566810345f; return;
                case "sa58": visibleUv = new Rect(0.050781250f, 0.269531250f, 0.899414062f, 0.460937500f); visibleAspect = 3.902542373f; return;
                case "mdr556": visibleUv = new Rect(0.070312500f, 0.208984375f, 0.856445312f, 0.583984375f); visibleAspect = 2.933110368f; return;
                case "axmc": visibleUv = new Rect(0.050781250f, 0.328125000f, 0.899414062f, 0.302734375f); visibleAspect = 5.941935484f; return;
                case "asval": visibleUv = new Rect(0.050781250f, 0.314453125f, 0.898437500f, 0.412109375f); visibleAspect = 4.360189573f; return;
                case "ak101": visibleUv = new Rect(0.050781250f, 0.269531250f, 0.897460938f, 0.511718750f); visibleAspect = 3.507633588f; return;
                case "ak102": visibleUv = new Rect(0.055664062f, 0.208984375f, 0.886718750f, 0.582031250f); visibleAspect = 3.046979866f; return;
                case "ak103": visibleUv = new Rect(0.049804688f, 0.236328125f, 0.898437500f, 0.496093750f); visibleAspect = 3.622047244f; return;
                case "ak104": visibleUv = new Rect(0.201171875f, 0.316406250f, 0.597656250f, 0.386718750f); visibleAspect = 3.090909091f; return;
                case "ak105": visibleUv = new Rect(0.208007812f, 0.314453125f, 0.583984375f, 0.390625000f); visibleAspect = 2.990000000f; return;
                case "ak12": visibleUv = new Rect(0.050781250f, 0.230468750f, 0.898437500f, 0.541015625f); visibleAspect = 3.321299639f; return;
                case "ak545": visibleUv = new Rect(0.050781250f, 0.248046875f, 0.898437500f, 0.505859375f); visibleAspect = 3.552123552f; return;
                case "ak545_short": visibleUv = new Rect(0.099609375f, 0.128906250f, 0.800781250f, 0.742187500f); visibleAspect = 2.157894737f; return;
                case "ak74": visibleUv = new Rect(0.050781250f, 0.263671875f, 0.899414062f, 0.505859375f); visibleAspect = 3.555984556f; return;
                case "ak74m": visibleUv = new Rect(0.050781250f, 0.242187500f, 0.899414062f, 0.517578125f); visibleAspect = 3.475471698f; return;
                case "ak74n": visibleUv = new Rect(0.049804688f, 0.234375000f, 0.899414062f, 0.529296875f); visibleAspect = 3.398523985f; return;
                case "akm": visibleUv = new Rect(0.051757812f, 0.242187500f, 0.897460938f, 0.513671875f); visibleAspect = 3.494296578f; return;
                case "akmn": visibleUv = new Rect(0.051757812f, 0.242187500f, 0.897460938f, 0.513671875f); visibleAspect = 3.494296578f; return;
                case "akms": visibleUv = new Rect(0.050781250f, 0.246093750f, 0.899414062f, 0.509765625f); visibleAspect = 3.528735632f; return;
                case "akmsn": visibleUv = new Rect(0.050781250f, 0.246093750f, 0.899414062f, 0.509765625f); visibleAspect = 3.528735632f; return;
                case "aks74": visibleUv = new Rect(0.050781250f, 0.279296875f, 0.898437500f, 0.500000000f); visibleAspect = 3.593750000f; return;
                case "aks74n": visibleUv = new Rect(0.050781250f, 0.259765625f, 0.896484375f, 0.519531250f); visibleAspect = 3.451127820f; return;
                case "aks74u": visibleUv = new Rect(0.050781250f, 0.207031250f, 0.898437500f, 0.585937500f); visibleAspect = 3.066666667f; return;
                case "aks74ub": visibleUv = new Rect(0.050781250f, 0.234375000f, 0.897460938f, 0.537109375f); visibleAspect = 3.341818182f; return;
                case "aks74un": visibleUv = new Rect(0.111328125f, 0.207031250f, 0.778320312f, 0.585937500f); visibleAspect = 2.656666667f; return;
                case "ak308": visibleUv = new Rect(0.050781250f, 0.298828125f, 0.899414062f, 0.462890625f); visibleAspect = 3.886075949f; return;
                case "ash12": visibleUv = new Rect(0.091796875f, 0.205078125f, 0.814453125f, 0.587890625f); visibleAspect = 2.770764120f; return;
                case "aug_a1": visibleUv = new Rect(0.048828125f, 0.181640625f, 0.902343750f, 0.634765625f); visibleAspect = 2.843076923f; return;
                case "aug_a3": visibleUv = new Rect(0.048828125f, 0.220703125f, 0.902343750f, 0.556640625f); visibleAspect = 3.242105263f; return;
                case "vsk94": visibleUv = new Rect(0.029296875f, 0.300781250f, 0.941406250f, 0.400390625f); visibleAspect = 4.702439024f; return;
                case "sr3m": visibleUv = new Rect(0.029296875f, 0.134765625f, 0.941406250f, 0.732421875f); visibleAspect = 2.570666667f; return;
                case "trg_m10": visibleUv = new Rect(0.029296875f, 0.353515625f, 0.941406250f, 0.292968750f); visibleAspect = 6.426666667f; return;
                case "ak50": visibleUv = new Rect(0.029296875f, 0.318359375f, 0.941406250f, 0.363281250f); visibleAspect = 5.182795699f; return;
                case "scar_h": visibleUv = new Rect(0.029296875f, 0.212890625f, 0.941406250f, 0.576171875f); visibleAspect = 3.267796610f; return;
                case "iwi_uzi_pro_smg": visibleUv = new Rect(0.029296875f, 0.134765625f, 0.941406250f, 0.732421875f); visibleAspect = 2.570666667f; return;
                case "rsh12": visibleUv = new Rect(0.039062500f, 0.058593750f, 0.921875000f, 0.882812500f); visibleAspect = 2.088495575f; return;
                case "toy_gun_20x1mm": visibleUv = new Rect(0.125000000f, 0.058593750f, 0.749023438f, 0.882812500f); visibleAspect = 1.696902655f; return;
                case "sp81": visibleUv = new Rect(0.156250000f, 0.046875000f, 0.687500000f, 0.906250000f); visibleAspect = 1.517241379f; return;
                case "saiga12k_fa": visibleUv = new Rect(0.029296875f, 0.207031250f, 0.941406250f, 0.587890625f); visibleAspect = 3.202657807f; return;
                case "pm_t": visibleUv = new Rect(0.141601562f, 0.046875000f, 0.715820312f, 0.906250000f); visibleAspect = 1.579741379f; return;
                case "gp34": visibleUv = new Rect(0.029296875f, 0.125000000f, 0.941406250f, 0.751953125f); visibleAspect = 2.503896104f; return;
                case "gp25": visibleUv = new Rect(0.029296875f, 0.134765625f, 0.941406250f, 0.732421875f); visibleAspect = 2.570666667f; return;
                case "m203": visibleUv = new Rect(0.029296875f, 0.232421875f, 0.941406250f, 0.535156250f); visibleAspect = 3.518248175f; return;
                case "m32a1_msgl": visibleUv = new Rect(0.029296875f, 0.076171875f, 0.941406250f, 0.847656250f); visibleAspect = 2.221198157f; return;
                case "fn40gl_mk2": visibleUv = new Rect(0.029296875f, 0.250000000f, 0.941406250f, 0.500000000f); visibleAspect = 3.765625000f; return;
                case "ags30": visibleUv = new Rect(0.065429688f, 0.046875000f, 0.868164062f, 0.906250000f); visibleAspect = 1.915948276f; return;
                case "nsv_utyos": visibleUv = new Rect(0.029296875f, 0.125000000f, 0.941406250f, 0.750000000f); visibleAspect = 2.510416667f; return;
                case "pktm": visibleUv = new Rect(0.029296875f, 0.273437500f, 0.941406250f, 0.455078125f); visibleAspect = 4.137339056f; return;
                case "er_fulcrum_bayonet": visibleUv = new Rect(0.029296875f, 0.287109375f, 0.940429688f, 0.423828125f); visibleAspect = 4.437788018f; return;
                case "bars_a2607": visibleUv = new Rect(0.029296875f, 0.332031250f, 0.941406250f, 0.335937500f); visibleAspect = 5.604651163f; return;
                case "red_rebel": visibleUv = new Rect(0.051757812f, 0.046875000f, 0.896484375f, 0.906250000f); visibleAspect = 1.978448276f; return;
                case "kiba_tomahawk": visibleUv = new Rect(0.029296875f, 0.185546875f, 0.941406250f, 0.628906250f); visibleAspect = 2.993788820f; return;
                case "antique_axe": visibleUv = new Rect(0.040039062f, 0.046875000f, 0.919921875f, 0.906250000f); visibleAspect = 2.030172414f; return;
                case "mpl50": visibleUv = new Rect(0.029296875f, 0.230468750f, 0.941406250f, 0.539062500f); visibleAspect = 3.492753623f; return;
                case "6kh5_bayonet": visibleUv = new Rect(0.029296875f, 0.316406250f, 0.941406250f, 0.367187500f); visibleAspect = 5.127659574f; return;
                case "miller_m2": visibleUv = new Rect(0.030273438f, 0.355468750f, 0.939453125f, 0.289062500f); visibleAspect = 6.500000000f; return;
                case "crash_axe": visibleUv = new Rect(0.030273438f, 0.093750000f, 0.940429688f, 0.816406250f); visibleAspect = 2.303827751f; return;
                case "sp8": visibleUv = new Rect(0.030273438f, 0.378906250f, 0.939453125f, 0.242187500f); visibleAspect = 7.758064516f; return;
                case "camper_axe": visibleUv = new Rect(0.029296875f, 0.185546875f, 0.941406250f, 0.630859375f); visibleAspect = 2.984520124f; return;
                case "freeman_crowbar": visibleUv = new Rect(0.029296875f, 0.353515625f, 0.941406250f, 0.292968750f); visibleAspect = 6.426666667f; return;
                case "cultist_knife": visibleUv = new Rect(0.030273438f, 0.222656250f, 0.940429688f, 0.554687500f); visibleAspect = 3.390845070f; return;
                case "taiga1": visibleUv = new Rect(0.029296875f, 0.285156250f, 0.940429688f, 0.435546875f); visibleAspect = 4.318385650f; return;
                case "sog_voodoo_hawk": visibleUv = new Rect(0.130859375f, 0.046875000f, 0.737304688f, 0.904296875f); visibleAspect = 1.630669546f; return;
                case "old_hand_scythe": visibleUv = new Rect(0.029296875f, 0.056640625f, 0.940429688f, 0.886718750f); visibleAspect = 2.121145374f; return;
                case "m48_kukri": visibleUv = new Rect(0.030273438f, 0.121093750f, 0.939453125f, 0.761718750f); visibleAspect = 2.466666667f; return;
                case "akula": visibleUv = new Rect(0.029296875f, 0.080078125f, 0.940429688f, 0.843750000f); visibleAspect = 2.229166667f; return;
                case "apok_twg": visibleUv = new Rect(0.029296875f, 0.375000000f, 0.941406250f, 0.251953125f); visibleAspect = 7.472868217f; return;
                case "pr_taran": visibleUv = new Rect(0.029296875f, 0.277343750f, 0.941406250f, 0.447265625f); visibleAspect = 4.209606987f; return;
                case "finka": visibleUv = new Rect(0.029296875f, 0.263671875f, 0.941406250f, 0.472656250f); visibleAspect = 3.983471074f; return;
                case "kabar_usmc": visibleUv = new Rect(0.030273438f, 0.318359375f, 0.939453125f, 0.365234375f); visibleAspect = 5.144385027f; return;
                case "jagdkommando": visibleUv = new Rect(0.029296875f, 0.375000000f, 0.941406250f, 0.250000000f); visibleAspect = 7.531250000f; return;
                default:
                    visibleUv = new Rect(0f, 0f, 1f, 1f);
                    visibleAspect = 2f;
                    return;
            }
        }

        internal static void Shutdown()
        {
            foreach (var texture in LoadedByResourceName.Values)
            {
                if (texture != null)
                    try { UnityEngine.Object.Destroy(texture); } catch { }
            }
            LoadedByResourceName.Clear();

            for (var i = 0; i < Definitions.Length; i++)
            {
                var definition = Definitions[i];
                definition.Texture = null;
                definition.LoadAttempted = false;
                definition.VisibleUv = new Rect(0f, 0f, 1f, 1f);
                definition.VisibleAspect = 1f;
            }

            LoadedByTextureId.Clear();
            ByTemplateId.Clear();
            ByAlias.Clear();
            ResolvedNameCache.Clear();
            _initialized = false;
        }

        private static Texture2D LoadTexture(WeaponIconDefinition definition)
        {
            if (definition.Texture != null)
                return definition.Texture;
            if (definition.LoadAttempted)
                return null;

            definition.LoadAttempted = true;
            if (LoadedByResourceName.TryGetValue(definition.ResourceName, out var sharedTexture) && sharedTexture != null)
            {
                GetPrecomputedVisibleBounds(definition.Key, out definition.VisibleUv, out definition.VisibleAspect);
                definition.Texture = sharedTexture;
                return sharedTexture;
            }

            Texture2D texture = null;
            try
            {
                using (var stream = ResourceAssembly.GetManifestResourceStream(definition.ResourceName))
                {
                    if (stream == null || !stream.CanRead || stream.Length <= 0 ||
                        stream.Length > MaxEmbeddedImageBytes || stream.Length > int.MaxValue)
                        return null;

                    var bytes = new byte[(int)stream.Length];
                    var offset = 0;
                    while (offset < bytes.Length)
                    {
                        var read = stream.Read(bytes, offset, bytes.Length - offset);
                        if (read <= 0)
                            return null;
                        offset += read;
                    }

                    texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                    {
                        name = "ImpactCue Weapon " + definition.Key,
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        anisoLevel = 0,
                        hideFlags = HideFlags.HideAndDontSave
                    };

                    if (!ImageConversion.LoadImage(texture, bytes, true))
                    {
                        UnityEngine.Object.Destroy(texture);
                        return null;
                    }

                    GetPrecomputedVisibleBounds(definition.Key, out definition.VisibleUv, out definition.VisibleAspect);

                    texture.filterMode = FilterMode.Bilinear;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.anisoLevel = 0;
                    LoadedByTextureId[texture.GetInstanceID()] = definition;
                    LoadedByResourceName[definition.ResourceName] = texture;
                    definition.Texture = texture;
                    return texture;
                }
            }
            catch (Exception ex)
            {
                if (texture != null)
                {
                    LoadedByTextureId.Remove(texture.GetInstanceID());
                    LoadedByResourceName.Remove(definition.ResourceName);
                    definition.Texture = null;
                    try { UnityEngine.Object.Destroy(texture); } catch { }
                }
                Plugin.Debug("Weapon icon resource load failed: " + definition.ResourceName + " - " + ex.GetType().Name);
                return null;
            }
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var source = value.Trim();
            var chars = new char[source.Length];
            var count = 0;
            for (var i = 0; i < source.Length; i++)
            {
                var c = source[i];
                if (char.IsLetterOrDigit(c))
                    chars[count++] = char.ToLowerInvariant(c);
            }
            return count > 0 ? new string(chars, 0, count) : string.Empty;
        }
    }
}
