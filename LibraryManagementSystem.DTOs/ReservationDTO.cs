using System;

namespace LibraryManagementSystem.DTOs
{
    /// <summary> Defines the status of a reservation. </summary>
    public enum ReservationStatus
    {
        Pending,
        Ready,
        Completed,
        Cancelled
    }

    /// <summary> Represents book reservation data. </summary>
    public class ReservationDTO
    {
        public int ResId { get; set; }
        public int WorkId { get; set; }
        public int MemberId { get; set; }
        public DateTime ReservationDate { get; set; }
        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
        public DateTime? ExpiryDate { get; set; }
        public int? ReservedItemId { get; set; }
        public DateTime? NotifiedDate { get; set; }
    }
}
