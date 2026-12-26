namespace Finance.Domain.Enums;

/// <summary>Originating channel of a commercial receipt.</summary>
public enum CommercialReceiptChannel : short
{
    Trade = 1,      // Esnaf / toptan faturasız alış-satış fişi
    RetailPos = 2   // Market / hızlı satış (perakende) fişi
}
