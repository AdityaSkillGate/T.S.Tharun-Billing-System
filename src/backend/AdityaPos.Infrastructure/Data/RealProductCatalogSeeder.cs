using AdityaPos.Core.Entities.Catalogue;
using AdityaPos.Core.Entities.Identity;
using AdityaPos.Core.Entities.Inventory;
using AdityaPos.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AdityaPos.Infrastructure.Data;

/// <summary>
/// Purges all test/sample transactions, inventory, suppliers, customers, and mock products,
/// and seeds the deduplicated real product catalog extracted from supplier purchase invoices
/// with zero opening stock (to be entered per-branch by counter staff) and no auto-seeded suppliers.
/// </summary>
public static class RealProductCatalogSeeder
{
    public sealed record CatalogItemSpec(
        string BrandName,
        string CategoryName,
        string ProductName,
        string VariantName,
        string Sku,
        string HsnCode,
        string UnitCode,
        decimal GstRatePct,
        decimal PurchaseRateExclGst,
        decimal? Mrp = null);

    public sealed record ResetSummary(
        int ProductsCreated,
        int VariantsCreated,
        int ZeroBranchStocksCreated,
        IReadOnlyList<string> BranchLoginsEnsured);

    private static readonly CatalogItemSpec[] CatalogItems =
    {
        // Anitha Plast (PVC Tile Beading)
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "White", "AP-BDG-105-WHT", "39259090", "PCS", 18m, 17.00m),
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "Brown", "AP-BDG-105-BRN", "39259090", "PCS", 18m, 17.00m),
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "Gray", "AP-BDG-105-GRY", "39259090", "PCS", 18m, 17.00m),
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "Black", "AP-BDG-105-BLK", "39259090", "PCS", 18m, 17.00m),
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "L.Brown", "AP-BDG-105-LBR", "39259090", "PCS", 18m, 17.00m),
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "Blue", "AP-BDG-105-BLU", "39259090", "PCS", 18m, 17.00m),

        // Fosroc
        new("Fosroc", "Construction Chemicals", "LOKFIX P", "0.5L", "FOS-LOKFIX-P-05L", "38245090", "PAC", 18m, 289.00m),
        new("Fosroc", "Construction Chemicals", "LOKFIX S", "0.5L", "FOS-LOKFIX-S-05L", "38245090", "PAC", 18m, 289.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND EP", "1L", "FOS-NITOBOND-EP-1L", "38244090", "PAC", 18m, 1035.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR300", "20L", "FOS-SBR300-20L", "38244090", "PAC", 18m, 3425.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC PLUG", "15kg", "FOS-RENDPLUG-15K", "38245090", "PAC", 18m, 789.00m),
        new("Fosroc", "Adhesives & Sealants", "THIOFLEX 600 GUN GRADE GREY", "6.5kg", "FOS-THIOFLEX-65K", "32141000", "PAC", 18m, 2270.00m),

        // GREE & DEER
        new("GREE", "Adhesives & Sealants", "GREE Flex 999 Glue", "Pcs", "GRE-FLEX999", "35061000", "PCS", 18m, 19.00m),
        new("GREE", "Paints & Sprays", "GREE Paint Remover", "400ml", "GRE-PANTREM-400", "38140010", "CAN", 18m, 115.00m),
        new("GREE", "Paints & Sprays", "GREE G1 Anti Rust Spray", "100ml", "GRE-G1ANTIRUST-100", "34039900", "CAN", 18m, 63.00m),
        new("GREE", "Tapes & Abrasives", "GREE BOPP Tape 2\" X 40 Mtr", "Clear", "GRE-BOPP-CLR-2X40", "39199010", "ROL", 18m, 21.08m),
        new("GREE", "Tapes & Abrasives", "GREE BOPP Tape 2\" X 40 Mtr", "Brown", "GRE-BOPP-BRN-2X40", "39199010", "ROL", 18m, 21.08m),
        new("GREE", "Tapes & Abrasives", "4\" Cut Of Wheel Double Net", "Black", "GRE-CUTWHEEL-4BLK", "68042290", "PCS", 18m, 8.00m),
        new("GREE", "Tapes & Abrasives", "Gree Fiber Mesh Joint Tape", "4\"", "GRE-FIBERMESH-4IN", "39199090", "ROL", 18m, 110.00m),
        new("GREE", "Tapes & Abrasives", "Gree Fiber Mesh Joint Tape", "6\"", "GRE-FIBERMESH-6IN", "39199090", "ROL", 18m, 150.00m),
        new("GREE", "Adhesives & Sealants", "GREE G-SEAL", "25g", "GRE-GSEAL-25G", "32141000", "PCS", 18m, 5.25m),
        new("GREE", "Adhesives & Sealants", "Gree GP Silicone Sealants", "Clear", "GRE-GPSIL-CLR", "32149090", "PCS", 18m, 86.00m),
        new("GREE", "Tapes & Abrasives", "GREE PVC Insulation Tape", "6M", "GRE-PVCTAPE-6M", "85469090", "ROL", 18m, 6.75m),
        new("DEER", "Tapes & Abrasives", "DEER PVC Insulation Tape", "6M", "DER-PVCTAPE-6M", "85469090", "ROL", 18m, 6.50m),
        new("GREE", "Adhesives & Sealants", "GREE PVC 1008 Solvent Cement", "20ml", "GRE-SOLV1008-20ML", "35061000", "PCS", 18m, 14.00m),
        new("GREE", "Adhesives & Sealants", "GREE PVC 1008 Solvent Cement", "10ml", "GRE-SOLV1008-10ML", "35061000", "PCS", 18m, 9.00m),
        new("GREE", "Paints & Sprays", "GREE Spray Paint 39", "Black 400ml", "GRE-SPRAY39-BLK", "32089090", "CAN", 18m, 90.00m),
        new("GREE", "Paints & Sprays", "GREE Spray Paint 04", "M.Black 400ml", "GRE-SPRAY04-MBLK", "32089090", "CAN", 18m, 90.00m),
        new("GREE", "Tapes & Abrasives", "GREE Waterproof Tape BA", "4\" X 5M", "GRE-WPTAPE-4X5M", "39199010", "ROL", 18m, 220.00m),

        // Suhi Brush & Kiruba
        new("Suhi Brush", "Painting Tools & Brushes", "SET BRUSH/BANNER SET 1 POCKET", "Standard", "SUH-SETBRUSH-1P", "96034010", "PAC", 18m, 122.88m),
        new("Kiruba", "Painting Tools & Brushes", "MILKWHITE KIRUBA BRUSH", "4\"", "KIR-MILKWHT-4IN", "96039000", "PCS", 18m, 80.51m),
        new("Kiruba", "Painting Tools & Brushes", "KIRUBA NORMAL BRUSH", "2.5\"", "KIR-NORMAL-25IN", "96039000", "PCS", 18m, 22.88m),
        new("Suhi Brush", "Painting Tools & Brushes", "RENU BRUSH", "1\"", "SUH-RENUBRUSH-1IN", "96034010", "PCS", 18m, 9.32m),
        new("Kiruba", "Painting Tools & Brushes", "KIRUBA NORMAL BRUSH", "2\"", "KIR-NORMAL-2IN", "96039000", "PCS", 18m, 18.64m),
        new("Kiruba", "Painting Tools & Brushes", "KIRUBA NORMAL BRUSH DOUBLE", "4\"", "KIR-NORDBL-4IN", "96039000", "PCS", 18m, 63.56m),

        // Cera-Chem
        new("Cera-Chem", "Construction Chemicals", "CERA GLASS FIBER MESH 145GSM", "4 Inch (100mm) / 50 Mtr", "CER-GFMESH-4IN", "70191100", "MTR", 18m, 6.37m),
        new("Cera-Chem", "Construction Chemicals", "CERA GLASS FIBER MESH 145GSM", "6 Inch (150mm) / 50 Mtr", "CER-GFMESH-6IN", "70191100", "MTR", 18m, 8.53m),
        new("Cera-Chem", "Tile Cleaners", "CERA ALKLEAN-N", "500 Gms", "CER-ALKLEAN-500G", "34029099", "PCS", 18m, 88.00m),
        new("Cera-Chem", "Construction Chemicals", "CERA RUST REMOVER", "1 Ltr", "CER-RUSTREM-1L", "34029099", "PCS", 18m, 395.00m),
        new("Cera-Chem", "Waterproofing", "CERA FLEX CLASSIC", "White / 6 Kgs", "CER-FLEXCL-WHT-6K", "38244010", "PCS", 18m, 1372.50m),
        new("Cera-Chem", "Waterproofing", "CERA FLEX CLASSIC", "Terracotta / 6 Kgs", "CER-FLEXCL-TER-6K", "38244010", "PCS", 18m, 1422.50m),
        new("Cera-Chem", "Construction Chemicals", "CERA ZINC ZR", "Grey / 1 Kg", "CER-ZINCZR-GRY-1K", "39079990", "PCS", 18m, 531.00m),
        new("Cera-Chem", "Construction Chemicals", "CERA TILE ADMIX", "400 Ml", "CER-TILEADMIX-400M", "40021990", "PCS", 18m, 107.50m),
        new("Cera-Chem", "Waterproofing", "CERA LASTIC", "Grey / 3.5 Kg", "CER-LASTIC-35K", "38244010", "PCS", 18m, 380.50m),
        new("Cera-Chem", "Waterproofing", "CERA LASTIC", "Grey / 7 Kg", "CER-LASTIC-7K", "38244010", "PCS", 18m, 752.00m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 25", "Grey / 20 Kg", "CER-BOND25-GRY-20K", "38245090", "BAG", 18m, 167.50m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 26", "Grey / 20 Kg", "CER-BOND26-GRY-20K", "38245090", "BAG", 18m, 204.00m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 27", "Grey / 20 Kg", "CER-BOND27-GRY-20K", "38245090", "BAG", 18m, 251.50m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 27", "Grey / 5 Kg", "CER-BOND27-GRY-5K", "38245090", "BAG", 18m, 72.50m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 27", "Grey / 10 Kg", "CER-BOND27-GRY-10K", "38245090", "BAG", 18m, 139.00m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 27", "White / 20 Kg", "CER-BOND27-WHT-20K", "38245090", "BAG", 18m, 334.00m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 28", "White / 20 Kg", "CER-BOND28-WHT-20K", "38245090", "BAG", 18m, 406.00m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 28", "Grey / 20 Kg", "CER-BOND28-GRY-20K", "38245090", "BAG", 18m, 322.00m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 29 GOLD", "White / 20 Kg", "CER-BOND29G-WHT-20K", "38245090", "BAG", 18m, 460.50m),
        new("Cera-Chem", "Tile Adhesives", "CERA BOND 30", "White / 20 Kg", "CER-BOND30-WHT-20K", "38245090", "BAG", 18m, 778.40m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "White / 1 Kg", "CER-FIL40-WHT-1K", "38244010", "PCS", 18m, 34.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Green / 1 Kg", "CER-FIL40-GRN-1K", "38244010", "PCS", 18m, 34.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Ash Grey / 1 Kg", "CER-FIL40-AGRY-1K", "38244010", "PCS", 18m, 34.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Ivory / 1 Kg", "CER-FIL40-IVR-1K", "38244010", "PCS", 18m, 34.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Black / 1 Kg", "CER-FIL40-BLK-1K", "38244010", "PCS", 18m, 34.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "White / 1 Kg", "CER-FIL45-WHT-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Ivory / 1 Kg", "CER-FIL45-IVR-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Blue / 1 Kg", "CER-FIL45-BLU-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Green / 1 Kg", "CER-FIL45-GRN-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Black / 1 Kg", "CER-FIL45-BLK-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Ash Grey / 1 Kg", "CER-FIL45-AGRY-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Oxford Blue / 1 Kg", "CER-FIL45-OXB-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Alphine Blue / 1 Kg", "CER-FIL45-ALB-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Construction Chemicals", "CERA ANCHOR SET", "1 Kg", "CER-ANCHOR-1K", "39079990", "PCS", 18m, 254.00m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY 63 RK FILLER", "Ivory / 750 Gms", "CER-POXY63RK-IVR", "32141000", "PCS", 18m, 85.00m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY 63 RK FILLER", "Ash Grey / 750 Gms", "CER-POXY63RK-AGRY", "32141000", "PCS", 18m, 85.00m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY 63 RK FILLER", "Coffee Brown / 750 Gms", "CER-POXY63RK-CBR", "32141000", "PCS", 18m, 85.00m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY 63 RK FILLER", "White / 750 Gms", "CER-POXY63RK-WHT", "32141000", "PCS", 18m, 85.00m),
        new("Cera-Chem", "Construction Chemicals", "CERA PLAST CT 10", "200 Kgs", "CER-PLASTCT10-200K", "38244090", "PCS", 18m, 6304.00m),
        new("Cera-Chem", "Construction Chemicals", "CERA PLAST CT 10", "50 Kgs", "CER-PLASTCT10-50K", "38244090", "PCS", 18m, 1861.76m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY - 63", "Golden Yellow / 1 Kg", "CER-POXY63-GYEL-1K", "38244010", "PCS", 18m, 568.00m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY - 63", "Lime Yellow / 1 Kg", "CER-POXY63-LYEL-1K", "38244010", "PCS", 18m, 568.00m),

        // MYK Laticrete
        new("MYK Laticrete", "Tile Adhesives", "Thinset Adhesive", "Grey - 20 Kg", "10ADCC303G-20K", "32141000", "BAG", 18m, 180.25m),
        new("MYK Laticrete", "Tile Adhesives", "315 PLUS Adhesive", "White - 20kg", "10ADCC315PW-20K", "32141000", "BAG", 18m, 558.50m),
        new("MYK Laticrete", "Tile Adhesives", "325 HIGH FLEX Adhesive", "White - 20kg", "10ADCC325HFW-20K", "32141000", "BAG", 18m, 757.65m),
        new("MYK Laticrete", "Tile Adhesives", "L 335 Adhesive", "White - 20kg Bag", "10ADCM335W-20K", "32141000", "BAG", 18m, 978.47m),
        new("MYK Laticrete", "Tile Grouts", "Sanded Grout", "Dusty Rose - 1 Kg", "10GRCU654-1K", "32141000", "PAC", 18m, 363.68m),
        new("MYK Laticrete", "Tile Grouts", "Sanded Grout", "Antique White - 1 Kg", "10GRCU623-1K", "32141000", "PAC", 18m, 363.68m),
        new("MYK Laticrete", "Tile Grouts", "Sanded Grout", "Sand Stone - 1 Kg", "10GRCU653-1K", "32141000", "PAC", 18m, 363.68m),
        new("MYK Laticrete", "Tile Grouts", "Unsanded Grout", "Bright White - 1 Kg", "10GRCU644-1K", "32141000", "PAC", 18m, 367.88m),
        new("MYK Laticrete", "Epoxy Grouts", "Glitter Powder", "Amazon Red Gold - 0.83Kg", "10GREDF22FF-0.83K", "32141000", "PAC", 18m, 259.77m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Inca Gold - 0.75Kg", "10GREE711-0.75K", "32141000", "PAC", 18m, 103.04m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Antique White - 0.75Kg", "10GREE723-0.75K", "32141000", "PAC", 18m, 104.23m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Antique White - 3.75Kg", "10GREE723-3.75K", "32141000", "PAC", 18m, 477.36m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Silver Shadow - 1 Kg", "10GREK1488-1K", "32141000", "PIL", 18m, 584.47m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Antique White - 1 Kg", "10GREK1423-1K", "32141000", "PIL", 18m, 591.22m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Silk - 1 Kg", "10GREK1403-1K", "32141000", "PIL", 18m, 591.22m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Midnight Black - 1 Kg", "10GREK1422-1K", "32141000", "PIL", 18m, 591.22m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Platinum - 1 Kg", "10GREK1442-1K", "32141000", "PIL", 18m, 591.22m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Bright White - 1 Kg", "10GREK1444-1K", "32141000", "PIL", 18m, 591.22m),
        new("MYK Laticrete", "Tapes & Abrasives", "Narrow Levelling Wedges", "Standard", "10ATLWLVW3MD-60N", "39199090", "PAC", 18m, 796.63m),

        // Somany (Sanitaryware & Bathware)
        new("Somany", "Sanitaryware", "TRAP P NON ISI", "B.WT", "17118001991101", "69109000", "PCS", 18m, 145.20m, 330.00m),
        new("Somany", "Sanitaryware", "CASPER PRO BASIN", "B.WT", "17111005091101", "69109000", "PCS", 18m, 2299.00m, 4180.00m),
        new("Somany", "Sanitaryware", "KAMP WASH DOWN OPT S-220MM", "B.WT (MT)", "17112016315101", "69109000", "PCS", 18m, 4835.60m, 10990.00m),
        new("Somany", "Sanitaryware", "HYDERA FLOOR MOUNTED CABINET", "Standard", "17116006099114", "94038900", "PCS", 18m, 6391.00m, 11620.00m),
        new("Somany", "Sanitaryware", "HYDERA MIRROR", "Standard", "17117015061101", "70099200", "PCS", 18m, 1480.00m, 2690.00m),
        new("Somany", "Sanitaryware", "OLIVIA NEO ART BASIN (HL)", "B.WT", "17111002665101", "69109000", "PCS", 18m, 1447.60m, 3290.00m),
        new("Somany", "Sanitaryware", "ARIA ART BASIN", "B.WT", "17111002082101", "69109000", "PCS", 18m, 499.98m, 2190.00m),
        new("Somany", "Sanitaryware", "LEO BASIN 380X300 MM", "B.WT", "17111005018101", "69109000", "PCS", 18m, 695.20m, 1580.00m),
        new("Somany", "Sanitaryware", "OPTIMUS PRIME SIPHONIC 5D OPT S-220MM", "Standard", "17112016207101", "69109000", "PCS", 18m, 5299.71m, 14990.00m),
        new("Somany", "Sanitaryware", "EMBLEY VORTEX SIPHNIC OPT S-220MM", "QQ S/C", "17112016392101", "69109000", "PCS", 18m, 6100.26m, 16990.00m),
        new("Somany", "Sanitaryware", "SOLARO RIMLS WSH/DOWN OPT S-220MM", "B.WT", "17112016353101", "69109000", "PCS", 18m, 5495.60m, 12490.00m),
        new("Somany", "Sanitaryware", "ORISSA PAN 20\"", "B.WT", "17118001162101", "69109000", "PCS", 18m, 937.20m, 2130.00m),
        new("Somany", "Sanitaryware", "ASIAN PAN", "B.WT", "17118001158101", "69109000", "PCS", 18m, 1218.80m, 2770.00m),
        new("Somany", "Sanitaryware", "STANDARD PLUS SEAT COVER", "B.WT", "17118001191101", "39222000", "PCS", 18m, 453.00m, 1090.00m),
        new("Somany", "Sanitaryware", "ELANO OPT 220MM 3D SIPHONIC RIMLESS", "B.WT", "17112016352101", "69109000", "PCS", 18m, 4730.06m, 11990.00m),
        new("Somany", "Bathware & Faucets", "JUPITER HIGH PILLAR COCK", "Chrome", "272211420101", "84818020", "PCS", 18m, 1752.75m, 3075.00m),
        new("Somany", "Bathware & Faucets", "OLIVE BIB COCK", "Chrome", "272210330021", "84818020", "PCS", 18m, 543.60m, 1510.00m),
        new("Somany", "Bathware & Faucets", "STELLA PVC H/FAUCET TUBE & HOOK", "Black", "272150680361", "39221000", "PCS", 18m, 809.40m, 1420.00m),
        new("Somany", "Bathware & Faucets", "MAIZE SHOWER", "Square 8\"", "272220730371", "39221000", "PCS", 18m, 1482.00m, 2600.00m),
        new("Somany", "Bathware & Faucets", "SLIM RAIN SHOWER", "Round 6\"", "272220420041", "73249000", "PCS", 18m, 934.80m, 1640.00m),
        new("Somany", "Bathware & Faucets", "DUAL FLOW CON FLUSH VALVE", "Round 32mm", "272150050061", "84818020", "PCS", 18m, 3169.20m, 5560.00m),
        new("Somany", "Bathware & Faucets", "SINGLE LEVER CONC DVRTR BODY", "Regular", "272110050021", "84818020", "PCS", 18m, 2166.00m, 3800.00m),
        new("Somany", "Bathware & Faucets", "CONCEALED BODY STOP COCK", "20mm Regular", "272150610131", "84818020", "PCS", 18m, 758.10m, 1330.00m),
        new("Somany", "Bathware & Faucets", "CP HEALTH FAUCET ABS WT FLEX TUBE", "1 Mtr", "272150680021", "84818020", "PCS", 18m, 632.70m, 1110.00m),
        new("Somany", "Bathware & Faucets", "HEMEL SINK COCK WITH FLEXIBLE SPOUT", "Black", "272211250311", "84818020", "PCS", 18m, 1960.80m, 3440.00m),
        new("Somany", "Bathware & Faucets", "JUPITER LONG NOSE BIB COCK", "Chrome", "272211420041", "84818020", "PCS", 18m, 917.70m, 1610.00m),
        new("Somany", "Bathware & Faucets", "JUPITER BIB COCK", "Chrome", "272211420051", "84818020", "PCS", 18m, 812.25m, 1425.00m),
        new("Somany", "Bathware & Faucets", "JUPITER ANGULAR STOP COCK", "Chrome", "272211420081", "84818020", "PCS", 18m, 627.00m, 1100.00m),
        new("Somany", "Bathware & Faucets", "JUPITER TWO WAY BIB COCK", "Chrome", "272211420061", "84818020", "PCS", 18m, 1140.00m, 2000.00m),
        new("Somany", "Bathware & Faucets", "JUPITER UPPER PART FR CON STOP COCK", "Chrome", "272211420091", "84818020", "PCS", 18m, 330.60m, 580.00m),
        new("Somany", "Bathware & Faucets", "OLIVE ANGULAR STOP COCK", "Chrome", "272210330041", "84818020", "PCS", 18m, 482.40m, 1340.00m),
        new("Somany", "Bathware & Faucets", "OLIVE TELEPHONIC SHOWER", "Chrome", "272220330021", "39221000", "PCS", 18m, 564.30m, 990.00m),
        new("Somany", "Bathware & Faucets", "SS SHOWER ARM WTH WALL BRACKET", "Square 300mm", "272220400081", "39221000", "PCS", 18m, 598.50m, 1050.00m),
        new("Somany", "Bathware & Faucets", "CLICK CLACK WASTE COUPLING", "Brass", "272150830011", "74199930", "PCS", 18m, 609.90m, 1070.00m),
        new("Somany", "Bathware & Faucets", "ECHO WASTE COUPLING FULLTHREAD", "Brass", "272150830031", "74199930", "PCS", 18m, 370.50m, 650.00m),
        new("Somany", "Bathware & Faucets", "PVC HOSE", "2 Feet", "272150050451", "39171010", "PCS", 18m, 74.10m, 130.00m),
        new("Somany", "Bathware & Faucets", "SLIM RAIN SHOWER", "Round 10\"", "272220420011", "73249000", "PCS", 18m, 2359.80m, 4140.00m),
        new("Somany", "Bathware & Faucets", "SLIM RAIN SHOWER", "Square 10\"", "272220420061", "73249000", "PCS", 18m, 2046.30m, 3590.00m),
        new("Somany", "Bathware & Faucets", "SLIM RAIN SHOWER", "Round 8\"", "272220420051", "73249000", "PCS", 18m, 1219.80m, 2140.00m),
        new("Somany", "Bathware & Faucets", "SLIM RAIN SHOWER", "Square 8\"", "272220420101", "73249000", "PCS", 18m, 1151.40m, 2020.00m),
        new("Somany", "Bathware & Faucets", "SLIM RAIN SHOWER", "Square 6\"", "272220420091", "73249000", "PCS", 18m, 969.00m, 1700.00m),
        new("Somany", "Bathware & Faucets", "ECHO WASTE COUPLING SS", "Stainless Steel", "272150830111", "73249000", "PCS", 18m, 142.50m, 250.00m),
        new("Somany", "Bathware & Faucets", "SS SHOWER ARM", "6 Inch", "272220400021", "73249000", "PCS", 18m, 142.50m, 250.00m),
        new("Somany", "Bathware & Faucets", "SS SHOWER ARM WITH FLANGE", "225mm", "272220400131", "73249000", "PCS", 18m, 228.00m, 400.00m),
        new("Somany", "Bathware & Faucets", "SS FLANGE", "Standard", "272160811481", "84818020", "PCS", 18m, 17.10m, 30.00m),

        // Asian Paints (from new supplier purchase invoices in Supplier-Order(Purchase))
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB-17C - 900 Ml", "0012B102214", "320910", "CAN", 18m, 317.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB 11 S - 19.5 Ltr", "0012OB17481", "320910", "PIL", 18m, 5670.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Ace Sparc Super White", "20 Ltr", "67162022320", "320910", "PIL", 18m, 2200.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Ace Exterior Emulsion", "AC2G - 20 Ltr", "00519608320", "320910", "PIL", 18m, 3409.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "TE2 - 20 Ltr", "00579290320", "320910", "PIL", 18m, 2917.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "TE2 - 4 Ltr", "00579290240", "320910", "CAN", 18m, 636.00m),
        new("Asian Paints", "Waterproofing", "AP Damp Sheath Interior Classic White", "4 Ltr", "55030959240", "320910", "CAN", 18m, 706.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "Br White - 200 Ml", "00260912120", "320890", "CAN", 18m, 71.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "Deep Mahogany - 1 Ltr", "00014284210", "320890", "CAN", 18m, 274.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Phirozi - 1 Ltr", "56580121210", "320890", "CAN", 18m, 252.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Br White - 500 Ml", "56580912150", "320890", "CAN", 18m, 145.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "P.O. Red - 500 Ml", "56580518150", "320890", "CAN", 18m, 147.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP WoodTech Touchwood Int/Ext Gloss", "Clear - 1 Ltr", "05620000210", "320890", "CAN", 18m, 283.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Water Tint Colorant", "Deep Yellow - 1 Ltr", "67923558210", "321390", "CAN", 18m, 1536.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Water Tint Colorant", "WT Magenta - 1 Ltr", "67926338210", "321390", "CAN", 18m, 1013.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Water Tint Colorant", "Bright Red - 1 Ltr", "67926902210", "321390", "CAN", 18m, 515.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Water Tint Colorant", "Bright Orange Yellow - 1 Ltr", "67926903210", "321390", "CAN", 18m, 551.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Water Tint Colorant", "WT Black - 1 Ltr", "67926904210", "321390", "CAN", 18m, 411.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Water Tint Colorant", "Bright Yellow - 1 Ltr", "67926905210", "321390", "CAN", 18m, 572.00m),

        // Asian Paints & Cera-Chem (Remaining items from 17-Dec Supplier-Order(Purchase) bills)
        new("Asian Paints", "Enamels & Wood Finishes", "AP Epoxy 1K SKPS", "Grey - 1 Ltr", "1C260607210", "320820", "CAN", 18m, 263.00m),
        new("Asian Paints", "Primers & Undercoats", "AP TruCare Yellow Metal Primer", "Yellow - 1 Ltr", "10870339210", "320820", "CAN", 18m, 230.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Ace Exterior Emulsion", "AC17G - 900 Ml", "00519605192", "320910", "CAN", 18m, 208.00m),
        new("Asian Paints", "Primers & Undercoats", "AP Decoprime Primer WT", "Pure White - 20 Ltr", "03602050320", "320910", "PIL", 18m, 2774.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion Shyne", "White - 20 Ltr", "00460908320", "320910", "PIL", 18m, 3551.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Floor Guard", "FG1C - 950 Ml", "5443OC12211", "320910", "CAN", 18m, 357.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Floor Guard", "FG1C - 3.8 Ltr", "5443OC12239", "320910", "CAN", 18m, 1404.00m),
        new("Asian Paints", "Paint Tools & Samples", "Textured Jacquard in Stucco-300", "Standard", "ROTX300STUCCO169", "630419", "PCS", 18m, 1360.00m),
        new("Asian Paints", "Waterproofing", "AP Damp Sheath Interior Classic White", "10 Ltr", "55030959310", "320910", "PIL", 18m, 1665.00m),

        new("Cera-Chem", "Waterproofing", "CERA PROOF IWP LIQUID", "1 Kg", "CER-PROOFIWP-1K", "38244090", "PCS", 18m, 105.00m),
        new("Cera-Chem", "Waterproofing", "CERA PROOF IWP LIQUID", "5 Kg", "CER-PROOFIWP-5K", "38244090", "PCS", 18m, 378.00m),
        new("Cera-Chem", "Construction Chemicals", "CERA SPACERS (100 NOS)", "2 mm", "CER-SPACER-2MM", "39259090", "PAC", 18m, 46.50m),
        new("Cera-Chem", "Construction Chemicals", "CERA SPACERS (100 NOS)", "3 mm", "CER-SPACER-3MM", "39259090", "PAC", 18m, 46.50m),
        new("Cera-Chem", "Waterproofing", "CERA BITOPLAST", "2 Kg", "CER-BITOPLAST-2K", "27150090", "PCS", 18m, 246.50m),
        new("Cera-Chem", "Waterproofing", "CERA BITOPLAST", "20 Kg", "CER-BITOPLAST-20K", "27150090", "PIL", 18m, 2387.00m),
        new("Cera-Chem", "Waterproofing", "CERA PLUG", "1 Kg", "CER-PLUG-1K", "38244090", "PCS", 18m, 81.50m),

        // GREE (Additional items from GREE - 01.pdf; existing 7 GREE SKUs deduplicated)
        new("GREE", "Tapes & Abrasives", "GREE BOPP Tape 3\" X 40 Mtr", "Brown", "GRE-BOPP-BRN-3X40", "39199010", "ROL", 18m, 31.97m),
        new("GREE", "Tapes & Abrasives", "14\" Cut Of Wheel Double Net", "Green", "GRE-CUTWHEEL-14GRN", "68042290", "PCS", 18m, 96.04m),
        new("GREE", "Adhesives & Sealants", "Gree GP Silicone Sealants", "White", "GRE-GPSIL-WHT", "32149090", "PCS", 18m, 88.20m),
        new("GREE", "Adhesives & Sealants", "Gree GP Silicone Sealants", "Black", "GRE-GPSIL-BLK", "32149090", "PCS", 18m, 88.20m),
        new("GREE", "Adhesives & Sealants", "GREE PVC 1008 Solvent Cement", "50ml", "GRE-SOLV1008-50ML", "35061000", "CAN", 18m, 25.14m),
        new("GREE", "Adhesives & Sealants", "GREE PVC 1008 Solvent Cement", "100ml", "GRE-SOLV1008-100ML", "35061000", "CAN", 18m, 38.17m),
        new("GREE", "Adhesives & Sealants", "GREE PVC 1008 Solvent Cement", "200ml", "GRE-SOLV1008-200ML", "35061000", "CAN", 18m, 59.58m),
        new("GREE", "Paints & Sprays", "GREE Spray Paint 40", "White 400ml", "GRE-SPRAY40-WHT", "32089090", "CAN", 18m, 88.20m),
        new("GREE", "Paints & Sprays", "GREE Spray Paint 131", "Suzuki Red 400ml", "GRE-SPRAY131-SRED", "32089090", "CAN", 18m, 88.20m),
        new("GREE", "Paints & Sprays", "GREE Spray Paint 36", "Silver 400ml", "GRE-SPRAY36-SLV", "32089090", "CAN", 18m, 88.20m),
        new("GREE", "Paints & Sprays", "GREE Spray Paint 35", "Gold 400ml", "GRE-SPRAY35-GLD", "32089090", "CAN", 18m, 117.60m),
        new("GREE", "Paints & Sprays", "GREE Spray Paint 1005", "F.Yellow 400ml", "GRE-SPRAY1005-FYLW", "32089090", "CAN", 18m, 117.60m),
        new("GREE", "Plumbing Tapes & Sealants", "GREE PTFE Teflon Tape", "12mm x 10Mtr Yellow", "GRE-PTFE-12X10-YLW", "39209949", "ROL", 18m, 8.33m),
        new("GREE", "Plumbing Tapes & Sealants", "GREE PTFE Teflon Tape", "19mm x 10Mtr White", "GRE-PTFE-19X10-WHT", "39209949", "ROL", 18m, 13.23m),

        // Spark Electricals / Miller / GEM / REO / Hi-Fi / Orbit (ELECTRICAL 16, 17, 22 & PS4 TRADERS -06)
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Bend", "1 Inch", "SPK-CONDUIT-BEND-1", "39174000", "PCS", 18m, 6.90m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Bend", "3/4 Inch", "SPK-CONDUIT-BEND-34", "39174000", "PCS", 18m, 5.20m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "HMS PVC Conduit Pipe FNLX", "1 Inch", "SPK-PIPE-HMS-1", "39172390", "PCS", 18m, 86.44m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "HMS PVC Conduit Pipe FNLX", "3/4 Inch", "SPK-PIPE-HMS-34", "39172390", "PCS", 18m, 57.63m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Pipe 1.5mm FNLX", "1 Inch", "SPK-PIPE-15MM-1", "39174000", "PCS", 18m, 62.71m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Pipe 1.5mm FNLX", "3/4 Inch", "SPK-PIPE-15MM-34", "39174000", "PCS", 18m, 40.68m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Junction Box", "1 Inch", "SPK-JUNBOX-PVC-1", "39174000", "PCS", 18m, 13.22m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Junction Box", "3/4 Inch", "SPK-JUNBOX-PVC-34", "39174000", "PCS", 18m, 11.50m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Depth Box", "1 Inch", "SPK-DEPTHBOX-1", "39174000", "PCS", 18m, 16.10m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Depth Box", "3/4 Inch", "SPK-DEPTHBOX-34", "39174000", "PCS", 18m, 15.52m),
        new("Spark Electricals", "LED Lights & Luminaires", "Spot Light Box", "Standard", "SPK-SPOTBOX", "94051090", "PCS", 18m, 27.00m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Fan Metal Box Heavy", "Standard", "SPK-FANBOX-HVY", "85381090", "PCS", 18m, 104.00m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Ceiling Fan Hook", "Standard", "SPK-FANHOOK", "59100090", "PCS", 18m, 49.53m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Elbow", "1 Inch", "SPK-ELBOW-PVC-1", "39174000", "PCS", 18m, 3.00m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Elbow", "3/4 Inch", "SPK-ELBOW-PVC-34", "39174000", "PCS", 18m, 2.20m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Tee", "1 Inch", "SPK-TEE-PVC-1", "39174000", "PCS", 18m, 4.80m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Tee", "3/4 Inch", "SPK-TEE-PVC-34", "39174000", "PCS", 18m, 4.20m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Conduit Saddle Clamp", "3/4 Inch", "SPK-CLAMP-34", "84249000", "PCS", 18m, 1.86m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Conduit Saddle Clamp", "1 Inch", "SPK-CLAMP-1", "84249000", "PCS", 18m, 2.35m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Wall Cutter Blade", "5 Inch", "SPK-WALLCUTTER-5", "82023900", "PCS", 18m, 118.00m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Hacksaw Blade", "1 Inch", "SPK-HACKBLADE-1", "82029990", "PCS", 18m, 9.75m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Hacksaw Blade", "1/2 Inch", "SPK-HACKBLADE-12", "82029990", "PCS", 18m, 7.63m),
        new("Miller", "Switches & Modular Accessories", "Miller Dummy Sheet", "4M", "MIL-DUMMY-4M", "85389000", "PCS", 18m, 32.00m),
        new("Miller", "Switches & Modular Accessories", "Miller Dummy Sheet", "12M", "MIL-DUMMY-12M", "85389000", "PCS", 18m, 54.50m),
        new("Miller", "Switches & Modular Accessories", "Miller Dummy Sheet", "6M (8x4)", "MIL-DUMMY-6M", "85389000", "PCS", 18m, 39.85m),
        new("Miller", "Switches & Modular Accessories", "Miller Dummy Sheet", "8M", "MIL-DUMMY-8M", "85389000", "PCS", 18m, 48.65m),
        new("Miller", "Switches & Modular Accessories", "Miller Dummy Sheet", "1/2M", "MIL-DUMMY-1_2M", "85389000", "PCS", 18m, 20.20m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Cable Reel", "2 Way", "SPK-REEL-2WAY", "39239090", "PCS", 18m, 3.45m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Cable Reel", "4 Way", "SPK-REEL-4WAY", "39239090", "PCS", 18m, 6.32m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Forcelink Reel", "1 Inch", "SPK-REEL-FORCELINK-1", "39239090", "PCS", 18m, 3.33m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Coupling", "1 Inch", "SPK-COUPLING-PVC-1", "39174000", "PCS", 18m, 4.20m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "PVC Conduit Coupling", "3/4 Inch", "SPK-COUPLING-PVC-34", "39174000", "PCS", 18m, 3.00m),
        new("GEM", "MCBs & Distribution Boards", "GEM Single Phase Meter Box", "261132 OG1", "261132OG1", "85371000", "PCS", 18m, 1540.50m),
        new("Spark Electricals", "MCBs & Distribution Boards", "Electrical Meter Board", "15 x 12 Inch", "SPK-MBOARD-15X12", "44219950", "PCS", 5m, 125.00m),
        new("GEM", "Switches & Modular Accessories", "GEM 32A Fuse Carrier", "32A", "414032", "85365090", "PCS", 18m, 148.30m),
        new("V-Guard", "Wires & Cables", "V-Guard 7/20 CTS Wire 4 Sqmm", "Loose (Per Mtr)", "VG-CTS-720-MTR", "85446090", "MTR", 18m, 73.73m),
        new("Spark Electricals", "Wires & Cables", "GI Binding Wire 7/20", "Per Kg", "SPK-GIWIRE-720", "85446090", "KGS", 18m, 169.51m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Porcelain Egg Insulator Reel", "Standard", "SPK-EGG-INSULATOR", "85462050", "PCS", 18m, 5.93m),
        new("Miller", "MCBs & Distribution Boards", "Miller Metal Enclosure", "2 Way", "MIL-ENCL-2WAY", "85362090", "PCS", 18m, 135.60m),
        new("REO", "MCBs & Distribution Boards", "REO 40A DP Isolator", "40A DP", "REO-ISOLATOR-40A-DP", "85362030", "PCS", 18m, 360.16m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "Electrical T-Bolt", "Standard", "SPK-TBOLT", "73181500", "PCS", 18m, 12.71m),
        new("Miller", "Switches & Modular Accessories", "Miller Surface Box", "6M", "MIL-SURFBOX-6M", "85389000", "PCS", 18m, 63.56m),
        new("Hi-Fi", "Switches & Modular Accessories", "Hi-Fi 20A Switch with Indicator", "3053", "HIFI-3053-20A", "85361010", "PCS", 18m, 53.01m),
        new("Hi-Fi", "Switches & Modular Accessories", "Hi-Fi 16A E-Class Socket", "30020", "HIFI-30020-16A", "85366910", "PCS", 18m, 75.00m),
        new("Orbit", "Switches & Modular Accessories", "Orbit Angle/Batten Fancy Holder", "Standard", "ORB-HOLDER-FANCY", "85361010", "PCS", 18m, 29.66m),
        new("Spark Electricals", "Electrical Conduits & Fittings", "GI Service Pipe", "3/4 Inch", "SPK-GIPIPE-34", "73079210", "PCS", 18m, 677.96m),

        // GM Modular Fans (PS4 TRADER -01)
        new("GM Modular", "Electrical Fans & Bells", "GM Volt Ultra Ceiling Fan 1200mm", "Matt Brown", "GM-FAN-VOLTULT-1200BR", "84145120", "PCS", 18m, 1483.13m),
        new("GM Modular", "Electrical Fans & Bells", "GM Comet Ceiling Fan 48\"", "Matt Brown", "GM-FAN-COMET-48BRN", "84145120", "PCS", 18m, 1398.38m),
        new("GM Modular", "Electrical Fans & Bells", "GM Dyno Pro Pedestal Fan 16\"", "White", "GM-FAN-PL16-DYNOPRO-WH", "84145190", "PCS", 18m, 2712.00m),
        new("GM Modular", "Electrical Fans & Bells", "GM Nora Wall Fan 400mm", "White/SEB", "GM-FAN-NORA400-WH", "84145190", "PCS", 18m, 2357.75m),
        new("GM Modular", "Electrical Fans & Bells", "GM Dyno Pro Table Fan 400mm", "White", "GM-FAN-TBL400-DYNOPRO-WH", "84145190", "PCS", 18m, 2313.68m),
        new("GM Modular", "Electrical Fans & Bells", "GM Rapido Ventilating Fan 225mm", "Grey", "EFS851309DMNGY", "84145190", "PCS", 18m, 1144.12m),
        new("GM Modular", "Electrical Fans & Bells", "GM Rapido Ventilating Fan 300mm", "Standard", "GM-VENT-RAPIDO-300", "84145190", "PCS", 18m, 1347.53m),
        new("GM Modular", "Electrical Fans & Bells", "GM Trigo Axial Exhaust Fan 150mm", "White", "AFS750106DMNWH", "84145190", "PCS", 18m, 748.34m),
        new("GM Modular", "Electrical Fans & Bells", "GM Volt Ceiling Fan 900mm", "Brown", "GM-FAN-VOLT-900BRN", "84145120", "PCS", 18m, 1517.02m),
        new("GM Modular", "Electrical Fans & Bells", "GM Opus Prime 48\" BLDC Ceiling Fan", "Golden Dun", "GM-FAN-OPUS48-BLDC-GLD", "84145120", "PCS", 18m, 3614.59m),

        // AV Switches, Regulators, Frames, Holders, Plug Tops, Surface Boxes & MCBs (PS4 01..03, 14 & ELECTRICAL 21)
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 6A 1-Way Switch", "A101 White", "A101WH", "85365020", "PCS", 18m, 13.56m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 6A 2-Way Switch", "A102 White", "A102WH", "85365020", "PCS", 18m, 39.83m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 6A 3-Pin Socket", "A133A", "A133A", "85365020", "PCS", 18m, 28.82m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 6A 1M Bell Push", "A103", "A103", "85365020", "PCS", 18m, 42.38m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 16A 1-Way Switch w/ Indicator", "A108", "A108", "85365020", "PCS", 18m, 56.78m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 16A 2-in-1 Socket", "A136", "A136", "85366910", "PCS", 18m, 78.82m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 1M Mini Fan Regulator", "A141A", "A141A", "84149030", "PCS", 18m, 161.87m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 2M Fan Regulator", "A142A", "A142A", "84149030", "PCS", 18m, 183.06m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 6A Indicator", "A155", "A155", "85318000", "PCS", 18m, 30.51m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Dummy Blank Plate", "A154 White", "A154WH", "85381090", "PCS", 18m, 7.63m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "2M (4x4)", "A262WH", "85381090", "PCS", 18m, 48.31m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "3M (4x4)", "A263WH", "85381090", "PCS", 18m, 52.55m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "4M (6x4)", "A264WH", "85381090", "PCS", 18m, 66.95m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "6M (8x4)", "A265WH", "85381090", "PCS", 18m, 83.90m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "8M (10x4)", "A266WH", "85381090", "PCS", 18m, 105.94m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "10M (12x4)", "A267WH", "85381090", "PCS", 18m, 116.96m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "12M C/P (15x4)", "A268WH", "85381090", "PCS", 18m, 155.09m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "12M C/P (8x6)", "A269WH", "85381090", "PCS", 18m, 130.52m),
        new("AV Light", "Switches & Modular Accessories", "AV S-Wood White Modular Frame", "16M (10x6)", "A270WH", "85381090", "PCS", 18m, 174.59m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Pilot Ceiling Rose", "A511 White", "A511WH", "85366110", "PCS", 18m, 24.58m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Skirt Pendant Holder", "A513 White", "A513WH", "85366110", "PCS", 18m, 22.04m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Angle Holder", "A503 White", "A503WH", "85366110", "PCS", 18m, 27.12m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Batten Holder", "A504 White", "A504WH", "85366110", "PCS", 18m, 27.12m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 6A 3-Pin Plug Top", "A515", "A515", "85366910", "PCS", 18m, 50.00m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua 16A 3-Pin Plug Top", "A516", "A516", "85366910", "PCS", 18m, 79.67m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Surface Box", "2M", "A302WH", "85381090", "PCS", 18m, 39.83m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Surface Box", "3M", "A303WH", "85381090", "PCS", 18m, 45.77m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Surface Box", "4M", "A304WH", "85381090", "PCS", 18m, 54.24m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Surface Box", "6M", "A305WH", "85381090", "PCS", 18m, 69.50m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Surface Box", "8M Horizontal", "A306WHHZ", "85381090", "PCS", 18m, 85.60m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Surface Box", "9M", "A308WH", "85381090", "PCS", 18m, 97.46m),
        new("AV Light", "Switches & Modular Accessories", "AV Aqua Surface Box", "12M", "A309WH", "85381090", "PCS", 18m, 157.64m),
        new("AV Light", "MCBs & Distribution Boards", "AV Aqua SP Mini MCB", "10A (A159)", "A159-10A", "85362030", "PCS", 18m, 115.26m),
        new("AV Light", "MCBs & Distribution Boards", "AV Aqua SP Mini MCB", "16A (A159)", "A159-16A", "85362030", "PCS", 18m, 115.26m),
        new("AV Light", "MCBs & Distribution Boards", "AV Aqua SP Mini MCB", "20A (A159)", "A159-20A", "85365020", "PCS", 18m, 115.26m),
        new("AV Light", "MCBs & Distribution Boards", "AV Aqua SP Mini MCB", "25A (A159)", "A159-25A", "85362030", "PCS", 18m, 115.26m),

        // V-Guard Cables & Coils (ELECTRICAL 18 & PS4 TRADERS 03, 04, 15)
        new("V-Guard", "Wires & Cables", "V-Guard 1.0 Sqmm C+ Wire", "Yellow - 90 Mtr Coil", "VG-10-90M-YL", "85446090", "COL", 18m, 1691.62m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.0 Sqmm C+ Wire", "Red - 90 Mtr Coil", "VG-10-90M-RD", "85446090", "COL", 18m, 1691.62m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.0 Sqmm C+ Wire", "Green - 90 Mtr Coil", "VG-10-90M-GN", "85446090", "COL", 18m, 1691.62m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.0 Sqmm C+ Wire", "Black - 90 Mtr Coil", "VG-10-90M-BK", "85446090", "COL", 18m, 1691.62m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.0 Sqmm C+ Wire", "Blue - 90 Mtr Coil", "VG-10-90M-BL", "85446090", "COL", 18m, 1691.62m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.5 Sqmm C+ Wire", "Red - 90 Mtr Coil", "VG-15-90M-RD", "85446090", "COL", 18m, 2434.87m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.5 Sqmm C+ Wire", "Yellow - 90 Mtr Coil", "VG-15-90M-YL", "85446090", "COL", 18m, 2434.87m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.5 Sqmm C+ Wire", "Black - 90 Mtr Coil", "VG-15-90M-BK", "85446090", "COL", 18m, 2434.87m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.5 Sqmm C+ Wire", "Green - 90 Mtr Coil", "VG-15-90M-GN", "85446090", "COL", 18m, 2434.87m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.5 Sqmm C+ Wire", "Grey - 90 Mtr Coil", "VG-15-90M-GY", "85446090", "COL", 18m, 2434.87m),
        new("V-Guard", "Wires & Cables", "V-Guard 1.5 Sqmm C+ Wire", "Blue - 90 Mtr Coil", "VG-15-90M-BL", "85446090", "COL", 18m, 2434.87m),
        new("V-Guard", "Wires & Cables", "V-Guard 2.5 Sqmm C+ Wire", "Black - 90 Mtr Coil", "VG-25-90M-BK", "85446090", "COL", 18m, 3999.35m),
        new("V-Guard", "Wires & Cables", "V-Guard 2.5 Sqmm C+ Wire", "Blue - 90 Mtr Coil", "VG-25-90M-BL", "85446090", "COL", 18m, 3999.35m),
        new("V-Guard", "Wires & Cables", "V-Guard 2.5 Sqmm C+ Wire", "Green - 90 Mtr Coil", "VG-25-90M-GN", "85446090", "COL", 18m, 3999.35m),
        new("V-Guard", "Wires & Cables", "V-Guard 2.5 Sqmm C+ Wire", "Yellow - 90 Mtr Coil", "VG-25-90M-YL", "85446090", "COL", 18m, 3999.35m),
        new("V-Guard", "Wires & Cables", "V-Guard 4.0 Sqmm C+ Wire", "Blue - 90 Mtr Coil", "VG-40-90M-BL", "85446090", "COL", 18m, 6117.26m),
        new("V-Guard", "Wires & Cables", "V-Guard 4.0 Sqmm C+ Wire", "Red - 90 Mtr Coil", "VG-40-90M-RD", "85446090", "COL", 18m, 6117.26m),
        new("V-Guard", "Wires & Cables", "V-Guard 4.0 Sqmm C+ Wire", "Green - 90 Mtr Coil", "VG-40-90M-GN", "85446090", "COL", 18m, 6117.26m),
        new("V-Guard", "Wires & Cables", "V-Guard 4.0 Sqmm C+ Wire", "Black - 90 Mtr Coil", "VG-40-90M-BK", "85446090", "COL", 18m, 6117.26m),
        new("V-Guard", "Wires & Cables", "V-Guard 3/20 2.5 Sqmm CTS Submersible Cable", "White - 90 Mtr Coil", "VG-320-25-90M", "85446090", "COL", 18m, 4729.05m),
        new("V-Guard", "Wires & Cables", "V-Guard 3/20 2.5 Sqmm CTS Submersible Cable", "White - 450 Mtr Coil", "VG-320-25-450M", "85446090", "COL", 18m, 23645.25m),
        new("V-Guard", "Wires & Cables", "V-Guard 7/20 4 Sqmm CTS Submersible Wire", "White - 450 Mtr Coil", "VG-720-40-450M", "85446090", "COL", 18m, 35086.50m),
        new("V-Guard", "Wires & Cables", "V-Guard CAT6 Networking Cable", "Yellow - 305 Mtr Box", "VG-CAT6-305M-YL", "85442010", "COL", 18m, 10338.69m),

        // KEI Wires & Cables (ELECTRICAL 19 = 90M Coils; PS4 TRADERS 12 & 13 = 45M Coils)
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Black - 90 Mtr Coil", "KEI-10-90M-BK", "85446020", "COL", 18m, 1678.05m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Blue - 90 Mtr Coil", "KEI-10-90M-BL", "85446020", "COL", 18m, 1678.05m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Green - 90 Mtr Coil", "KEI-10-90M-GR", "85446020", "COL", 18m, 1678.05m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Red - 90 Mtr Coil", "KEI-10-90M-RD", "85446020", "COL", 18m, 1678.05m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Yellow - 90 Mtr Coil", "KEI-10-90M-YL", "85446020", "COL", 18m, 1678.05m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Black - 90 Mtr Coil", "KEI-15-90M-BK", "85446020", "COL", 18m, 2522.16m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Blue - 90 Mtr Coil", "KEI-15-90M-BL", "85446020", "COL", 18m, 2522.16m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Green - 90 Mtr Coil", "KEI-15-90M-GR", "85446020", "COL", 18m, 2522.16m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Red - 90 Mtr Coil", "KEI-15-90M-RD", "85446020", "COL", 18m, 2522.16m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Yellow - 90 Mtr Coil", "KEI-15-90M-YL", "85446020", "COL", 18m, 2522.16m),
        new("KEI", "Wires & Cables", "KEI 2.5 Sqmm Wire", "Black - 90 Mtr Coil", "KEI-25-90M-BK", "85446020", "COL", 18m, 4046.00m),
        new("KEI", "Wires & Cables", "KEI 2.5 Sqmm Wire", "Blue - 90 Mtr Coil", "KEI-25-90M-BL", "85446020", "COL", 18m, 4046.00m),
        new("KEI", "Wires & Cables", "KEI 2.5 Sqmm Wire", "Green - 90 Mtr Coil", "KEI-25-90M-GR", "85446020", "COL", 18m, 4046.00m),
        new("KEI", "Wires & Cables", "KEI 2.5 Sqmm Wire", "Red - 90 Mtr Coil", "KEI-25-90M-RD", "85446020", "COL", 18m, 4046.00m),
        new("KEI", "Wires & Cables", "KEI 2.5 Sqmm Wire", "Yellow - 90 Mtr Coil", "KEI-25-90M-YL", "85446020", "COL", 18m, 4046.00m),
        new("KEI", "Wires & Cables", "KEI 4.0 Sqmm Wire", "Black - 90 Mtr Coil", "KEI-40-90M-BK", "85446020", "COL", 18m, 6100.31m),
        new("KEI", "Wires & Cables", "KEI 4.0 Sqmm Wire", "Blue - 90 Mtr Coil", "KEI-40-90M-BL", "85446020", "COL", 18m, 6100.31m),
        new("KEI", "Wires & Cables", "KEI 4.0 Sqmm Wire", "Red - 90 Mtr Coil", "KEI-40-90M-RD", "85446020", "COL", 18m, 6100.31m),
        new("KEI", "Wires & Cables", "KEI 4.0 Sqmm Wire", "Yellow - 90 Mtr Coil", "KEI-40-90M-YL", "85446020", "COL", 18m, 6100.31m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Blue - 45 Mtr Coil", "KEI-10-45M-BL", "85446020", "COL", 18m, 728.85m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Black - 45 Mtr Coil", "KEI-10-45M-BK", "85446020", "COL", 18m, 728.85m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Green - 45 Mtr Coil", "KEI-10-45M-GR", "85446020", "COL", 18m, 728.85m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Red - 45 Mtr Coil", "KEI-10-45M-RD", "85446020", "COL", 18m, 728.85m),
        new("KEI", "Wires & Cables", "KEI 1.0 Sqmm Wire", "Yellow - 45 Mtr Coil", "KEI-10-45M-YL", "85446020", "COL", 18m, 728.85m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Green - 45 Mtr Coil", "KEI-15-45M-GR", "85446020", "COL", 18m, 1087.34m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Blue - 45 Mtr Coil", "KEI-15-45M-BL", "85446020", "COL", 18m, 1087.34m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Red - 45 Mtr Coil", "KEI-15-45M-RD", "85446020", "COL", 18m, 1087.34m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Grey - 45 Mtr Coil", "KEI-15-45M-GY", "85446020", "COL", 18m, 1087.34m),
        new("KEI", "Wires & Cables", "KEI 1.5 Sqmm Wire", "Black - 45 Mtr Coil", "KEI-15-45M-BK", "85446020", "COL", 18m, 1087.34m),
        new("KEI", "Wires & Cables", "KEI 2.5 Sqmm Wire", "Yellow - 45 Mtr Coil", "KEI-25-45M-YL", "85446020", "COL", 18m, 1734.00m),
        new("KEI", "Wires & Cables", "KEI 2.5 Sqmm Wire", "Blue - 45 Mtr Coil", "KEI-25-45M-BL", "85446020", "COL", 18m, 1734.00m),
        new("KEI", "Wires & Cables", "KEI 2.5 Sqmm Wire", "Green - 45 Mtr Coil", "KEI-25-45M-GR", "85446020", "COL", 18m, 1734.00m),
        new("KEI", "Wires & Cables", "KEI 4.0 Sqmm Wire", "Red - 45 Mtr Coil", "KEI-40-45M-RD", "85446020", "COL", 18m, 2576.40m),
        new("KEI", "Wires & Cables", "KEI 4.0 Sqmm Wire", "Black - 45 Mtr Coil", "KEI-40-45M-BK", "85446020", "COL", 18m, 2576.40m),
        new("KEI", "Wires & Cables", "KEI 6.0 Sqmm Wire", "Red - 45 Mtr Coil", "KEI-60-45M-RD", "85446020", "COL", 18m, 4582.43m),

        // AV Lights, REO Fans/DBs, Lisha Calling Bells, OSRAM LEDs (PS4 TRADERS 07..10)
        new("AV Light", "LED Lights & Luminaires", "AV Astro LED Batten", "22W Sleek White", "AV-ASTRO-22W-WH", "94054090", "PCS", 18m, 80.51m),
        new("AV Light", "LED Lights & Luminaires", "AV Astro LED Batten", "36W White", "AV-ASTRO-36W-WH", "94054010", "PCS", 18m, 233.05m),
        new("AV Light", "LED Lights & Luminaires", "AV 7W Vantage Spot Light", "Blue (L-063)", "L-063-BL", "94054090", "PCS", 18m, 63.56m),
        new("AV Light", "LED Lights & Luminaires", "AV 7W Vantage Spot Light", "Green (L-063)", "L-063-GR", "94054090", "PCS", 18m, 63.56m),
        new("AV Light", "LED Lights & Luminaires", "AV 7W Vantage Spot Light", "Pink (L-063)", "L-063-PK", "94054090", "PCS", 18m, 63.56m),
        new("AV Light", "LED Lights & Luminaires", "AV 7W Vantage Spot Light", "White (L-063)", "L-063-WH", "94054090", "PCS", 18m, 63.56m),
        new("AV Light", "LED Lights & Luminaires", "AV 7W Vantage Spot Light", "Warm White (L-063)", "L-063-WWH", "94054090", "PCS", 18m, 63.56m),
        new("AV Light", "LED Lights & Luminaires", "AV Avatar LED Street Light", "24W White (L-058)", "L-058-24W", "94054090", "PCS", 18m, 428.81m),
        new("AV Light", "LED Lights & Luminaires", "AV Avatar LED Street Light", "36W White (L-058)", "L-058-36W", "94054090", "PCS", 18m, 533.90m),
        new("AV Light", "LED Lights & Luminaires", "AV Nova LED Street Light", "50W White (L-059)", "L-059-50W-WH", "94054090", "PCS", 18m, 576.27m),
        new("AV Light", "LED Lights & Luminaires", "AV Aristo LED Flood Light", "30W White", "AV-ARISTO-30W-WH", "94054090", "PCS", 18m, 631.36m),
        new("AV Light", "LED Lights & Luminaires", "AV Amaze Outdoor LED Light", "10W Warm White (L-051-10)", "L-051-10", "94054900", "PCS", 18m, 279.66m),
        new("AV Light", "LED Lights & Luminaires", "AV Amaze Outdoor LED Light", "4W (L-051-2)", "L-051-2", "94054900", "PCS", 18m, 223.73m),
        new("AV Light", "LED Lights & Luminaires", "AV A-Pro LED Flood Light", "50W White (L-046)", "L-046-50-WH", "94054900", "PCS", 18m, 669.49m),
        new("AV Light", "LED Lights & Luminaires", "AV 0.5W LED Lamp", "Blue", "AV-05W-BL", "94054090", "PCS", 18m, 21.19m),
        new("AV Light", "LED Lights & Luminaires", "AV 0.5W LED Lamp", "White", "AV-05W-WH", "94054090", "PCS", 18m, 21.19m),
        new("AV Light", "LED Lights & Luminaires", "AV 0.5W LED Lamp", "Warm White", "AV-05W-WW", "94054900", "PCS", 18m, 21.19m),
        new("AV Light", "LED Lights & Luminaires", "AV 0.5W LED Lamp", "Orange", "AV-05W-OR", "94054090", "PCS", 18m, 21.19m),
        new("AV Light", "LED Lights & Luminaires", "AV 0.5W LED Lamp", "Pink", "AV-05W-PK", "94054090", "PCS", 18m, 21.19m),
        new("AV Light", "LED Lights & Luminaires", "AV 0.5W LED Lamp", "Red", "AV-05W-RD", "94054090", "PCS", 18m, 21.19m),
        new("AV Light", "LED Lights & Luminaires", "AV Avid LED Surface Light", "8W Round White (L-008)", "L-008-8W-RD-WH", "94054900", "PCS", 18m, 233.90m),
        new("AV Light", "LED Lights & Luminaires", "AV Avid LED Surface Light", "8W Square White (L-008)", "L-008-8W-SQ-WH", "94054900", "PCS", 18m, 233.90m),
        new("AV Light", "LED Lights & Luminaires", "AV Avid LED Surface Light", "15W Round White (L-008)", "L-008-15W-RD-WH", "94054900", "PCS", 18m, 326.27m),
        new("AV Light", "LED Lights & Luminaires", "AV Avid LED Surface Light", "15W Square White (L-008)", "L-008-15W-SQ-WH", "94054900", "PCS", 18m, 326.27m),
        new("AV Light", "LED Lights & Luminaires", "AV Avid LED Surface Light", "22W Round White (L-008)", "L-008-22W-RD-WH", "94054900", "PCS", 18m, 427.12m),
        new("AV Light", "LED Lights & Luminaires", "AV Avid LED Surface Light", "22W Square White (L-008)", "L-008-22W-SQ-WH", "94054900", "PCS", 18m, 427.12m),
        new("AV Light", "LED Lights & Luminaires", "AV Aero Bulkhead Light", "10W White", "AV-AERO-BH-10W", "94054090", "PCS", 18m, 101.70m),
        new("AV Light", "LED Lights & Luminaires", "AV Aero Bulkhead Light", "20W White", "AV-AERO-BH-20W", "94054090", "PCS", 18m, 146.61m),
        new("AV Light", "LED Lights & Luminaires", "AV 3W Mira J-Box Light", "Blue (L-061)", "L-061-BL", "94054090", "PCS", 18m, 48.31m),
        new("AV Light", "LED Lights & Luminaires", "AV 3W Mira J-Box Light", "Green (L-061)", "L-061-GR", "94054090", "PCS", 18m, 48.31m),
        new("AV Light", "LED Lights & Luminaires", "AV 3W Mira J-Box Light", "Pink (L-061)", "L-061-PK", "94054090", "PCS", 18m, 48.31m),
        new("AV Light", "LED Lights & Luminaires", "AV 3W Mira J-Box Light", "Warm White (L-061)", "L-061-WWH", "94054090", "PCS", 18m, 48.31m),
        new("AV Light", "LED Lights & Luminaires", "AV 3W Mira J-Box Light", "White (L-061)", "L-061-WH", "94054090", "PCS", 18m, 48.31m),
        new("AV Light", "LED Lights & Luminaires", "AV Rope Light 2835-120", "Blue (Per Mtr)", "AV-ROPE-2835-BL", "94054090", "MTR", 18m, 37.29m),
        new("AV Light", "LED Lights & Luminaires", "AV 35W LED Lamp", "White", "AV-35W-WH", "94054090", "PCS", 18m, 199.15m),
        new("REO", "Electrical Fans & Bells", "REO Utsav 48\" Ceiling Fan", "Brown", "FRCUT1SBRN48", "84145120", "PCS", 18m, 1423.73m),
        new("REO", "MCBs & Distribution Boards", "REO 40A 4-Way Phase/Sec Distribution Board", "40A 4-Way", "DRDSMHDOZ04040", "85371000", "PCS", 18m, 4491.53m),
        new("REO", "MCBs & Distribution Boards", "REO 63A 6-Way Phase/Sec Horiz. Distribution Board", "63A 6-Way", "DRDSMHDOZ06063", "85371000", "PCS", 18m, 6635.60m),
        new("REO", "MCBs & Distribution Boards", "REO 16-Way SPN Double Door DB", "16-Way", "DRDPSHODOW16", "85371000", "PCS", 18m, 1580.51m),
        new("REO", "MCBs & Distribution Boards", "REO 12-Way SPN Double Door DB", "12-Way", "DRDPSHODOW12", "85371000", "PCS", 18m, 1199.15m),
        new("REO", "MCBs & Distribution Boards", "REO 4-Way SPN DB", "4-Way", "DRDPSHODOW04", "85371000", "PCS", 18m, 711.86m),
        new("Lisha", "Electrical Fans & Bells", "Lisha Calling Bell Ultimo", "2214", "LSH-2214", "85311090", "PCS", 18m, 170.34m),
        new("Lisha", "Electrical Fans & Bells", "Lisha Calling Bell Mini Parrot", "2208", "LSH-2208", "85311090", "PCS", 18m, 151.69m),
        new("OSRAM", "LED Lights & Luminaires", "OSRAM 9W LED Lamp", "Standard", "AC4752800GF", "85395000", "PCS", 18m, 31.36m),
        new("OSRAM", "LED Lights & Luminaires", "OSRAM 12W LED Lamp", "Standard", "AC4896000GF", "85395000", "PCS", 18m, 67.80m),
        new("OSRAM", "LED Lights & Luminaires", "OSRAM 15W LED Lamp", "Standard", "AC4896600GF", "94054090", "PCS", 18m, 88.98m),
        new("OSRAM", "LED Lights & Luminaires", "OSRAM 23W LED Bulb", "Standard", "AC5454300GF", "85395000", "PCS", 18m, 156.78m),
        new("OSRAM", "LED Lights & Luminaires", "OSRAM 50W LED Lamp", "Standard", "AC2385500GF", "85395000", "PCS", 18m, 368.64m),
        new("OSRAM", "LED Lights & Luminaires", "OSRAM 9W LED Emergency Lamp", "Rechargeable", "AC2247600GF", "85395000", "PCS", 18m, 203.39m),
        new("OSRAM", "LED Lights & Luminaires", "OSRAM 12W LED Emergency Lamp", "Rechargeable", "AC4022400GF", "85395000", "PCS", 18m, 224.58m),
        new("OSRAM", "LED Lights & Luminaires", "OSRAM 15W LED Emergency Lamp", "Rechargeable", "AC6044700GF", "94054090", "PCS", 18m, 338.98m),

        // PS4 Plumbing / Bathware & Fittings (ELECTRICAL 20 & PS4 TRADERS 11, 12; deduped SINK COUPLER AS 012)
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Wall Mixer CO 013", "Standard", "CO013", "39172190", "PCS", 18m, 836.48m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Water Tank Filter WT001", "1.25 Inch", "WT001-125", "39172190", "PCS", 18m, 725.46m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Sink Coupler AS 012", "Standard", "AS012", "741820", "PCS", 18m, 112.72m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Foot Valve -M (V009)", "1 Inch", "V009-1IN", "39172190", "PCS", 18m, 62.72m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Foot Valve -M (V009)", "3/4 Inch", "V009-34IN", "39172390", "PCS", 18m, 59.33m),
        new("PS4 Plumbing", "Plumbing Sanitary & Bathroom Fittings", "Rain Shower Ivory with Honey", "6 Inch (S004)", "S004-6IN", "39229000", "PCS", 18m, 414.45m),
        new("PS4 Plumbing", "Plumbing Sanitary & Bathroom Fittings", "Rain Shower Ivory with Honey", "5 Inch (S004)", "S004-5IN", "39229000", "PCS", 18m, 621.00m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Bib Tap Squaro SQ001", "Standard", "SQ001", "39172190", "PCS", 18m, 88.56m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Bib Tap T Small", "Standard", "PS4-BIBTAP-TSML", "39172190", "PCS", 18m, 66.11m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Bib Tap Economy E001", "White", "E001", "39172190", "PCS", 18m, 80.51m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Bib Tap Long Body Economy E003", "Standard", "E003", "39172190", "PCS", 18m, 115.26m),
        new("PS4 Plumbing", "Plumbing Sanitary & Bathroom Fittings", "Health Faucet Coral CO 015", "1.5 Mtr", "CO015-15M", "39172190", "PCS", 18m, 241.55m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Pillar Tap Premium Economy E009", "Standard", "E009", "39172190", "PCS", 18m, 132.21m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Angle Valve Economy E007", "Standard", "E007", "39172190", "PCS", 18m, 82.21m),
        new("PS4 Plumbing", "Plumbing Sanitary & Bathroom Fittings", "New Shower 8\" Arm S001", "8 Inch", "S001-8IN", "39229000", "PCS", 18m, 128.82m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Two Way Angle Valve Economy E006", "Standard", "E006", "39172190", "PCS", 18m, 199.16m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Two Way Tap Economy E005", "Standard", "E005", "39172190", "PCS", 18m, 211.88m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "PVC Connection Tube WP005", "1.5 Ft", "WP005-15FT", "39172190", "PCS", 18m, 48.31m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "PVC Connection Tube WP005", "2 Ft", "WP005-2FT", "39172190", "PCS", 18m, 58.50m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "PVC Connection Tube WP005", "2.5 Ft", "WP005-25FT", "39172190", "PCS", 18m, 66.11m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "PVC Connection Tube WP005", "1 Mtr", "WP005-1MTR", "39172190", "PCS", 18m, 75.43m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "PVC Connection Tube WP005", "1.5 Mtr", "WP005-15MTR", "39172190", "PCS", 18m, 98.47m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Collapsible Waste Pipe WP002", "Standard", "WP002", "39249010", "PCS", 18m, 52.55m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Garden Tap Economy E004", "Standard", "E004", "39172190", "PCS", 18m, 98.35m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Garden Hose WP009 (30 Mtr)", "1 Inch", "WP009-1IN", "39172190", "ROL", 18m, 1496.69m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Garden Hose WP009 (30 Mtr)", "3/4 Inch", "WP009-34IN", "39172190", "ROL", 18m, 1071.24m),
        new("PS4 Plumbing", "Plumbing Tapes & Sealants", "Teflon Tape AS013", "1/2 Inch x 10 Mtr", "AS013", "392091", "ROL", 18m, 11.02m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "RPVC Ball Valve", "0.75 Inch", "PS4-BALLVALVE-075", "39172190", "PCS", 18m, 56.80m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "RPVC Ball Valve", "1 Inch", "PS4-BALLVALVE-1", "39172190", "PCS", 18m, 78.00m),
        new("PS4 Plumbing", "Plumbing Sanitary & Bathroom Fittings", "Seat Cover Normal Close FT003", "White / Ivory", "FT003", "39229000", "PCS", 18m, 328.83m),
        new("PS4 Plumbing", "Plumbing Sanitary & Bathroom Fittings", "Economy Lever Flush Tank FT016", "Standard", "FT016", "39229000", "PCS", 18m, 609.35m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Wall Sink Tap Premium C006", "Standard", "C006", "39172190", "PCS", 18m, 303.41m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Washing Machine Drain Hose WP007", "1.5 Mtr", "WP007-15M", "39172190", "PCS", 18m, 59.51m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Washing Machine Drain Hose WP007", "3 Mtr", "WP007-3M", "39172190", "PCS", 18m, 124.60m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Washing Machine Inlet Hose WP006", "1.5 Mtr", "WP006-15M", "39172190", "PCS", 18m, 113.57m),
        new("PS4 Plumbing", "Plumbing Taps, Valves & Fittings", "Washing Machine Tap C004", "Standard", "C004", "39172190", "PCS", 18m, 155.10m),

        // Batch 5: Purchase-list (Asian Paints, Fosroc, GREE, MYK Laticrete, Somany — deduplicated)
        new("Asian Paints", "Painting Tools & Brushes", "AP TruCare Paint Brush B600", "1 Pc", "1057YI93122", "960340", "PCS", 18m, 265.00m),
        new("Asian Paints", "Painting Tools & Brushes", "AP TruCare Paint Brush KIT400", "1 Pc", "1057ZQ81122", "960340", "PCS", 18m, 65.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "Golden Brown - 500 Ml", "00010413150", "320890", "CAN", 18m, 128.50m),
        new("Asian Paints", "Exterior Emulsions", "AP Ace Exterior Emulsion", "AC2G - 10 Ltr", "00519608310", "320910", "PIL", 18m, 1781.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Ace Exterior Emulsion", "Ultimate White - 1 Ltr", "0051O678210", "320910", "CAN", 18m, 192.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Ultima Exterior Emulsion", "HQ2ON - 900 Ml", "0068B134214", "320910", "CAN", 18m, 460.00m),
        new("Asian Paints", "Primers & Undercoats", "AP TruCare Exterior Wall Primer", "White - 1 Ltr", "0065OA87210", "320910", "CAN", 18m, 175.00m),
        new("Asian Paints", "Primers & Undercoats", "AP TruCare Exterior Wall Primer", "White - 20 Ltr", "0065OA87320", "320910", "PIL", 18m, 3191.00m),
        new("Asian Paints", "Primers & Undercoats", "AP TruCare Yellow Metal Primer", "Yellow - 500 Ml", "10870339150", "320820", "CAN", 18m, 121.50m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Smoke Grey-G - 500 Ml", "56580616150", "320890", "CAN", 18m, 140.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Black - 500 Ml", "56580801150", "320890", "CAN", 18m, 138.50m),
        new("Asian Paints", "Waterproofing", "AP SmartCare Damp Sheath Exterior", "White - 10 Ltr", "56260908310", "320910", "PIL", 18m, 1820.00m),
        new("Asian Paints", "Waterproofing", "AP SmartCare Damp Sheath Exterior", "White - 20 Ltr", "56260908320", "320910", "PIL", 18m, 3538.00m),
        new("Asian Paints", "Paint Tools & Abrasives", "AP TruCare Waterproof Sandpaper Latex", "80G (Pack)", "6718AN14122", "680520", "PAC", 18m, 1900.00m),
        new("Asian Paints", "Paint Tools & Abrasives", "AP TruCare Waterproof Sandpaper Latex", "100G (Pack)", "6718AN15122", "680520", "PAC", 18m, 1850.00m),
        new("Asian Paints", "Paint Tools & Abrasives", "AP TruCare Waterproof Sandpaper Latex", "120G (Pack)", "6718AN16122", "680520", "PAC", 18m, 1650.00m),
        new("Asian Paints", "Paint Tools & Abrasives", "AP TruCare Waterproof Sandpaper Latex", "150G (Pack)", "6718AN17122", "680520", "PAC", 18m, 1550.00m),
        new("Asian Paints", "Paint Tools & Abrasives", "AP TruCare Waterproof Sandpaper Latex", "180G (Pack)", "6718AN18122", "680520", "PAC", 18m, 1600.00m),
        new("Asian Paints", "Paint Tools & Abrasives", "AP TruCare Waterproof Sandpaper Latex", "220G (Pack)", "6718AN19122", "680520", "PAC", 18m, 1600.00m),
        new("Asian Paints", "Paint Tools & Abrasives", "AP TruCare Waterproof Sandpaper Latex", "320G (Pack)", "6718AN20122", "680520", "PAC", 18m, 1600.00m),
        new("Asian Paints", "Paint Tools & Abrasives", "AP TruCare Waterproof Sandpaper Latex", "400G (Pack)", "6718AN21122", "680520", "PAC", 18m, 1600.00m),

        new("Fosroc", "Construction Chemicals", "BRUSHBOND RFX GREY", "20.088kg", "FOS-BBRFX-GRY-20K", "38244010", "PAC", 18m, 1875.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND ROOFGUARD PREMIUM", "20 L", "FOS-BBRG-PREM-20L", "32149090", "PAC", 18m, 5447.00m),
        new("Fosroc", "Construction Chemicals", "CONBEXTRA GP2", "25kg", "FOS-CONBEXTRA-GP2-25K", "38245090", "PAC", 18m, 421.00m),
        new("Fosroc", "Construction Chemicals", "CONPLAST SP430", "20L", "FOS-CONPLAST-SP430-20L", "38244090", "PAC", 18m, 2417.00m),

        new("GREE", "Adhesives & Sealants", "GREE G-145 Caulking Gun", "Standard", "GRE-G145-CGUN", "82055990", "PCS", 18m, 96.04m),
        new("GREE", "Tapes & Abrasives", "5\" Cut Of Wheel Double Net", "Black", "GRE-CUTWHEEL-5BLK", "68042290", "PCS", 18m, 13.72m),
        new("GREE", "Tapes & Abrasives", "GREE PVC Insulation Tape", "25m Black", "GRE-PVCTAPE-25BLK", "85469090", "ROL", 18m, 24.50m),

        new("MYK Laticrete", "Tile Adhesives", "L 305G Thinset Adhesive", "Grey - 20 Kg", "10ADCC305GN-20K", "32141000", "BAG", 18m, 217.23m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Slate Grey - 5 Kg", "10GREK1491-5K", "32141000", "PIL", 18m, 2368.43m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Platinum - 5 Kg", "10GREK1442-5K", "32141000", "PIL", 18m, 2368.43m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Bright White - 5 Kg", "10GREK1444-5K", "32141000", "PIL", 18m, 1776.33m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Silk - 5 Kg", "10GREK1403-5K", "32141000", "PIL", 18m, 2368.43m),
        new("MYK Laticrete", "Construction Chemicals", "Tile Spacer", "2 mm (100 N x 10 Packet)", "10ATSP1SP2-N2", "39259090", "CAR", 18m, 262.77m),
        new("MYK Laticrete", "Construction Chemicals", "Tile Spacer", "3 mm (100 N x 10 Packet)", "10ATSP1SP3-N2", "39259090", "CAR", 18m, 306.56m),
        new("MYK Laticrete", "Tile Adhesives", "L 313 Adhesive", "White - 20 Kg", "10ADCC313W-20K", "32141000", "BAG", 18m, 451.08m),
        new("MYK Laticrete", "Tile Adhesives", "L 313 Adhesive", "Grey - 20 Kg", "10ADCC313G-20K", "32141000", "BAG", 18m, 381.90m),
        new("MYK Laticrete", "Tile Adhesives", "PUA 212 Adhesive", "8 Kg", "10ADPUA212-8K", "32141000", "PIL", 18m, 2446.16m),
        new("MYK Laticrete", "Tile Adhesives", "L 335 Adhesive", "Grey - 20kg Bag", "10ADCCM335G-20K", "32141000", "BAG", 18m, 861.00m),
        new("MYK Laticrete", "Tile Adhesives", "325 HIGH FLEX Adhesive", "Grey - 20kg", "10ADCC325HFG-20K", "32141000", "BAG", 18m, 695.46m),

        new("Somany", "Sanitaryware", "TULIP CORNER BASIN", "B.WT", "17111030005101", "69109000", "PCS", 18m, 916.00m, 2290.00m),
        new("Somany", "Sanitaryware", "NEXIS WALL HUNG WASH BASIN", "B.WT", "17111005080101", "69109000", "PCS", 18m, 636.00m, 1590.00m),
        new("Somany", "Sanitaryware", "IMPULSE WALL HUNG WASH BASIN", "B.WT", "17111005079101", "69109000", "PCS", 18m, 524.00m, 1310.00m),
        new("Somany", "Sanitaryware", "EWC S WITH S/COVER PVC CISTERN SPRING", "B.WT", "17112012056101", "69109000", "PCS", 18m, 1646.04m, 4730.00m),
        new("Somany", "Sanitaryware", "FLAT BACK URINAL -SMALL", "B.WT", "17113027008101", "69109000", "PCS", 18m, 1040.00m, 2600.00m),
        new("Somany", "Sanitaryware", "SPRING SINGLE FLUSH PVC CISTERN", "B.WT", "17118021619101", "39229000", "PCS", 18m, 582.00m, 1410.00m),
        new("Somany", "Sanitaryware", "EWC 'S'", "B.WT", "17112012004101", "69109000", "PCS", 18m, 1008.75m, 2690.00m),
        new("Somany", "Sanitaryware", "DURON SOFT CLOSE SEAT COVER", "B.WT", "17118034131101", "39222000", "PCS", 18m, 354.75m, 860.00m),
        new("Somany", "Sanitaryware", "FOLK WALL HUNG BASIN", "B.WT", "17111005069101", "69109000", "PCS", 18m, 736.00m, 1840.00m),
        new("Somany", "Sanitaryware", "LOOM WALL HUNG BASIN", "B.WT", "17111005107101", "69109000", "PCS", 18m, 676.00m, 1690.00m),
        new("Somany", "Sanitaryware", "ORISSA PAN 23\" RIMLESS", "B.WT", "17112023115101", "69109000", "PCS", 18m, 1020.00m, 2550.00m),

        // Batch 6: Purchase-list-02 (Asian Paints, Anitha Plast, Ashirvad — deduplicated)
        new("Asian Paints", "Exterior Emulsions", "AP Apex Ultima Protek", "UP1NTN - 4 Ltr", "1090OD48240", "320910", "CAN", 18m, 2111.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Ultima Protek", "UP1NTN - 20 Ltr", "1090OD48320", "320910", "PIL", 18m, 9801.00m),
        new("Asian Paints", "Interior Emulsions", "AP Apcolite Premium Emulsion", "BW1A - 10 Ltr", "0011OB25310", "320910", "PIL", 18m, 3065.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "APTE22N - 900 Ml", "0057B154213", "320910", "CAN", 18m, 163.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Ultima Exterior Emulsion", "HQ2N - 20 Ltr", "0068B132320", "320910", "PIL", 18m, 9189.00m),
        new("Asian Paints", "Waterproofing", "AP TruCare Plaster Coat", "White - 5 Kg", "54480908250", "321410", "PAC", 18m, 164.50m),
        new("Asian Paints", "Waterproofing", "AP SmartCare Waterproof Putty", "Br White - 20 Ltr", "67150912320", "321410", "BAG", 18m, 600.00m),
        new("Asian Paints", "Primers & Undercoats", "AP Wood Primer", "White - 4 Ltr", "00070908240", "320890", "CAN", 18m, 855.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Ace Exterior Emulsion", "Ultimate White - 10 Ltr", "0051O678310", "320910", "PIL", 18m, 1831.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "Super White - 10 Ltr", "00570929310", "320910", "PIL", 18m, 1559.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "Super White - 20 Ltr", "00570929320", "320910", "PIL", 18m, 3017.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "TE2 - 10 Ltr", "00579290310", "320910", "PIL", 18m, 1559.00m),

        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "Ivory", "AP-BDG-105-IVR", "39259090", "PCS", 18m, 17.00m),
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "Pink", "AP-BDG-105-PNK", "39259090", "PCS", 18m, 17.00m),
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 10.5mm", "D.Blue", "AP-BDG-105-DBLU", "39259090", "PCS", 18m, 17.00m),

        new("Ashirvad", "Plumbing Water Tanks", "Ashirvad White Water Tank", "500 Ltr", "ASH-TANK-WHT-500L", "39251000", "PCS", 18m, 3601.70m),
        new("Ashirvad", "Plumbing Water Tanks", "Ashirvad White Water Tank", "700 Ltr", "ASH-TANK-WHT-700L", "39251000", "PCS", 18m, 5042.37m),
        new("Ashirvad", "Plumbing Water Tanks", "Ashirvad White Water Tank", "1000 Ltr", "ASH-TANK-WHT-1000L", "39251000", "PCS", 18m, 7203.39m),
        new("Ashirvad", "Plumbing Water Tanks", "Ashirvad Suddh Water Tank", "1000 Ltr", "ASH-TANK-SUDDH-1000L", "39251000", "PCS", 18m, 5720.34m),

        // Batch 7: Purchase-list-03 (Asian Paints & Cera-Chem — deduplicated)
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Smoke Grey-G - 1 Ltr", "56580616210", "320890", "CAN", 18m, 252.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Br White - 4 Ltr", "56580912240", "320890", "CAN", 18m, 1050.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "Royal Ivory - 500 Ml", "00010331150", "320890", "CAN", 18m, 142.00m),
        new("Asian Paints", "Primers & Undercoats", "AP Wood Primer", "White - 1 Ltr", "00070908210", "320890", "CAN", 18m, 209.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Premium Satin Enamel", "SE20 Jolly Holly - 20 Ltr", "0064SE20073", "320890", "PIL", 18m, 6495.12m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Premium Satin Enamel", "SE20 Jolly Holly - 4 Ltr", "0064SE20086", "320890", "CAN", 18m, 1320.82m),

        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Brown / 1 Kg", "CER-FIL40-BRN-1K", "38244010", "PCS", 18m, 31.62m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Terracotta / 1 Kg", "CER-FIL40-TER-1K", "38244010", "PCS", 18m, 31.62m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "New Copper Cloud / 1 Kg", "CER-FIL40-NCC-1K", "38244010", "PCS", 18m, 31.62m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Blue / 1 Kg", "CER-FIL40-BLU-1K", "38244010", "PCS", 18m, 31.62m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Special Colour Coffee Brown / 1 Kg", "CER-FIL40-SCBR-1K", "38244010", "PCS", 18m, 41.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Brown / 1 Kg", "CER-FIL45-BRN-1K", "38244010", "PCS", 18m, 38.00m),
        new("Cera-Chem", "Tile Grouts", "CERA FIL 45", "Pink / 1 Kg", "CER-FIL45-PNK-1K", "38244010", "PCS", 18m, 38.00m),

        // Batch 8 (Anitha Plast)
        new("Anitha Plast", "PVC Tile Beading", "PVC Tile Beading 12mm", "White", "AP-BDG-120-WHT", "39259090", "PCS", 18m, 15.00m),

        // Batch 8 (GREE)
        new("GREE", "Paints & Sprays", "GREE Spray Paint 05", "Bright Red 400ml", "GRE-SPRAY05-BRED", "32089090", "CAN", 18m, 81.95m),
        new("GREE", "Tapes & Abrasives", "Dry Wall Fiber Mesh", "2\"", "GRE-FIBERMESH-2IN", "39199010", "ROL", 18m, 65.18m),
        new("GREE", "Tapes & Abrasives", "Gree Fiber Mesh Roll", "45 Gsm", "GRE-FIBERMESH-45GSM", "39199010", "ROL", 18m, 605.28m),
        new("GREE", "Tapes & Abrasives", "GREE Waterproof Tape BA", "2\" X 5M", "GRE-WPTAPE-2X5M", "39199010", "ROL", 18m, 102.43m),
        new("GREE", "Tapes & Abrasives", "GREE Waterproof Tape BA", "6\" X 5M", "GRE-WPTAPE-6X5M", "39199010", "ROL", 18m, 307.30m),

        // Batch 8 (Asian Paints)
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "Imperial Crimson - 1 Ltr", "00010510210", "320890", "CAN", 18m, 246.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "Mid Buff - 500 Ml", "00010324150", "320890", "CAN", 18m, 128.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "Bus Green - 100 Ml", "00010209110", "320890", "CAN", 18m, 34.50m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "P.O. Red - 100 Ml", "00010518110", "320890", "CAN", 18m, 35.50m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "P.O. Red - 200 Ml", "00010518120", "320890", "CAN", 18m, 63.50m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcolite Gloss Enamel", "Br White - 100 Ml", "00260912110", "320890", "CAN", 18m, 37.00m),
        new("Asian Paints", "Primers & Undercoats", "AP TruCare Red Oxide Metal Primer", "Red Oxide - 1 Ltr", "00050423210", "320890", "CAN", 18m, 178.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP WoodTech Touchwood Int/Ext Gloss", "Clear - 500 Ml", "05620000150", "320890", "CAN", 18m, 137.50m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Royal Ivory - 1 Ltr", "56580331210", "320890", "CAN", 18m, 250.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Black - 1 Ltr", "56580801210", "320890", "CAN", 18m, 224.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Phirozi - 500 Ml", "56580121150", "320890", "CAN", 18m, 124.50m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Golden Yellow - 1 Ltr", "56580313210", "320890", "CAN", 18m, 250.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Dawn - 500 Ml", "56580469150", "320890", "CAN", 18m, 131.50m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Brown - 1 Ltr", "56580403210", "320890", "CAN", 18m, 224.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Golden Brown - 500 Ml", "56580413150", "320890", "CAN", 18m, 124.50m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Golden Brown - 1 Ltr", "56580413210", "320890", "CAN", 18m, 224.00m),
        new("Asian Paints", "Enamels & Wood Finishes", "AP Apcorustshield", "Br White - 1 Ltr", "56580912210", "320890", "CAN", 18m, 245.00m),
        new("Asian Paints", "Waterproofing", "AP TruCare Plaster Coat", "White - 1 Kg", "54480908207", "321410", "PAC", 18m, 31.50m),
        new("Asian Paints", "Waterproofing", "AP TruCare Plaster Coat", "White - 40 Kg", "54480908340", "321410", "BAG", 18m, 1089.00m),
        new("Asian Paints", "Waterproofing", "AP TruCare Wall Putty", "White - 1 Kg", "00790908207", "321410", "PAC", 18m, 28.50m),
        new("Asian Paints", "Waterproofing", "AP TruCare Wall Putty", "White - 5 Kg", "00790908250", "321410", "BAG", 18m, 131.50m),
        new("Asian Paints", "Waterproofing", "AP TruCare Wall Putty", "White - 20 Kg", "00790908320", "321410", "BAG", 18m, 491.00m),
        new("Asian Paints", "Waterproofing", "AP SmartCare Waterproof Putty", "Br White - 40 Ltr", "67150912340", "321410", "BAG", 18m, 990.00m),
        new("Asian Paints", "Waterproofing", "AP Damp Proof White Waterproof Coating", "20 Ltr", "1C13OB92320", "320910", "PIL", 18m, 2750.00m),
        new("Asian Paints", "Primers & Undercoats", "AP TruCare Exterior Wall Primer", "White - 10 Ltr", "0065OA87310", "320910", "PIL", 18m, 1460.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "Classic White - 10 Ltr", "00120959310", "320910", "PIL", 18m, 2597.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "Classic White - 20 Ltr", "00120959320", "320910", "PIL", 18m, 5010.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB2 - 1 Ltr", "00129097210", "320910", "CAN", 18m, 279.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB2 - 4 Ltr", "00129097240", "320910", "CAN", 18m, 1078.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB2 - 10 Ltr", "00129097310", "320910", "PIL", 18m, 2597.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB2 - 20 Ltr", "00129097320", "320910", "PIL", 18m, 5010.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB12 - 900 Ml", "00129189214", "320910", "CAN", 18m, 273.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB21G - 900 Ml", "00129611214", "320910", "CAN", 18m, 273.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB21G - 3.6 Ltr", "00129611243", "320910", "CAN", 18m, 1050.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB21G - 9 Ltr", "00129611313", "320910", "PIL", 18m, 2523.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB18C - 900 Ml", "0012B103213", "320910", "CAN", 18m, 321.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB 11 S - 975 Ml", "0012OB17199", "320910", "CAN", 18m, 279.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Exterior Emulsion", "AB 11 S - 9.75 Ltr", "0012OB17297", "320910", "PIL", 18m, 2597.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion Shyne", "White - 10 Ltr", "00460908310", "320910", "PIL", 18m, 1643.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "TE1 - 10 Ltr", "00579104310", "320910", "PIL", 18m, 1309.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "TE1 - 20 Ltr", "00579104320", "320910", "PIL", 18m, 2517.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "TE1 TN - 20 Ltr", "0057EB08320", "320910", "PIL", 18m, 2517.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "Super White TN - 10 Ltr", "0057EB09310", "320910", "PIL", 18m, 1309.00m),
        new("Asian Paints", "Interior Emulsions", "AP Tractor Emulsion", "Super White TN - 20 Ltr", "0057EB09320", "320910", "PIL", 18m, 2517.00m),
        new("Asian Paints", "Interior Emulsions", "AP Royale Luxury Emulsion", "RB1N - 975 Ml", "0030B171199", "320910", "CAN", 18m, 484.00m),
        new("Asian Paints", "Interior Emulsions", "AP Royale Luxury Emulsion", "RB1N - 9.75 Ltr", "0030B171297", "320910", "PIL", 18m, 4740.00m),
        new("Asian Paints", "Interior Emulsions", "AP Royale Luxury Emulsion", "RB1N - 19.5 Ltr", "0030B171481", "320910", "PIL", 18m, 9390.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Ace Exterior Emulsion", "AC2GTN - 20 Ltr", "0051OC30320", "320910", "PIL", 18m, 3009.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Ace Exterior Emulsion", "White TN - 20 Ltr", "0051OC31320", "320910", "PIL", 18m, 3009.00m),
        new("Asian Paints", "Exterior Emulsions", "AP Apex Tile Guard", "TG1A - 900 Ml", "1007O754214", "320910", "CAN", 18m, 239.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Blue - 100 Ml", "00170111110", "321390", "CAN", 18m, 56.50m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Blue - 200 Ml", "00170111120", "321390", "CAN", 18m, 111.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Green - 100 Ml", "00170216110", "321390", "CAN", 18m, 56.50m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Green - 200 Ml", "00170216120", "321390", "CAN", 18m, 111.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Yellow - 100 Ml", "00170312110", "321390", "CAN", 18m, 56.50m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Yellow - 200 Ml", "00170312120", "321390", "CAN", 18m, 111.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Red - 100 Ml", "00170507110", "321390", "CAN", 18m, 68.50m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Red - 200 Ml", "00170507120", "321390", "CAN", 18m, 133.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Violet - 100 Ml", "00170701110", "321390", "CAN", 18m, 56.50m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Fast Violet - 200 Ml", "00170701120", "321390", "CAN", 18m, 111.00m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Black - 100 Ml", "00170801110", "321390", "CAN", 18m, 56.50m),
        new("Asian Paints", "Paint Colorants & Tinters", "AP Apcolite Universal Stainer", "Black - 200 Ml", "00170801120", "321390", "CAN", 18m, 111.00m),

        // Batch 8 (Cera-Chem)
        new("Cera-Chem", "Tile Grouts", "CERA FIL 40", "Pink / 1 Kg", "CER-FIL40-PNK-1K", "38244010", "PCS", 18m, 30.40m),
        new("Cera-Chem", "Construction Chemicals", "CERA BOND SET L 100", "300 Ml", "CER-BONDSET-L100-300M", "40021990", "PCS", 18m, 105.89m),
        new("Cera-Chem", "Construction Chemicals", "CERA PLAST 300", "50 Kgs", "CER-PLAST300-50K", "38244090", "PCS", 18m, 3307.50m),
        new("Cera-Chem", "Waterproofing", "CERA PROOF IWP POWDER (POUCH)", "1 Kg", "CER-PROOFIWP-PWD-1K", "38244010", "PAC", 18m, 11.61m),
        new("Cera-Chem", "Construction Chemicals", "CERA CONCRETE TONIC 350", "1 Kg", "CER-CCT350-1K", "38244090", "PCS", 18m, 100.21m),
        new("Cera-Chem", "Construction Chemicals", "CERA CONCRETE TONIC 350", "5 Kg", "CER-CCT350-5K", "38244090", "PCS", 18m, 459.40m),
        new("Cera-Chem", "Tile Cleaners", "CERA ALKLEAN-N", "1 Kg", "CER-ALKLEAN-1K", "34029099", "PCS", 18m, 143.47m),
        new("Cera-Chem", "Construction Chemicals", "CERA POLY CRACK FILLER", "Half White / 1 Kg", "CER-POLYCRACK-HW-1K", "32149090", "PCS", 18m, 46.49m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY - 63", "White / 1 Kg", "CER-POXY63-WHT-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY - 63", "Black / 1 Kg", "CER-POXY63-BLK-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY - 63", "Ivory / 1 Kg", "CER-POXY63-IVR-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY - 63", "Ash Grey / 1 Kg", "CER-POXY63-AGRY-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY - 63", "Steel Grey / 1 Kg", "CER-POXY63-SGRY-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY - 63", "Brown / 1 Kg", "CER-POXY63-BRN-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY PRO", "White / 1 Kg", "CER-POXYPRO-WHT-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY PRO", "Ash Grey / 1 Kg", "CER-POXYPRO-AGRY-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY PRO", "Ivory / 1 Kg", "CER-POXYPRO-IVR-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY PRO", "Black / 1 Kg", "CER-POXYPRO-BLK-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Epoxy Grouts", "CERA POXY PRO", "Brown / 1 Kg", "CER-POXYPRO-BRN-1K", "38244010", "PCS", 18m, 477.46m),
        new("Cera-Chem", "Construction Chemicals", "CERA TILE ADMIX", "4 Ltr", "CER-TILEADMIX-4L", "40021990", "CAN", 18m, 528.55m),
        new("Cera-Chem", "Construction Chemicals", "CERA LATEX SBR PRO", "1 Kg", "CER-LATEXSBR-PRO-1K", "40021990", "PCS", 18m, 196.00m),
        new("Cera-Chem", "Waterproofing", "CERA LASTIC", "Grey / 24 Kg", "CER-LASTIC-24K", "38244010", "PIL", 18m, 1686.15m),

        // Batch 8 (MYK Laticrete)
        new("MYK Laticrete", "Tile Adhesives", "LATAPOXY Fast and Clear Epoxy Adhesive", "180g Carton", "10ADFCE-180G", "32141000", "BOX", 18m, 5244.75m),
        new("MYK Laticrete", "Tile Adhesives", "LATAPOXY Fast and Clear Epoxy Adhesive", "450g Carton", "10ADFCE-450G", "32141000", "BOX", 18m, 4884.00m),
        new("MYK Laticrete", "Tile Adhesives", "LATAPOXY Standard Epoxy Adhesive", "450g Carton", "10ADSTDE-450G", "32141000", "BOX", 18m, 2553.00m),
        new("MYK Laticrete", "Construction Chemicals", "MYK Laticrete Super Set", "300ml Carton", "10MYKLSS-300ML", "40021100", "BOX", 18m, 1162.79m),
        new("MYK Laticrete", "Tile Adhesives", "L 307W Thinset Adhesive", "White - 20 Kg", "10ADCC307W-20K", "32141000", "BAG", 18m, 392.00m),
        new("MYK Laticrete", "Tile Adhesives", "L 307G Thinset Adhesive", "Grey - 20 Kg", "10ADCC307GN-20K", "32141000", "BAG", 18m, 350.69m),
        new("MYK Laticrete", "Tile Adhesives", "PUA 212 Adhesive", "4 Kg", "10ADPUA212-4K", "32141000", "PIL", 18m, 1312.54m),
        new("MYK Laticrete", "Tile Cleaners", "Clenza TC Tile Cleaner 12L", "12 x 1 Ltr Carton", "30STCTC-12L", "34029099", "BOX", 18m, 1035.05m),
        new("MYK Laticrete", "Tile Cleaners", "Clenza TC Tile Cleaner 500ml", "20 x 500ml Carton", "30STCTC-500ML", "28061000", "BOX", 18m, 1198.02m),
        new("MYK Laticrete", "Epoxy Grouts", "SP100 DUO Epoxy Grout", "Slate Grey - 1 Kg", "10GREK1491-1K", "32141000", "PIL", 18m, 576.98m),
        new("MYK Laticrete", "Epoxy Grouts", "Dazzle Resin Kit", "0.42 Kg", "10GREDDRK-0.42K", "32141000", "PIL", 18m, 1139.00m),
        new("MYK Laticrete", "Epoxy Grouts", "Dazzle Filler Powder", "203 Amazon Red Gold - 0.83Kg", "10GRED203FP-0.83K", "32141000", "PAC", 18m, 394.65m),
        new("MYK Laticrete", "Epoxy Grouts", "Dazzle Filler Powder", "205 Desert Sand Gold - 0.83Kg", "10GRED205FP-0.83K", "32141000", "PAC", 18m, 394.65m),
        new("MYK Laticrete", "Epoxy Grouts", "Dazzle Filler Powder", "303 Amazon Red Silver - 0.83Kg", "10GRED303FP-0.83K", "32141000", "PAC", 18m, 394.65m),
        new("MYK Laticrete", "Epoxy Grouts", "Dazzle Filler Powder", "403 Amazon Red Copper - 0.83Kg", "10GRED403FP-0.83K", "32141000", "PAC", 18m, 394.65m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Silk - 0.75Kg", "10GREE703-0.75K", "32141000", "PAC", 18m, 96.90m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Silk - 3.75Kg", "10GREE703-3.75K", "32141000", "PAC", 18m, 444.85m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Sable - 0.75Kg", "10GREE704-0.75K", "32141000", "PAC", 18m, 96.90m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Sable - 3.75Kg", "10GREE704-3.75K", "32141000", "PAC", 18m, 444.85m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Midnight Black - 0.75Kg", "10GREE722-0.75K", "32141000", "PAC", 18m, 96.90m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Midnight Black - 3.75Kg", "10GREE722-3.75K", "32141000", "PAC", 18m, 444.85m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Platinum - 0.75Kg", "10GREE742-0.75K", "32141000", "PAC", 18m, 96.90m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Platinum - 3.75Kg", "10GREE742-3.75K", "32141000", "PAC", 18m, 444.85m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Bright White - 3.75Kg", "10GREE744-3.75K", "32141000", "PAC", 18m, 444.85m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Slate Grey - 0.75Kg", "10GREE791-0.75K", "32141000", "PAC", 18m, 96.90m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Slate Grey - 3.75Kg", "10GREE791-3.75K", "32141000", "PAC", 18m, 444.85m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Burgundy - 0.75Kg", "10GREE7109-0.75K", "32141000", "PAC", 18m, 96.90m),
        new("MYK Laticrete", "Epoxy Grouts", "Filler Powder", "Burgundy - 3.75Kg", "10GREE7109-3.75K", "32141000", "PAC", 18m, 444.85m),

        // Batch 8 (Nippon Paint)
        new("Nippon Paint", "Primers & Undercoats", "Nippon ATOM 2 in 1 Primer", "10 Ltr", "36310101000", "32099020", "PIL", 18m, 836.00m),
        new("Nippon Paint", "Primers & Undercoats", "Nippon ATOM 2 in 1 Primer", "20 Ltr", "36310102000", "32099020", "PIL", 18m, 1549.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Red (HT-N122571024) - 1 Ltr", "58120110100", "32139000", "CAN", 18m, 1409.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Yellow (AN-N012671029) - 1 Ltr", "58120050100", "32139000", "CAN", 18m, 1766.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "White (KX-2025120834) - 1 Ltr", "58110010100", "32139000", "CAN", 18m, 965.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Black (B-N122571020) - 1 Ltr", "58120020100", "32139000", "CAN", 18m, 444.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Yellow Oxide (C-N012671031) - 1 Ltr", "58120130100", "32139000", "CAN", 18m, 635.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Magenta (V-2025120923) - 1 Ltr", "58120120100", "32139000", "CAN", 18m, 1279.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Red Oxide (F-2025120913) - 1 Ltr", "58120140100", "32139000", "CAN", 18m, 883.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Green (D-2025120831) - 1 Ltr", "58120060100", "32139000", "CAN", 18m, 899.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Blue (E-2025122714) - 1 Ltr", "58120070100", "32139000", "CAN", 18m, 663.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Medium Yellow (T-2025120833) - 1 Ltr", "58120040100", "32139000", "CAN", 18m, 1531.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Organic Red (R-7110171125) - 1 Ltr", "58120090100", "32139000", "CAN", 18m, 1526.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Violet (J-N711007) - 1 Ltr", "58120080100", "32139000", "CAN", 18m, 730.00m),
        new("Nippon Paint", "Paint Colorants & Tinters", "Nippon Paint Colorant", "Organic Yellow (A-N711011) - 1 Ltr", "58120030100", "32139000", "CAN", 18m, 1327.00m),

        // Batch 8 (Polyhose)
        new("Polyhose", "Plumbing Pipes & Fittings", "Marina 75mm Class3 Pipe", "6 Mtr", "HGNISI075CLA03SL06", "39172390", "PCS", 18m, 434.28m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Brass Reducing Elbow", "25mm x 1/2\" 10 Kgf/cm2", "HGAGSUMBFRELB25510", "39172390", "PCS", 18m, 26.99m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Brass Reducing Elbow", "32mm x 1/2\" 10 Kgf/cm2", "HGAGSUMBFRELB32510", "39172390", "PCS", 18m, 28.97m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Brass Reducing Tee", "25mm x 1/2\" 10 Kgf/cm2", "HGAGSUMBFRTEE25510", "39172390", "PCS", 18m, 28.31m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Brass Reducing Tee", "32mm x 1/2\" 10 Kgf/cm2", "HGAGSUMBFRTEE32510", "39172390", "PCS", 18m, 30.62m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Brass Reducing FTA", "25mm x 1/2\" 10 Kgf/cm2", "HGAGSUMBFRFTA25510", "39172390", "PCS", 18m, 24.69m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Brass Reducing FTA", "32mm x 1/2\" 10 Kgf/cm2", "HGAGSUMBFRFTA32510", "39172390", "PCS", 18m, 26.01m),
        new("Polyhose", "Plumbing Pipes & Fittings", "RPVC Ball Valve", "75mm", "HGAGRIPFBVPN075XXX", "39172390", "PCS", 18m, 280.26m),
        new("Polyhose", "Plumbing Tapes & Sealants", "Polyhose PVC Solvent Cement Tin", "100 ml", "HGPVCXSCMB0100TNXX", "35069190", "CAN", 18m, 29.00m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Brass Reducing Elbow", "3/4\" x 1/2\"", "HGCPVCBFRELB075050", "39172390", "PCS", 18m, 33.64m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Brass Reducing Elbow", "1\" x 1/2\"", "HGCPVCBFRELB100050", "39172390", "PCS", 18m, 38.85m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Brass Reducing Tee", "3/4\" x 3/4\" x 1/2\"", "HGCPVCBFRTEE075050", "39172390", "PCS", 18m, 38.01m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Brass Reducing Tee", "1\" x 1\" x 1/2\"", "HGCPVCBFRTEE100050", "39172390", "PCS", 18m, 44.40m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Brass Reducing MTA", "3/4\" x 1/2\"", "HGCPVCBFRMTA075050", "39172390", "PCS", 18m, 61.22m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Brass Reducing MTA", "1\" x 1/2\"", "HGCPVCBFRMTA100050", "39172390", "PCS", 18m, 49.11m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Brass Reducing FTA", "3/4\" x 1/2\"", "HGCPVCBFRFTA075050", "39172390", "PCS", 18m, 31.45m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Brass Reducing FTA", "1\" x 1/2\"", "HGCPVCBFRFTA100050", "39172390", "PCS", 18m, 38.69m),
        new("Polyhose", "Plumbing Tapes & Sealants", "Polyhose CPVC Solvent Cement Tin", "59 ml", "HGCPVCSCXX0590TNXX", "35069190", "CAN", 18m, 36.00m),
        new("Polyhose", "Plumbing Tapes & Sealants", "Polyhose CPVC Solvent Cement Tin", "118 ml", "HGCPVCSCXX1180TNXX", "35069190", "CAN", 18m, 58.00m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Elbow 90 Deg", "3/4\"", "HGCPVCPFEL90075XXX", "39172390", "PCS", 18m, 8.18m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Elbow 90 Deg", "1\"", "HGCPVCPFEL90100XXX", "39172390", "PCS", 18m, 13.54m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Tee", "3/4\"", "HGCPVCPFXTEE075XXX", "39172390", "PCS", 18m, 10.23m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Tee", "1\"", "HGCPVCPFXTEE100XXX", "39172390", "PCS", 18m, 18.26m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Coupler", "3/4\"", "HGCPVCPFCOUP075XXX", "39172390", "PCS", 18m, 4.41m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Coupler", "1\"", "HGCPVCPFCOUP100XXX", "39172390", "PCS", 18m, 8.97m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Elbow 45 Deg", "3/4\"", "HGCPVCPFEL45075XXX", "39172390", "PCS", 18m, 6.61m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Elbow 45 Deg", "1\"", "HGCPVCPFEL45100XXX", "39172390", "PCS", 18m, 11.33m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC MTA", "3/4\"", "HGCPVCPFXMTA075XXX", "39172390", "PCS", 18m, 5.67m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC MTA", "1\"", "HGCPVCPFXMTA100XXX", "39172390", "PCS", 18m, 9.13m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC FTA", "3/4\"", "HGCPVCPFXFTA075XXX", "39172390", "PCS", 18m, 9.29m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC FTA", "1\"", "HGCPVCPFXFTA100XXX", "39172390", "PCS", 18m, 14.32m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Union", "1\"", "HGCPVCPFUNIO100XXX", "39172390", "PCS", 18m, 34.31m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Union", "1-1/4\"", "HGCPVCPFUNIO125XXX", "39172390", "PCS", 18m, 59.81m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Tank Connector Both Side Thd", "1\"", "HGCPVCPFTCBS100100", "39172390", "PCS", 18m, 42.50m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Tank Connector Both Side Thd", "1-1/4\"", "HGCPVCPFTCBS125125", "39172390", "PCS", 18m, 58.24m),
        new("Polyhose", "Plumbing Pipes & Fittings", "CPVC Ball Valve PH", "1\"", "HGCPVCPFBVLH100XXX", "39172390", "PCS", 18m, 94.44m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Elbow 90 Deg 6Kgf/cm2 ISI", "25mm", "HGAGULMPFEL9002510", "39172390", "PCS", 18m, 3.81m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Elbow 90 Deg 6Kgf/cm2 ISI", "32mm", "HGAGULMPFEL9003210", "39172390", "PCS", 18m, 5.36m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Equal Elbow 90 Deg", "40mm", "HGAGSUMPFEL9004004", "39172390", "PCS", 18m, 7.61m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Equal Elbow 90 Deg", "50mm", "HGAGSUMPFEL9005004", "39172390", "PCS", 18m, 11.07m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Elbow ECO (Double Side Socket)", "63mm", "HGAGSUBPFEL90063BS", "39172390", "PCS", 18m, 14.45m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Elbow ECO (Double Side Socket)", "75mm", "HGAGSUBPFEL90075BS", "39172390", "PCS", 18m, 20.76m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Elbow ECO (Double Side Socket)", "110mm", "HGAGSUBPFEL90110BS", "39172390", "PCS", 18m, 42.21m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Tee 6Kgf/cm2 ISI", "25mm", "HGAGULMPFXTEE02510", "39172390", "PCS", 18m, 5.19m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Tee 6Kgf/cm2 ISI", "32mm", "HGAGULMPFXTEE03210", "39172390", "PCS", 18m, 7.09m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Equal Tee", "50mm", "HGAGSUMPFXTEE05004", "39172390", "PCS", 18m, 14.53m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Equal Tee", "63mm", "HGAGSUMPFXTEE06304", "39172390", "PCS", 18m, 22.66m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI MTA 10Kgf/cm2", "25mm", "HGAGSUMPFXMTA02510", "39172390", "PCS", 18m, 2.08m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI MTA 10Kgf/cm2", "32mm", "HGAGSUMPFXMTA03210", "39172390", "PCS", 18m, 3.60m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI FTA 10Kgf/cm2", "25mm", "HGAGSUMPFXFTA02510", "39172390", "PCS", 18m, 2.60m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI FTA 10Kgf/cm2", "32mm", "HGAGSUMPFXFTA03210", "39172390", "PCS", 18m, 3.29m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI End Cap 10Kgf/cm2 ISI", "25mm", "HGAGULMPFENCP02510", "39172390", "PCS", 18m, 1.83m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI End Cap 10Kgf/cm2 ISI", "32mm", "HGAGULMPFENCP03210", "39172390", "PCS", 18m, 2.94m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Elbow 45 Deg 6Kgf/cm2 ISI", "25mm", "HGAGULBPFEL4502510", "39172390", "PCS", 18m, 4.33m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Elbow 45 Deg 6Kgf/cm2 ISI", "32mm", "HGAGULBPFEL4503210", "39172390", "PCS", 18m, 5.95m),
        new("Polyhose", "Plumbing Pipes & Fittings", "AGRI Elbow 45 Deg 6Kgf/cm2 ISI", "63mm", "HGAGULBPFEL4506306", "39172390", "PCS", 18m, 19.79m),

        // Batch 8 (Sankarankoil Paints)
        new("Sankarankoil Paints", "Paint Thinners & Turpentine", "Turpentine (Turpan)", "500 Ml", "TIN-TURP-500ML", "38051010", "CAN", 18m, 33.00m),
        new("Sankarankoil Paints", "Paint Thinners & Turpentine", "Turpentine (Turpan)", "1 Ltr", "TIN-TURP-1L", "38051010", "CAN", 18m, 65.00m),
        new("Sankarankoil Paints", "Paint Thinners & Turpentine", "Turpentine (Turpan)", "2 Ltr", "TIN-TURP-2L", "38051010", "CAN", 18m, 126.00m),
        new("Sankarankoil Paints", "Paint Thinners & Turpentine", "Paint Thinner", "200 Ml", "TIN-THIN-200ML", "38140010", "CAN", 18m, 18.00m),

        // Batch 8 (Fosroc)
        new("Fosroc", "Construction Chemicals", "BRUSHBOND GREY", "27.28kg", "FOS-BB-GRY-27K", "38244010", "PAC", 18m, 1725.00m, 3700.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND GREY", "7.05kg", "FOS-BB-GRY-7K", "38244010", "PAC", 18m, 497.00m, 1625.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND RFX GREY", "6.71kg", "FOS-BBRFX-GRY-67K", "38244010", "PAC", 18m, 590.00m, 2100.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND ROOFGUARD GREY", "20L", "FOS-BBRG-GRY-20L", "32149090", "PIL", 18m, 3740.00m, 10000.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND ROOFGUARD GREY", "4L", "FOS-BBRG-GRY-4L", "32149090", "CAN", 18m, 879.00m, 2300.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND ROOFGUARD TERRACOTTA", "20L", "FOS-BBRG-TER-20L", "32149090", "PIL", 18m, 3740.00m, 10000.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND ROOFGUARD TERRACOTTA", "4L", "FOS-BBRG-TER-4L", "32149090", "CAN", 18m, 879.00m, 2300.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND ROOFGUARD WHITE", "20L", "FOS-BBRG-WHT-20L", "32149090", "PIL", 18m, 3740.00m, 9900.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND ROOFGUARD WHITE", "4L", "FOS-BBRG-WHT-4L", "32149090", "CAN", 18m, 879.00m, 2200.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND TGP", "15kg", "FOS-BBTGP-15K", "38244010", "PAC", 18m, 1262.00m, 2400.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHBOND ULTRAFLEX GREY", "25kg", "FOS-BBUF-GRY-25K", "38244010", "PAC", 18m, 2928.00m, 7100.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHCRETE", "20L", "FOS-BRUSHCRETE-20L", "38244010", "PIL", 18m, 3988.00m, 9000.00m),
        new("Fosroc", "Construction Chemicals", "BRUSHCRETE", "5L", "FOS-BRUSHCRETE-5L", "38244010", "CAN", 18m, 1273.00m, 2500.00m),
        new("Fosroc", "Construction Chemicals", "CEBEX 100", "0.225kg", "FOS-CEBEX100-022K", "38244090", "PAC", 18m, 60.00m, 110.00m),
        new("Fosroc", "Construction Chemicals", "CEBEX 100", "25kg", "FOS-CEBEX100-25K", "38244090", "BAG", 18m, 1628.00m),
        new("Fosroc", "Construction Chemicals", "CEBEX 200", "0.225kg", "FOS-CEBEX200-022K", "38244090", "PAC", 18m, 121.00m),
        new("Fosroc", "Construction Chemicals", "CEMTOP 250T", "20kg", "FOS-CEMTOP250T-20K", "38245090", "BAG", 18m, 646.00m),
        new("Fosroc", "Adhesives & Sealants", "COLPOR 200", "3L", "FOS-COLPOR200-3L", "32141000", "PAC", 18m, 1624.00m),
        new("Fosroc", "Adhesives & Sealants", "COLPOR 200PF GREY", "3L", "FOS-COLPOR200PF-3L", "32141000", "PAC", 18m, 1781.00m),
        new("Fosroc", "Construction Chemicals", "CONBEXTRA EP10", "1L", "FOS-CONBEX-EP10-1L", "38245090", "PAC", 18m, 1089.00m, 2450.00m),
        new("Fosroc", "Construction Chemicals", "CONBEXTRA EP10", "4.5L", "FOS-CONBEX-EP10-45L", "38245090", "PAC", 18m, 3813.00m, 7900.00m),
        new("Fosroc", "Construction Chemicals", "CONBEXTRA EP75", "14L", "FOS-CONBEX-EP75-14L", "38245090", "PIL", 18m, 4432.00m),
        new("Fosroc", "Construction Chemicals", "CONBEXTRA HR", "25kg", "FOS-CONBEX-HR-25K", "38245090", "BAG", 18m, 581.00m),
        new("Fosroc", "Construction Chemicals", "CONPLAST WL XTRA", "10L", "FOS-CONPLAST-WLX-10L", "38244090", "PIL", 18m, 760.00m, 1500.00m),
        new("Fosroc", "Construction Chemicals", "CONPLAST WL XTRA", "200ml", "FOS-CONPLAST-WLX-200M", "38244090", "CAN", 18m, 28.00m, 110.00m),
        new("Fosroc", "Construction Chemicals", "CONPLAST WL XTRA", "20L", "FOS-CONPLAST-WLX-20L", "38244090", "PIL", 18m, 1179.00m, 2600.00m),
        new("Fosroc", "Construction Chemicals", "CONPLAST WL XTRA PROMO 11L", "2Nx5L+1Nx1L Free", "FOS-CONPLAST-WLX-P11L", "38244090", "BOX", 18m, 781.00m, 1900.00m),
        new("Fosroc", "Construction Chemicals", "CONPLAST WL XTRA PROMO 12L", "11Nx1L+1Nx1L Free", "FOS-CONPLAST-WLX-P12L", "38244090", "BOX", 18m, 1078.00m, 3190.00m),
        new("Fosroc", "Construction Chemicals", "CONPLAST WP90", "1Kg", "FOS-CONPLAST-WP90-1K", "38244090", "PAC", 18m, 56.00m, 150.00m),
        new("Fosroc", "Construction Chemicals", "DECOFILL", "0.5kg", "FOS-DECOFILL-05K", "38245090", "PAC", 18m, 152.00m, 370.00m),
        new("Fosroc", "Construction Chemicals", "DECOFILL", "1kg", "FOS-DECOFILL-1K", "38245090", "PAC", 18m, 227.00m, 480.00m),
        new("Fosroc", "Construction Chemicals", "DEKGUARD PRIMER", "20L", "FOS-DEKGUARD-PRM-20L", "32091000", "PIL", 18m, 4798.00m),
        new("Fosroc", "Construction Chemicals", "DEKGUARD S PURE WHITE RAL9010", "20L", "FOS-DEKGUARDS-PWHT-20L", "32091000", "PIL", 18m, 11133.00m),
        new("Fosroc", "Construction Chemicals", "DEKGUARD S SILVER GREY RAL7001", "20L", "FOS-DEKGUARDS-SGRY-20L", "32091000", "PIL", 18m, 10179.00m),
        new("Fosroc", "Construction Chemicals", "DEKGUARD WB PRIMER", "20L", "FOS-DEKGUARD-WBPRM-20L", "32091000", "PIL", 18m, 2748.00m),
        new("Fosroc", "Construction Chemicals", "HYDROPROOF XTRA", "0.5L", "FOS-HYDROXTRA-05L", "38244090", "CAN", 18m, 0.00m, 425.00m),
        new("Fosroc", "Construction Chemicals", "HYDROPROOF XTRA", "1L", "FOS-HYDROXTRA-1L", "38244090", "CAN", 18m, 261.00m, 550.00m),
        new("Fosroc", "Construction Chemicals", "HYDROPROOF XTRA", "20L", "FOS-HYDROXTRA-20L", "38244090", "PIL", 18m, 3405.00m, 8500.00m),
        new("Fosroc", "Construction Chemicals", "HYDROPROOF XTRA", "5L", "FOS-HYDROXTRA-5L", "38244090", "CAN", 18m, 1089.00m, 2500.00m),
        new("Fosroc", "Construction Chemicals", "HYDROPROOF XTRA PROMO 11L", "2Nx5L+1Nx1L Free", "FOS-HYDROXTRA-P11L", "38244090", "BOX", 18m, 1909.00m, 5500.00m),
        new("Fosroc", "Construction Chemicals", "HYDROPROOF XTRA PROMO 12L", "11Nx1L+1Nx1L Free", "FOS-HYDROXTRA-P12L", "38244090", "BOX", 18m, 2221.00m, 7500.00m),
        new("Fosroc", "Construction Chemicals", "LOKFIX E45T", "12x300ml", "FOS-LOKFIX-E45T-12X300", "38245090", "BOX", 18m, 8499.00m, 40000.00m),
        new("Fosroc", "Construction Chemicals", "LOKFIX E55S", "12x300ml", "FOS-LOKFIX-E55S-12X300", "38245090", "BOX", 18m, 9253.00m, 55000.00m),
        new("Fosroc", "Construction Chemicals", "LOKFIX E77", "12x440ml", "FOS-LOKFIX-E77-12X440", "38245090", "BOX", 18m, 29566.00m, 65000.00m),
        new("Fosroc", "Construction Chemicals", "LOKFIX P", "2.5L", "FOS-LOKFIX-P-25L", "38245090", "PAC", 18m, 1221.00m, 2350.00m),
        new("Fosroc", "Construction Chemicals", "LOKFIX S", "2.5L", "FOS-LOKFIX-S-25L", "38245090", "PAC", 18m, 1221.00m, 2700.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND AR", "1L", "FOS-NITOBOND-AR-1L", "38244090", "CAN", 18m, 343.00m, 750.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND AR", "20L", "FOS-NITOBOND-AR-20L", "38244090", "PIL", 18m, 4242.00m, 12000.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND AR", "5L", "FOS-NITOBOND-AR-5L", "38244090", "CAN", 18m, 1577.00m, 3200.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND AR STANDARD", "1L", "FOS-NITOBOND-ARS-1L", "38244090", "CAN", 18m, 312.00m, 700.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND AR STANDARD", "20L", "FOS-NITOBOND-ARS-20L", "38244090", "PIL", 18m, 2510.00m, 11000.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND AR STANDARD", "5L", "FOS-NITOBOND-ARS-5L", "38244090", "CAN", 18m, 1507.00m, 3000.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND EP", "0.5L", "FOS-NITOBOND-EP-05L", "38244090", "PAC", 18m, 558.00m, 1275.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND EP", "4L", "FOS-NITOBOND-EP-4L", "38244090", "PAC", 18m, 3599.00m, 8900.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND EP STANDARD", "1L", "FOS-NITOBOND-EPS-1L", "38244090", "PAC", 18m, 1025.00m, 2225.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND EP STANDARD", "4L", "FOS-NITOBOND-EPS-4L", "38244090", "PAC", 18m, 3138.00m, 7250.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND PC40", "6kg", "FOS-NITOBOND-PC40-6K", "38244090", "PAC", 18m, 1862.00m, 6000.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR", "1L", "FOS-NITOBOND-SBR-1L", "38244090", "CAN", 18m, 285.00m, 750.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR", "20L", "FOS-NITOBOND-SBR-20L", "38244090", "PIL", 18m, 5607.00m, 13200.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR", "5L", "FOS-NITOBOND-SBR-5L", "38244090", "CAN", 18m, 1305.00m, 3100.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR LATEX", "0.5L", "FOS-SBR-LATEX-05L", "38244090", "CAN", 18m, 129.00m, 350.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR LATEX", "1L", "FOS-SBR-LATEX-1L", "38244090", "CAN", 18m, 305.00m, 600.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR LATEX", "20L", "FOS-SBR-LATEX-20L", "38244090", "PIL", 18m, 4158.00m, 9000.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR LATEX", "5L", "FOS-SBR-LATEX-5L", "38244090", "CAN", 18m, 1194.00m, 2800.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR LATEX PROMO 11L", "2Nx5L+1Nx1L Free", "FOS-SBR-LATEX-P11L", "38244090", "BOX", 18m, 2353.00m, 5800.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR LATEX PROMO 12L", "11Nx1L+1Nx1L Free", "FOS-SBR-LATEX-P12L", "38244090", "BOX", 18m, 3075.00m, 7000.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR300", "1L", "FOS-SBR300-1L", "38244090", "CAN", 18m, 222.00m, 500.00m),
        new("Fosroc", "Construction Chemicals", "NITOBOND SBR300", "5L", "FOS-SBR300-5L", "38244090", "CAN", 18m, 920.00m, 2400.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE CM210 GREY", "23kg", "FOS-NC-CM210-GRY-23K", "38244010", "PAC", 18m, 1635.00m, 4300.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE CM210 WHITE", "23kg", "FOS-NC-CM210-WHT-23K", "38244010", "PAC", 18m, 1635.00m, 4300.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE EP405 PURE WHITE RAL9010", "4L", "FOS-NC-EP405-PWHT-4L", "38244010", "PAC", 18m, 3972.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE EP405 SILVER GREY RAL7001", "4L", "FOS-NC-EP405-SGRY-4L", "38244010", "PAC", 18m, 3535.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE EP405 SKY BLUE RAL5015", "4L", "FOS-NC-EP405-SBLU-4L", "38244010", "PAC", 18m, 3576.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE ET140", "4L", "FOS-NC-ET140-4L", "38244010", "PAC", 18m, 1727.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE ET402", "10L", "FOS-NC-ET402-10L", "38244010", "PIL", 18m, 5443.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE ET550", "18L", "FOS-NC-ET550-18L", "38244010", "PIL", 18m, 6547.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE SN522", "1L", "FOS-NC-SN522-1L", "38244010", "CAN", 18m, 443.00m, 910.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE SN522", "20L", "FOS-NC-SN522-20L", "38244010", "PIL", 18m, 5742.00m, 12400.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE SN522", "5L", "FOS-NC-SN522-5L", "38244010", "CAN", 18m, 1716.00m, 3900.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE UR512 CLEAR", "4L", "FOS-NC-UR512-4L", "38244010", "CAN", 18m, 2771.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE VF", "1L", "FOS-NC-VF-1L", "38244010", "PAC", 18m, 802.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE WALLGUARD DARK BASE", "19L", "FOS-NC-WG-DARK-19L", "32091000", "PIL", 18m, 2431.00m, 8700.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE WALLGUARD WHITE BASE", "20L", "FOS-NC-WG-WHT-20L", "32091000", "PIL", 18m, 4233.00m, 10000.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE WALLGUARD WHITE BASE", "4L", "FOS-NC-WG-WHT-4L", "32091000", "CAN", 18m, 1004.00m, 2200.00m),
        new("Fosroc", "Construction Chemicals", "NITOCOTE WALLGUARD PREMIUM WHITE BASE", "20L", "FOS-NC-WGP-WHT-20L", "32091000", "PIL", 18m, 5220.00m, 11000.00m),
        new("Fosroc", "Construction Chemicals", "NITOFILL EPLV", "1L", "FOS-NF-EPLV-1L", "38244090", "PAC", 18m, 1024.00m, 2000.00m),
        new("Fosroc", "Construction Chemicals", "NITOFILL UR63", "20kg", "FOS-NF-UR63-20K", "38244090", "PIL", 18m, 23428.00m, 38000.00m),
        new("Fosroc", "Construction Chemicals", "NITOFILL WS60", "20kg", "FOS-NF-WS60-20K", "38244090", "PIL", 18m, 19922.00m, 37000.00m),
        new("Fosroc", "Construction Chemicals", "NITOFILL WS60", "5kg", "FOS-NF-WS60-5K", "38244090", "PAC", 18m, 6664.00m, 10100.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR EU5", "15L", "FOS-NFL-EU5-15L", "38244090", "PIL", 18m, 3632.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR FC140 GOLDEN YELLOW RAL1004", "4.5L", "FOS-NFL-FC140-GYEL-45L", "32089090", "PAC", 18m, 1924.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR FC140 SILVER GREY RAL7001", "4.5L", "FOS-NFL-FC140-SGRY-45L", "32089090", "PAC", 18m, 1901.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR FC140 SKY BLUE RAL5015", "4.5L", "FOS-NFL-FC140-SBLU-45L", "32089090", "PAC", 18m, 1952.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR FC150 SILVER GREY RAL7001", "4.5L", "FOS-NFL-FC150-SGRY-45L", "32089090", "PAC", 18m, 2011.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR HARDTOP STANDARD", "25kg", "FOS-NFL-HTSTD-25K", "38245090", "BAG", 18m, 356.00m, 950.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR LEVELCRETE", "20kg", "FOS-NFL-LVLCRT-20K", "38245090", "BAG", 18m, 636.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR LITHURIN M", "20L", "FOS-NFL-LITHM-20L", "38244090", "PIL", 18m, 1940.00m),
        new("Fosroc", "Construction Chemicals", "NITOFLOR SOL", "20L", "FOS-NFL-SOL-20L", "38244090", "PIL", 18m, 4674.00m),
        new("Fosroc", "Construction Chemicals", "NITOMORTAR S", "10L", "FOS-NM-S-10L", "38245090", "PIL", 18m, 2712.00m),
        new("Fosroc", "Construction Chemicals", "NITOPRIME 25", "4L", "FOS-NP-25-4L", "32089090", "PAC", 18m, 1976.00m),
        new("Fosroc", "Construction Chemicals", "NITOPRIME AW", "20L", "FOS-NP-AW-20L", "38244090", "PIL", 18m, 3077.00m, 8900.00m),
        new("Fosroc", "Construction Chemicals", "NITOPROOF 100", "20L", "FOS-NPR-100-20L", "27150090", "PIL", 18m, 3656.00m),
        new("Fosroc", "Construction Chemicals", "NITOPROOF 120", "15L", "FOS-NPR-120-15L", "27150090", "PIL", 18m, 2935.00m),
        new("Fosroc", "Construction Chemicals", "NITOPROOF 600PF", "25kg", "FOS-NPR-600PF-25K", "38244010", "PIL", 18m, 7000.00m, 15750.00m),
        new("Fosroc", "Construction Chemicals", "NITOPROOF DAMPPROTECT", "15kg", "FOS-NPR-DAMP-15K", "38244010", "PIL", 18m, 1735.00m, 4000.00m),
        new("Fosroc", "Construction Chemicals", "NITOPROOF DAMPPROTECT", "5kg", "FOS-NPR-DAMP-5K", "38244010", "PAC", 18m, 701.00m, 1500.00m),
        new("Fosroc", "Construction Chemicals", "NITOPROOF WB PRIMER", "6L", "FOS-NPR-WBPRM-6L", "32091000", "CAN", 18m, 4996.00m, 10000.00m),
        new("Fosroc", "Adhesives & Sealants", "NITOSEAL PU280 GREY RAL7011", "1.5L", "FOS-NS-PU280-15L", "32141000", "CAN", 18m, 1098.00m),
        new("Fosroc", "Adhesives & Sealants", "NITOSEAL PU280 GREY RAL7011", "4L", "FOS-NS-PU280-4L", "32141000", "CAN", 18m, 3005.00m),
        new("Fosroc", "Adhesives & Sealants", "NITOSEAL PU40N GREY", "600ml", "FOS-NS-PU40N-GRY-600M", "32141000", "PAC", 18m, 341.00m),
        new("Fosroc", "Adhesives & Sealants", "NITOSEAL PU40N WHITE", "600ml", "FOS-NS-PU40N-WHT-600M", "32141000", "PAC", 18m, 341.00m),
        new("Fosroc", "Adhesives & Sealants", "NITOSEAL PU50 GREY", "600ml", "FOS-NS-PU50-GRY-600M", "32141000", "PAC", 18m, 451.00m, 950.00m),
        new("Fosroc", "Adhesives & Sealants", "NITOSEAL PU50 WHITE", "600ml", "FOS-NS-PU50-WHT-600M", "32141000", "PAC", 18m, 451.00m, 950.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER CEMENT GREY RAL7033", "0.705kg", "FOS-NT-EPWF-CGRY-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER CEMENT GREY RAL7033", "3.525kg", "FOS-NT-EPWF-CGRY-35K", "32141000", "PAC", 18m, 304.00m, 900.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER FERN GREEN RAL6025", "0.705kg", "FOS-NT-EPWF-FGRN-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER IVORY RAL1014", "0.705kg", "FOS-NT-EPWF-IVR-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER IVORY RAL1014", "3.525kg", "FOS-NT-EPWF-IVR-35K", "32141000", "PAC", 18m, 304.00m, 900.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER JET BLACK RAL9005", "0.705kg", "FOS-NT-EPWF-JBLK-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER JET BLACK RAL9005", "3.525kg", "FOS-NT-EPWF-JBLK-35K", "32141000", "PAC", 18m, 339.00m, 900.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER LIGHT GREY RAL7035", "0.705kg", "FOS-NT-EPWF-LGRY-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER LIGHT GREY RAL7035", "3.525kg", "FOS-NT-EPWF-LGRY-35K", "32141000", "PAC", 18m, 304.00m, 900.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER NUT BROWN RAL8011", "0.705kg", "FOS-NT-EPWF-NBRN-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER OYSTER WHITE RAL1013", "0.705kg", "FOS-NT-EPWF-OWHT-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER PASTEL BLUE RAL5024", "0.705kg", "FOS-NT-EPWF-PBLU-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER PURE WHITE RAL9010", "0.705kg", "FOS-NT-EPWF-PWHT-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER PURE WHITE RAL9010", "3.525kg", "FOS-NT-EPWF-PWHT-35K", "32141000", "PAC", 18m, 304.00m, 900.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER RASPBERRY RED RAL3027", "0.705kg", "FOS-NT-EPWF-RRED-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER SIGNAL BROWN RAL8002", "0.705kg", "FOS-NT-EPWF-SBRN-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER SILVER GREY RAL7001", "0.705kg", "FOS-NT-EPWF-SGRY-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER SILVER GREY RAL7001", "3.525kg", "FOS-NT-EPWF-SGRY-35K", "32141000", "PAC", 18m, 304.00m, 900.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER STONE GREY RAL7030", "0.705kg", "FOS-NT-EPWF-STGRY-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER TRAFFIC BLACK RAL9017", "0.705kg", "FOS-NT-EPWF-TBLK-07K", "32141000", "PAC", 18m, 59.00m, 400.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW FILLER TRAFFIC BLACK RAL9017", "3.525kg", "FOS-NT-EPWF-TBLK-35K", "32141000", "PAC", 18m, 304.00m, 900.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW GROUT RESIN KIT", "0.295kg", "FOS-NT-EPWRK-029K", "32141000", "PAC", 18m, 422.00m, 900.00m),
        new("Fosroc", "Epoxy Grouts", "NITOTILE EPW GROUT RESIN KIT", "1.475kg", "FOS-NT-EPWRK-147K", "32141000", "PAC", 18m, 1545.00m, 3500.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE GP", "20kg", "FOS-NT-GP-20K", "38245090", "BAG", 18m, 256.00m, 720.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE GP", "40kg", "FOS-NT-GP-40K", "38245090", "BAG", 18m, 491.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE GPX", "20kg", "FOS-NT-GPX-20K", "38245090", "BAG", 18m, 323.00m, 950.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE GPX", "40kg", "FOS-NT-GPX-40K", "38245090", "BAG", 18m, 729.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE GPX WHITE", "20kg", "FOS-NT-GPXWHT-20K", "38245090", "BAG", 18m, 494.00m, 1000.00m),
        new("Fosroc", "Tile Grouts", "NITOTILE GROUT IVORY RAL1014", "1kg", "FOS-NT-GRT-IVR-1K", "32141000", "PAC", 18m, 66.00m, 165.00m),
        new("Fosroc", "Tile Grouts", "NITOTILE GROUT LIGHT GREY RAL7035", "1kg", "FOS-NT-GRT-LGRY-1K", "32141000", "PAC", 18m, 69.00m, 175.00m),
        new("Fosroc", "Tile Grouts", "NITOTILE GROUT PURE WHITE RAL9010", "1kg", "FOS-NT-GRT-PWHT-1K", "32141000", "PAC", 18m, 70.00m, 175.00m),
        new("Fosroc", "Tile Grouts", "NITOTILE GROUT RASPBERRY RED RAL3027", "1kg", "FOS-NT-GRT-RRED-1K", "32141000", "PAC", 18m, 106.00m, 260.00m),
        new("Fosroc", "Tile Grouts", "NITOTILE GROUT TRAFFIC BLACK RAL9017", "1kg", "FOS-NT-GRT-TBLK-1K", "32141000", "PAC", 18m, 77.00m, 180.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE GTA GREY", "20kg", "FOS-NT-GTA-GRY-20K", "38245090", "BAG", 18m, 639.00m, 1600.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE GTA WHITE", "20kg", "FOS-NT-GTA-WHT-20K", "38245090", "BAG", 18m, 655.00m, 2000.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE GTA WHITE", "40kg", "FOS-NT-GTA-WHT-40K", "38245090", "BAG", 18m, 1131.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE MPA GREY", "20kg", "FOS-NT-MPA-GRY-20K", "38245090", "BAG", 18m, 676.00m, 1800.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE MPA GREY", "40kg", "FOS-NT-MPA-GRY-40K", "38245090", "BAG", 18m, 1156.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE MPA WHITE", "20kg", "FOS-NT-MPA-WHT-20K", "38245090", "BAG", 18m, 794.00m, 2200.00m),
        new("Fosroc", "Tile Adhesives", "NITOTILE MPA WHITE", "40kg", "FOS-NT-MPA-WHT-40K", "38245090", "BAG", 18m, 1458.00m),
        new("Fosroc", "Construction Chemicals", "NITOWRAP 410", "4L", "FOS-NW-410-4L", "38244090", "PAC", 18m, 2886.00m),
        new("Fosroc", "Construction Chemicals", "NITOZINC PRIMER", "1L", "FOS-NZ-PRM-1L", "32089090", "CAN", 18m, 1184.00m, 2750.00m),
        new("Fosroc", "Construction Chemicals", "NITOZINC PRIMER", "5L", "FOS-NZ-PRM-5L", "32089090", "CAN", 18m, 4614.00m, 10900.00m),
        new("Fosroc", "Construction Chemicals", "NITOZINC PRIMER STANDARD", "1L", "FOS-NZ-PRMS-1L", "32089090", "CAN", 18m, 951.00m, 2200.00m),
        new("Fosroc", "Construction Chemicals", "NITOZINC PRIMER STANDARD", "5L", "FOS-NZ-PRMS-5L", "32089090", "CAN", 18m, 3551.00m, 7800.00m),
        new("Fosroc", "Construction Chemicals", "PATCHROC", "25kg", "FOS-PATCHROC-25K", "38245090", "BAG", 18m, 872.00m),
        new("Fosroc", "Construction Chemicals", "REEBAKLENS", "0.5L", "FOS-REEBAKLENS-05L", "38244090", "CAN", 18m, 65.00m, 230.00m),
        new("Fosroc", "Construction Chemicals", "REEBAKLENS", "1L", "FOS-REEBAKLENS-1L", "38244090", "PAC", 18m, 87.00m, 300.00m),
        new("Fosroc", "Construction Chemicals", "REEBAKLENS", "20L", "FOS-REEBAKLENS-20L", "38244090", "PIL", 18m, 1403.00m, 2300.00m),
        new("Fosroc", "Construction Chemicals", "REEBAKLENS", "5L", "FOS-REEBAKLENS-5L", "38244090", "CAN", 18m, 420.00m, 900.00m),
        new("Fosroc", "Construction Chemicals", "REEBAKLENS RR", "0.5L", "FOS-REEBAKLENSRR-05L", "38244090", "CAN", 18m, 176.00m, 400.00m),
        new("Fosroc", "Construction Chemicals", "REEBAKLENS RR", "1L", "FOS-REEBAKLENSRR-1L", "38244090", "CAN", 18m, 293.00m, 800.00m),
        new("Fosroc", "Construction Chemicals", "REEBAKLENS RR", "20L", "FOS-REEBAKLENSRR-20L", "38244090", "PIL", 18m, 4645.00m, 12250.00m),
        new("Fosroc", "Construction Chemicals", "REEBAKLENS RR", "5L", "FOS-REEBAKLENSRR-5L", "38244090", "CAN", 18m, 1391.00m, 3100.00m),
        new("Fosroc", "Construction Chemicals", "REEBOL", "200L", "FOS-REEBOL-200L", "38244090", "PIL", 18m, 30708.00m),
        new("Fosroc", "Construction Chemicals", "REEBOL", "20L", "FOS-REEBOL-20L", "38244090", "PIL", 18m, 4096.00m, 10300.00m),
        new("Fosroc", "Construction Chemicals", "REEBOL EMULSION XTRA", "20L", "FOS-REEBOL-EMX-20L", "38244090", "PIL", 18m, 3290.00m, 6750.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC CS WHITE", "1kg", "FOS-REND-CSWHT-1K", "38245090", "PAC", 18m, 75.00m, 160.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC FC", "25kg", "FOS-REND-FC-25K", "38245090", "BAG", 18m, 902.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC HS XTRA", "25kg", "FOS-REND-HSX-25K", "38245090", "BAG", 18m, 607.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC PLUG", "1kg", "FOS-RENDPLUG-1K", "38245090", "PAC", 18m, 76.00m, 190.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC PLUG", "5kg", "FOS-RENDPLUG-5K", "38245090", "PAC", 18m, 295.00m, 800.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC RG", "25kg", "FOS-REND-RG-25K", "38245090", "BAG", 18m, 364.00m, 890.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC S2", "25.25kg", "FOS-REND-S2-25K", "38245090", "BAG", 18m, 809.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC SP40", "25kg", "FOS-REND-SP40-25K", "38245090", "BAG", 18m, 487.00m),
        new("Fosroc", "Construction Chemicals", "RENDEROC UW", "25kg", "FOS-REND-UW-25K", "38245090", "BAG", 18m, 562.00m),
        new("Fosroc", "Adhesives & Sealants", "THIOFLEX 600 GUN GRADE GREY", "2.5L", "FOS-THIOFLEX-GG-25L", "32141000", "PAC", 18m, 1130.00m, 2600.00m),
        new("Fosroc", "Adhesives & Sealants", "THIOFLEX 600 POURING GRADE GREY", "2.5L", "FOS-THIOFLEX-PG-25L", "32141000", "PAC", 18m, 1640.00m, 2700.00m),
    };

    public static IReadOnlyList<CatalogItemSpec> GetCatalogItems() => CatalogItems;

    public static async Task<ResetSummary> PurgeSampleDataAndImportRealProductsAsync(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var tenant = await context.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Code == "TSTP" && !t.IsDeleted, cancellationToken)
            ?? await context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => !t.IsDeleted, cancellationToken)
            ?? throw new InvalidOperationException("No active tenant found for real catalog import.");

        var activeBranches = await context.Branches
            .IgnoreQueryFilters()
            .Where(b => b.TenantId == tenant.Id && b.IsActive && !b.IsDeleted)
            .OrderBy(b => b.BranchCode)
            .ToListAsync(cancellationToken);

        // 1. Delete all transactional, stock, customer, supplier, and old product records
        if (context.Database.IsRelational())
        {
            await context.BankTransactionMatches.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.BankStatementLines.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.BankReconciliations.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.CashBankTransactions.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.InternalTransfers.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.PettyCashTransactions.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.PettyCashCounts.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.PettyCashFunds.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.ExpenseVouchers.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.DailyBranchClosings.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.CashDrawerAuditLogs.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.JournalLines.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.JournalEntries.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.PaymentAllocations.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.CustomerPayments.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.CustomerReceivableLedgers.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.SupplierPaymentAllocations.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SupplierPayments.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SupplierPayableLedgers.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SupplierInvoices.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.SalesReturnItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SalesReturns.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SalePayments.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SaleItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.EstimateStatusHistories.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.EstimateItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.Estimates.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.Sales.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.SupplierReturnItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SupplierReturns.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.PurchaseReceiptItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.PurchaseReceipts.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.PurchaseOrderItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.PurchaseOrders.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SupplierContacts.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.Suppliers.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.CustomerGstinVerificationHistories.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.Customers.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.StockTransactions.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.StockAdjustmentItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.StockAdjustments.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.StockTransferItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.StockTransfers.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.StockCountItems.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.StockCounts.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.StockAlerts.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.BranchStocks.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.ImportErrorLogs.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.ImportJobRows.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.ImportJobs.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.ReconciliationResults.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.ReconciliationRuns.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.AuditLogs.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.ProductBarcodes.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.ProductPrices.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.ProductAttributeValues.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.ProductVariants.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.Products.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.SubCategories.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.Categories.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);
            await context.Brands.IgnoreQueryFilters().ExecuteDeleteAsync(cancellationToken);

            await context.InvoiceSequences.IgnoreQueryFilters()
                .Where(s => s.TenantId == tenant.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.CurrentNumber, 0), cancellationToken);

            await context.CashBankAccounts.IgnoreQueryFilters()
                .Where(c => c.TenantId == tenant.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.OpeningBalance, 0m)
                    .SetProperty(x => x.CurrentBalance, 0m), cancellationToken);

            // Remove legacy generic sample cashiers
            var obsoleteUserIds = await context.Users.IgnoreQueryFilters()
                .Where(u => u.Username == "tharuncashier" || u.Username == "unitechcashier")
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);

            if (obsoleteUserIds.Any())
            {
                await context.RefreshTokens.IgnoreQueryFilters()
                    .Where(rt => obsoleteUserIds.Contains(rt.UserId))
                    .ExecuteDeleteAsync(cancellationToken);
                await context.UserSessions.IgnoreQueryFilters()
                    .Where(us => obsoleteUserIds.Contains(us.UserId))
                    .ExecuteDeleteAsync(cancellationToken);
                await context.UserBranchAccesses.IgnoreQueryFilters()
                    .Where(uba => obsoleteUserIds.Contains(uba.UserId))
                    .ExecuteDeleteAsync(cancellationToken);
                await context.UserRoles.IgnoreQueryFilters()
                    .Where(ur => obsoleteUserIds.Contains(ur.UserId))
                    .ExecuteDeleteAsync(cancellationToken);
                await context.Users.IgnoreQueryFilters()
                    .Where(u => obsoleteUserIds.Contains(u.Id))
                    .ExecuteDeleteAsync(cancellationToken);
            }
        }
        else
        {
            context.SalesReturnItems.RemoveRange(context.SalesReturnItems.IgnoreQueryFilters());
            context.SalesReturns.RemoveRange(context.SalesReturns.IgnoreQueryFilters());
            context.SalePayments.RemoveRange(context.SalePayments.IgnoreQueryFilters());
            context.SaleItems.RemoveRange(context.SaleItems.IgnoreQueryFilters());
            context.EstimateStatusHistories.RemoveRange(context.EstimateStatusHistories.IgnoreQueryFilters());
            context.EstimateItems.RemoveRange(context.EstimateItems.IgnoreQueryFilters());
            context.Estimates.RemoveRange(context.Estimates.IgnoreQueryFilters());
            context.Sales.RemoveRange(context.Sales.IgnoreQueryFilters());
            context.Suppliers.RemoveRange(context.Suppliers.IgnoreQueryFilters());
            context.Customers.RemoveRange(context.Customers.IgnoreQueryFilters());
            context.StockTransactions.RemoveRange(context.StockTransactions.IgnoreQueryFilters());
            context.StockAdjustments.RemoveRange(context.StockAdjustments.IgnoreQueryFilters());
            context.BranchStocks.RemoveRange(context.BranchStocks.IgnoreQueryFilters());
            context.ProductBarcodes.RemoveRange(context.ProductBarcodes.IgnoreQueryFilters());
            context.ProductPrices.RemoveRange(context.ProductPrices.IgnoreQueryFilters());
            context.ProductVariants.RemoveRange(context.ProductVariants.IgnoreQueryFilters());
            context.Products.RemoveRange(context.Products.IgnoreQueryFilters());
            context.Categories.RemoveRange(context.Categories.IgnoreQueryFilters());
            context.Brands.RemoveRange(context.Brands.IgnoreQueryFilters());
            await context.SaveChangesAsync(cancellationToken);
        }

        // 2–4. Seed products idempotently with zero opening stock
        var (productsCreated, variantsCreated, zeroStocksCreated) =
            await ImportCatalogItemsInternalAsync(context, tenant.Id, activeBranches, cancellationToken);

        // 5. Ensure production users (SuperAdmin, Admin Owner, and 5 dedicated Branch Counter logins)
        var seeder = new DatabaseSeeder(context, passwordHasher,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<DatabaseSeeder>.Instance);
        var ensuredUsernames = await seeder.EnsureProductionUsersAsync(tenant.Id, resetPasswordsForDefaults: false, cancellationToken);

        logger.LogInformation(
            "Clean catalog reset completed: {Products} products, {Variants} variants, {Stocks} zero-stock branch rows, users: {Users}.",
            productsCreated, variantsCreated, zeroStocksCreated, string.Join(", ", ensuredUsernames));

        return new ResetSummary(productsCreated, variantsCreated, zeroStocksCreated, ensuredUsernames);
    }

    /// <summary>
    /// Idempotently inserts any missing items from CatalogItems (matching by SKU) into an already-populated database,
    /// without removing or modifying existing products, variants, sales, or branch stock counts.
    /// </summary>
    public static async Task<(int ProductsCreated, int VariantsCreated, int ZeroStocksCreated)> SyncMissingRealProductsAsync(
        AppDbContext context,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var tenant = await context.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Code == "TSTP" && !t.IsDeleted, cancellationToken)
            ?? await context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => !t.IsDeleted, cancellationToken);
        if (tenant == null)
        {
            return (0, 0, 0);
        }

        var activeBranches = await context.Branches
            .IgnoreQueryFilters()
            .Where(b => b.TenantId == tenant.Id && b.IsActive && !b.IsDeleted)
            .OrderBy(b => b.BranchCode)
            .ToListAsync(cancellationToken);

        var result = await ImportCatalogItemsInternalAsync(context, tenant.Id, activeBranches, cancellationToken);
        if (result.VariantsCreated > 0 || result.ZeroStocksCreated > 0)
        {
            logger.LogInformation(
                "Synced {Products} missing products, {Variants} variants, and {Stocks} zero-stock branch entries from supplier catalog.",
                result.ProductsCreated, result.VariantsCreated, result.ZeroStocksCreated);
        }

        return result;
    }

    private static async Task<(int ProductsCreated, int VariantsCreated, int ZeroStocksCreated)> ImportCatalogItemsInternalAsync(
        AppDbContext context,
        Guid tenantId,
        IReadOnlyList<AdityaPos.Core.Entities.Organization.Branch> activeBranches,
        CancellationToken cancellationToken)
    {
        var unitSpecs = new (string Code, string Name, string Symbol, bool AllowDecimals)[]
        {
            ("PCS", "Piece", "pc", false),
            ("PAC", "Pack", "pac", false),
            ("BAG", "Bag", "bag", false),
            ("CAN", "Can", "can", false),
            ("ROL", "Roll", "roll", false),
            ("MTR", "Metre", "m", true),
            ("PIL", "Pail", "pail", false),
            ("BOX", "Box", "box", false),
            ("LTR", "Litre", "L", true),
            ("KGS", "Kilogram", "kg", true),
            ("COL", "Coil", "coil", false)
        };

        var existingUnits = await context.Units.IgnoreQueryFilters()
            .Where(u => u.TenantId == tenantId && !u.IsDeleted)
            .ToListAsync(cancellationToken);
        var unitMap = existingUnits.ToDictionary(u => u.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var us in unitSpecs)
        {
            if (unitMap.ContainsKey(us.Code)) continue;
            var u = new Unit
            {
                TenantId = tenantId,
                Code = us.Code,
                Name = us.Name,
                Symbol = us.Symbol,
                AllowDecimals = us.AllowDecimals,
                DecimalPlaces = us.AllowDecimals ? 2 : 0,
                IsActive = true
            };
            context.Units.Add(u);
            unitMap[us.Code] = u;
        }

        var existingTaxes = await context.TaxRates.IgnoreQueryFilters()
            .Where(t => t.TenantId == tenantId && !t.IsDeleted)
            .ToListAsync(cancellationToken);
        var taxMap = existingTaxes
            .GroupBy(t => decimal.Round(t.RatePercentage, 2))
            .ToDictionary(g => g.Key, g => g.First());

        foreach (var pct in CatalogItems.Select(x => decimal.Round(x.GstRatePct, 2)).Distinct())
        {
            if (taxMap.ContainsKey(pct)) continue;
            var rate = new TaxRate
            {
                TenantId = tenantId,
                Name = $"GST {pct:0.##}%",
                RatePercentage = pct,
                CgstRate = decimal.Round(pct / 2m, 2),
                SgstRate = decimal.Round(pct / 2m, 2),
                IgstRate = pct,
                IsActive = true
            };
            context.TaxRates.Add(rate);
            taxMap[pct] = rate;
        }
        var gst18 = taxMap[18m];
        await context.SaveChangesAsync(cancellationToken);

        var existingBrands = await context.Brands.IgnoreQueryFilters()
            .Where(b => b.TenantId == tenantId && !b.IsDeleted)
            .ToListAsync(cancellationToken);
        var brandMap = new Dictionary<string, Brand>(StringComparer.OrdinalIgnoreCase);
        var usedBrandCodes = new HashSet<string>(existingBrands.Select(b => b.Code), StringComparer.OrdinalIgnoreCase);
        foreach (var eb in existingBrands)
        {
            brandMap.TryAdd(eb.Name, eb);
        }

        int brandIdx = 1;
        foreach (var bName in CatalogItems.Select(x => x.BrandName).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (brandMap.ContainsKey(bName)) continue;
            var codePrefix = new string(bName.Where(char.IsLetterOrDigit).Take(6).ToArray()).ToUpperInvariant();
            string candidateCode;
            do
            {
                candidateCode = string.IsNullOrEmpty(codePrefix) ? $"BRD{brandIdx:00}" : $"{codePrefix}-{brandIdx:00}";
                brandIdx++;
            } while (!usedBrandCodes.Add(candidateCode));

            var b = new Brand
            {
                TenantId = tenantId,
                Name = bName,
                Code = candidateCode,
                Description = $"{bName} supplied product range",
                IsActive = true
            };
            context.Brands.Add(b);
            brandMap[bName] = b;
        }

        var existingCategories = await context.Categories.IgnoreQueryFilters()
            .Where(c => c.TenantId == tenantId && !c.IsDeleted)
            .ToListAsync(cancellationToken);
        var categoryMap = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);
        var usedCategoryCodes = new HashSet<string>(existingCategories.Select(c => c.Code), StringComparer.OrdinalIgnoreCase);
        foreach (var ec in existingCategories)
        {
            categoryMap.TryAdd(ec.Name, ec);
        }

        int catIdx = 1;
        foreach (var cName in CatalogItems.Select(x => x.CategoryName).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (categoryMap.ContainsKey(cName)) continue;
            var codePrefix = new string(cName.Where(char.IsLetterOrDigit).Take(6).ToArray()).ToUpperInvariant();
            string candidateCode;
            do
            {
                candidateCode = $"CAT-{codePrefix}-{catIdx:00}";
                catIdx++;
            } while (!usedCategoryCodes.Add(candidateCode));

            var c = new Category
            {
                TenantId = tenantId,
                Name = cName,
                Code = candidateCode,
                Description = $"{cName} products",
                IsActive = true
            };
            context.Categories.Add(c);
            categoryMap[cName] = c;
        }
        await context.SaveChangesAsync(cancellationToken);

        var existingProducts = await context.Products.IgnoreQueryFilters()
            .Include(p => p.Brand)
            .Where(p => p.TenantId == tenantId && !p.IsDeleted)
            .ToListAsync(cancellationToken);
        var productCache = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
        var usedProductCodes = new HashSet<string>(existingProducts.Select(p => p.Code), StringComparer.OrdinalIgnoreCase);
        foreach (var ep in existingProducts)
        {
            var epKey = $"{ep.Brand?.Name ?? string.Empty}||{ep.Name}||{ep.HsnCode ?? string.Empty}";
            productCache.TryAdd(epKey, ep);
        }

        var existingVariants = await context.ProductVariants.IgnoreQueryFilters()
            .Include(v => v.Product)
                .ThenInclude(p => p!.Brand)
            .Where(v => v.TenantId == tenantId && !v.IsDeleted)
            .ToListAsync(cancellationToken);
        var variantBySku = new Dictionary<string, ProductVariant>(StringComparer.OrdinalIgnoreCase);
        var variantByIdentity = new Dictionary<string, ProductVariant>(StringComparer.OrdinalIgnoreCase);
        foreach (var ev in existingVariants)
        {
            variantBySku.TryAdd(ev.SKU.Trim(), ev);
            var idKey = $"{ev.Product?.Brand?.Name ?? string.Empty}||{ev.Product?.Name ?? string.Empty}||{ev.VariantName.Trim()}";
            variantByIdentity.TryAdd(idKey, ev);
        }

        var existingStockKeys = new HashSet<(Guid BranchId, Guid VariantId)>(
            await context.BranchStocks.IgnoreQueryFilters()
                .Where(bs => bs.TenantId == tenantId && !bs.IsDeleted)
                .Select(bs => new { bs.BranchId, bs.ProductVariantId })
                .ToListAsync(cancellationToken)
                .ContinueWith(t => t.Result.Select(x => (x.BranchId, x.ProductVariantId)), cancellationToken));

        int productsCreated = 0;
        int variantsCreated = 0;
        int zeroStocksCreated = 0;
        int prodSeq = 1;
        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenIdentities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var spec in CatalogItems)
        {
            var normalizedSku = spec.Sku.Trim();
            var specIdentity = $"{spec.BrandName.Trim()}||{spec.ProductName.Trim()}||{spec.VariantName.Trim()}";
            if (!seenSkus.Add(normalizedSku) || !seenIdentities.Add(specIdentity))
                continue;

            var matchedVariant = variantBySku.TryGetValue(normalizedSku, out var bySku)
                ? bySku
                : variantByIdentity.GetValueOrDefault(specIdentity);

            if (matchedVariant != null)
            {
                // Preserve existing prices and branch stocks; only ensure missing zero-stock branch rows exist
                foreach (var branch in activeBranches)
                {
                    if (!existingStockKeys.Add((branch.Id, matchedVariant.Id))) continue;
                    context.BranchStocks.Add(new BranchStock
                    {
                        TenantId = tenantId,
                        CompanyId = branch.CompanyId,
                        BranchId = branch.Id,
                        ProductId = matchedVariant.ProductId,
                        ProductVariantId = matchedVariant.Id,
                        CurrentStock = 0m,
                        AllocatedStock = 0m,
                        MinStockLevel = 5m,
                        MaxStockLevel = 500m,
                        ReorderPoint = 5m,
                        LastStockMovementAt = DateTime.UtcNow
                    });
                    zeroStocksCreated++;
                }
                continue;
            }

            var prodKey = $"{spec.BrandName}||{spec.ProductName}||{spec.HsnCode}";
            if (!productCache.TryGetValue(prodKey, out var product))
            {
                string nextProdCode;
                do
                {
                    nextProdCode = $"PRD-{prodSeq:0000}";
                    prodSeq++;
                } while (!usedProductCodes.Add(nextProdCode));

                var brand = brandMap[spec.BrandName];
                var category = categoryMap[spec.CategoryName];
                product = new Product
                {
                    TenantId = tenantId,
                    CategoryId = category.Id,
                    BrandId = brand.Id,
                    Name = spec.ProductName,
                    Code = nextProdCode,
                    HsnCode = spec.HsnCode,
                    Description = $"{spec.BrandName} — {spec.ProductName}",
                    IsActive = true
                };
                context.Products.Add(product);
                productCache[prodKey] = product;
                productsCreated++;
            }

            decimal purchaseInclGst = decimal.Round(spec.PurchaseRateExclGst * (1m + spec.GstRatePct / 100m), 2);
            decimal defaultSelling = decimal.Round(purchaseInclGst * 1.20m, 2);
            decimal mrp = spec.Mrp.HasValue && spec.Mrp.Value > 0m
                ? spec.Mrp.Value
                : decimal.Round(defaultSelling * 1.15m, 2);

            var unit = unitMap.TryGetValue(spec.UnitCode, out var mappedUnit)
                ? mappedUnit
                : unitMap["PCS"];
            var taxRate = taxMap.TryGetValue(decimal.Round(spec.GstRatePct, 2), out var mappedTax)
                ? mappedTax
                : gst18;

            var variant = new ProductVariant
            {
                TenantId = tenantId,
                Product = product,
                ProductId = product.Id,
                VariantName = spec.VariantName,
                SKU = normalizedSku,
                UnitId = unit.Id,
                TaxRateId = taxRate.Id,
                PurchasePrice = purchaseInclGst,
                SellingPrice = defaultSelling,
                MRP = mrp,
                WholesalePrice = decimal.Round(defaultSelling * 0.94m, 2),
                ReorderLevel = 5m,
                IsActive = true
            };
            context.ProductVariants.Add(variant);
            variantBySku[normalizedSku] = variant;
            variantsCreated++;

            foreach (var branch in activeBranches)
            {
                context.BranchStocks.Add(new BranchStock
                {
                    TenantId = tenantId,
                    CompanyId = branch.CompanyId,
                    BranchId = branch.Id,
                    Product = product,
                    ProductId = product.Id,
                    ProductVariant = variant,
                    ProductVariantId = variant.Id,
                    CurrentStock = 0m,
                    AllocatedStock = 0m,
                    MinStockLevel = 5m,
                    MaxStockLevel = 500m,
                    ReorderPoint = 5m,
                    LastStockMovementAt = DateTime.UtcNow
                });
                zeroStocksCreated++;
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return (productsCreated, variantsCreated, zeroStocksCreated);
    }
}
