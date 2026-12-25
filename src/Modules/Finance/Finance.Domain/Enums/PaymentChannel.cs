namespace Finance.Domain.Enums;

public enum PaymentChannel : short
{
    Cash = 0,
    BankTransfer = 1,
    CreditCardPos = 2,
    MealCard = 3,
    Check = 4,
    PromissoryNote = 5
}
