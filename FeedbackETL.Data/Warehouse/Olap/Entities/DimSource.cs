using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Entities;

public partial class DimSource
{
    public int SourceKey { get; set; }

    public int? SourceId { get; set; }

    public string Channel { get; set; }

    public string SubChannel { get; set; }

    public string SourceType { get; set; }

    public string FileName { get; set; }

    public DateOnly LoadDate { get; set; }

    public virtual ICollection<FactFeedBack> FactFeedBacks { get; set; } = new List<FactFeedBack>();
}
