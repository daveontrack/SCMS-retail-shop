namespace SCMS.Core.Enums;

public enum SaleStatus
{
    Draft,
    Completed,
    Cancelled
}

public enum PurchaseOrderStatus
{
    Draft,
    Ordered,
    PartiallyReceived,
    Received,
    Cancelled
}

public enum FollowUpStatus
{
    Open,
    InProgress,
    Completed,
    Cancelled
}

public enum PaymentMethod
{
    Cash,
    BankTransfer,
    Telebirr,
    Chapa
}

public enum PaymentStatus
{
    Recorded
}

public enum DiscountType
{
    Percentage,
    FixedAmount
}

public enum StockReconciliationStatus
{
    Draft,
    Completed,
    Cancelled
}
