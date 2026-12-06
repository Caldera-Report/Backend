using System.ComponentModel.DataAnnotations.Schema;

namespace CalderaReport.Domain.DB;

public class ActivityReport
{
    public long Id { get; set; }
    public DateTime Date { get; set; }
    public long ActivityId { get; set; }
    public bool NeedsFullCheck { get; set; }
    public int? PlayerCount { get; set; }

    public List<ActivityReportPlayer> Players { get; set; } = new List<ActivityReportPlayer>();
    public Activity? Activity { get; set; }

    [NotMapped]
    public long BungieActivityId { get; set; }
}
