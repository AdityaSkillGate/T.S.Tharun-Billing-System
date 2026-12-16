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
            ("KGS", "Kilogram", "kg", true)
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
        var gst18 = existingTaxes.FirstOrDefault(t => t.RatePercentage == 18m);
        if (gst18 == null)
        {
            gst18 = new TaxRate
            {
                TenantId = tenantId,
                Name = "GST 18%",
                RatePercentage = 18m,
                CgstRate = 9m,
                SgstRate = 9m,
                IgstRate = 18m,
                IsActive = true
            };
            context.TaxRates.Add(gst18);
        }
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
            .Where(v => v.TenantId == tenantId && !v.IsDeleted)
            .ToListAsync(cancellationToken);
        var variantBySku = new Dictionary<string, ProductVariant>(StringComparer.OrdinalIgnoreCase);
        foreach (var ev in existingVariants)
        {
            variantBySku.TryAdd(ev.SKU.Trim(), ev);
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

        foreach (var spec in CatalogItems)
        {
            var normalizedSku = spec.Sku.Trim();
            if (!seenSkus.Add(normalizedSku))
                continue;

            if (variantBySku.TryGetValue(normalizedSku, out var existingVariant))
            {
                // Preserve existing prices and branch stocks; only ensure missing zero-stock branch rows exist
                foreach (var branch in activeBranches)
                {
                    if (!existingStockKeys.Add((branch.Id, existingVariant.Id))) continue;
                    context.BranchStocks.Add(new BranchStock
                    {
                        TenantId = tenantId,
                        CompanyId = branch.CompanyId,
                        BranchId = branch.Id,
                        ProductId = existingVariant.ProductId,
                        ProductVariantId = existingVariant.Id,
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

            var variant = new ProductVariant
            {
                TenantId = tenantId,
                Product = product,
                ProductId = product.Id,
                VariantName = spec.VariantName,
                SKU = normalizedSku,
                UnitId = unit.Id,
                TaxRateId = gst18.Id,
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
