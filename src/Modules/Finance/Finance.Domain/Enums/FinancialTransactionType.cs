namespace Finance.Domain.Enums;

public enum FinancialTransactionType : short
{
    Collection = 1,
    Payment = 2,
    Transfer = 3,
    Income = 4,
    Expense = 5,
    Reversal = 6,
    CheckCollection = 7,
    CheckPayment = 8
}
