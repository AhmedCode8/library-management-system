namespace LibraryManagementSystem.DTOs.ElectronicBooks
{
    /// <summary> Represents electronic book edition data of a work. </summary>
    public class BookElecDTO
    {
        public int ElecId { get; set; }
        public int WorkId { get; set; }
        public string? Isbn { get; set; }
        public string? FileFormat { get; set; }
        public double? FileSizeMb { get; set; }
        public string? AccessUrl { get; set; }
        public bool DrmProtection { get; set; } = false;
    }
}
