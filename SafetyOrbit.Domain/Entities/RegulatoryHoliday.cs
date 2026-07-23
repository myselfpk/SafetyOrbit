using SafetyOrbit.Domain.Common;

namespace SafetyOrbit.Domain.Entities;

public sealed class RegulatoryHoliday : BaseEntity
{
    public string Country { get; set; } = string.Empty;
    public DateTime HolidayDate { get; set; }
    public string Name { get; set; } = string.Empty;
}
