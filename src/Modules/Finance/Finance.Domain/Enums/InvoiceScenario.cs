namespace Finance.Domain.Enums;

/// <summary>The GİB profile (senaryo) of an e-document.</summary>
public enum InvoiceScenario
{
    Basic = 1,              // Temel Fatura
    Commercial = 2,         // Ticari Fatura
    PassengerAccompanied = 3, // Yolcu Beraber
    Export = 4,             // İhracat
    Public = 6,             // Kamu
    EArchive = 7            // E-Arşiv Fatura
}
