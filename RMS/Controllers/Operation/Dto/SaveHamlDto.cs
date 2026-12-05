using static RMS.Models.Common.EnumForEntity;

namespace RMS.Controllers.Operation.Dto;

public class SaveHamlDto
{
    public Guid BarAvordUserId { get; set; }
    public Guid SourceRizMetreId { get; set; }
    public NoeFehrestBaha NoeFBId { get; set; }
    public long Year { get;set; }
    public string ItemFBShomareh { get; set; }
    //public Guid BarAvordHamlId { get;set; }
    public long Shomareh { get; set;}
    public decimal? MeghdarJoz { get; set; }
    public int LevelNumber { get; set; }
    public long? ConditionContextId { get; set; }
    public string? BaseFBItem { get; set; }
}
