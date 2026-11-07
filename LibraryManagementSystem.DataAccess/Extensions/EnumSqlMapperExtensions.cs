using System;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.DataAccess.Extensions
{
    /// <summary> High-performance zero-allocation SQL mapping extensions for library enums. </summary>
    public static class EnumSqlMapperExtensions
    {
        #region WorkContentType

        public static string ToSqlString(this WorkContentType value) => value switch
        {
            WorkContentType.BookPrint => "BOOK_PRINT",
            WorkContentType.BookElec => "BOOK_ELEC",
            WorkContentType.Article => "ARTICLE",
            _ => throw new InvalidOperationException($"Invalid {nameof(WorkContentType)} value: {value}.")
        };

        public static WorkContentType ToWorkContentType(this object? value) => value switch
        {
            "BOOK_PRINT" => WorkContentType.BookPrint,
            "BOOK_ELEC" => WorkContentType.BookElec,
            "ARTICLE" => WorkContentType.Article,
            null or DBNull => throw new InvalidOperationException("Value cannot be null or DBNull for WorkContentType."),
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for WorkContentType.")
        };

        #endregion

        #region PhysicalItemStatus

        public static string ToSqlString(this PhysicalItemStatus value) => value switch
        {
            PhysicalItemStatus.Available => "AVAILABLE",
            PhysicalItemStatus.Borrowed => "BORROWED",
            PhysicalItemStatus.Damaged => "DAMAGED",
            PhysicalItemStatus.Lost => "LOST",
            PhysicalItemStatus.Reserved => "RESERVED",
            _ => throw new InvalidOperationException($"Invalid {nameof(PhysicalItemStatus)} value: {value}.")
        };

        public static PhysicalItemStatus ToPhysicalItemStatus(this object? value) => value switch
        {
            "AVAILABLE" => PhysicalItemStatus.Available,
            "BORROWED" => PhysicalItemStatus.Borrowed,
            "DAMAGED" => PhysicalItemStatus.Damaged,
            "LOST" => PhysicalItemStatus.Lost,
            "RESERVED" => PhysicalItemStatus.Reserved,
            null or DBNull => throw new InvalidOperationException("Value cannot be null or DBNull for PhysicalItemStatus."),
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for PhysicalItemStatus.")
        };

        #endregion

        #region StaffRole

        public static string ToSqlString(this StaffRole value) => value switch
        {
            StaffRole.Admin => "ADMIN",
            StaffRole.Librarian => "LIBRARIAN",
            _ => throw new InvalidOperationException($"Invalid {nameof(StaffRole)} value: {value}.")
        };

        public static StaffRole ToStaffRole(this object? value) => value switch
        {
            "ADMIN" => StaffRole.Admin,
            "LIBRARIAN" => StaffRole.Librarian,
            null or DBNull => throw new InvalidOperationException("Value cannot be null or DBNull for StaffRole."),
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for StaffRole.")
        };

        #endregion

        #region MembershipStatus

        public static string ToSqlString(this MembershipStatus value) => value switch
        {
            MembershipStatus.Active => "ACTIVE",
            MembershipStatus.Suspended => "SUSPENDED",
            MembershipStatus.Expired => "EXPIRED",
            _ => throw new InvalidOperationException($"Invalid {nameof(MembershipStatus)} value: {value}.")
        };

        public static MembershipStatus ToMembershipStatus(this object? value) => value switch
        {
            "ACTIVE" => MembershipStatus.Active,
            "SUSPENDED" => MembershipStatus.Suspended,
            "EXPIRED" => MembershipStatus.Expired,
            null or DBNull => throw new InvalidOperationException("Value cannot be null or DBNull for MembershipStatus."),
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for MembershipStatus.")
        };

        #endregion

        #region MemberGender (Nullable)

        public static string ToSqlString(this MemberGender value) => value switch
        {
            MemberGender.Male => "MALE",
            MemberGender.Female => "FEMALE",
            _ => throw new InvalidOperationException($"Invalid {nameof(MemberGender)} value: {value}.")
        };

        public static string? ToSqlString(this MemberGender? value) => value switch
        {
            MemberGender.Male => "MALE",
            MemberGender.Female => "FEMALE",
            null => null,
            _ => throw new InvalidOperationException($"Invalid {nameof(MemberGender)} value: {value}.")
        };

        public static MemberGender? ToMemberGender(this object? value) => value switch
        {
            null or DBNull => null,
            "MALE" => MemberGender.Male,
            "FEMALE" => MemberGender.Female,
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for MemberGender.")
        };

        #endregion

        #region LoanStatus

        public static string ToSqlString(this LoanStatus value) => value switch
        {
            LoanStatus.OnGoing => "ON_GOING",
            LoanStatus.Returned => "RETURNED",
            LoanStatus.Lost => "LOST",
            _ => throw new InvalidOperationException($"Invalid {nameof(LoanStatus)} value: {value}.")
        };

        public static LoanStatus ToLoanStatus(this object? value) => value switch
        {
            "ON_GOING" => LoanStatus.OnGoing,
            "RETURNED" => LoanStatus.Returned,
            "LOST" => LoanStatus.Lost,
            null or DBNull => throw new InvalidOperationException("Value cannot be null or DBNull for LoanStatus."),
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for LoanStatus.")
        };

        #endregion

        #region BookReturnCondition (Nullable)

        public static string ToSqlString(this BookReturnCondition value) => value switch
        {
            BookReturnCondition.Good => "GOOD",
            BookReturnCondition.Damaged => "DAMAGED",
            _ => throw new InvalidOperationException($"Invalid {nameof(BookReturnCondition)} value: {value}.")
        };

        public static string? ToSqlString(this BookReturnCondition? value) => value switch
        {
            BookReturnCondition.Good => "GOOD",
            BookReturnCondition.Damaged => "DAMAGED",
            null => null,
            _ => throw new InvalidOperationException($"Invalid {nameof(BookReturnCondition)} value: {value}.")
        };

        public static BookReturnCondition? ToBookReturnCondition(this object? value) => value switch
        {
            null or DBNull => null,
            "GOOD" => BookReturnCondition.Good,
            "DAMAGED" => BookReturnCondition.Damaged,
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for BookReturnCondition.")
        };

        #endregion

        #region FineType

        public static string ToSqlString(this FineType value) => value switch
        {
            FineType.Late => "LATE",
            FineType.Damage => "DAMAGE",
            FineType.Loss => "LOSS",
            _ => throw new InvalidOperationException($"Invalid {nameof(FineType)} value: {value}.")
        };

        public static FineType ToFineType(this object? value) => value switch
        {
            "LATE" => FineType.Late,
            "DAMAGE" => FineType.Damage,
            "LOSS" => FineType.Loss,
            null or DBNull => throw new InvalidOperationException("Value cannot be null or DBNull for FineType."),
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for FineType.")
        };

        #endregion

        #region FinePaymentStatus

        public static string ToSqlString(this FinePaymentStatus value) => value switch
        {
            FinePaymentStatus.Unpaid => "UNPAID",
            FinePaymentStatus.Partial => "PARTIAL",
            FinePaymentStatus.Paid => "PAID",
            _ => throw new InvalidOperationException($"Invalid {nameof(FinePaymentStatus)} value: {value}.")
        };

        public static FinePaymentStatus ToFinePaymentStatus(this object? value) => value switch
        {
            "UNPAID" => FinePaymentStatus.Unpaid,
            "PARTIAL" => FinePaymentStatus.Partial,
            "PAID" => FinePaymentStatus.Paid,
            null or DBNull => throw new InvalidOperationException("Value cannot be null or DBNull for FinePaymentStatus."),
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for FinePaymentStatus.")
        };

        #endregion

        #region ReservationStatus

        public static string ToSqlString(this ReservationStatus value) => value switch
        {
            ReservationStatus.Pending => "PENDING",
            ReservationStatus.Ready => "READY",
            ReservationStatus.Completed => "COMPLETED",
            ReservationStatus.Cancelled => "CANCELLED",
            _ => throw new InvalidOperationException($"Invalid {nameof(ReservationStatus)} value: {value}.")
        };

        public static ReservationStatus ToReservationStatus(this object? value) => value switch
        {
            "PENDING" => ReservationStatus.Pending,
            "READY" => ReservationStatus.Ready,
            "COMPLETED" => ReservationStatus.Completed,
            "CANCELLED" => ReservationStatus.Cancelled,
            null or DBNull => throw new InvalidOperationException("Value cannot be null or DBNull for ReservationStatus."),
            _ => throw new InvalidOperationException($"Invalid SQL value '{value}' for ReservationStatus.")
        };

        #endregion
    }
}
