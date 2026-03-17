namespace SportZone.Shared.DTOs
{
    public class RegulationFacilityDto
    {
        public int RegulationFacilityId { get; set; }
        public int FacId { get; set; }

        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        public string? Status { get; set; }
    }
}
