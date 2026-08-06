using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Entities;

public partial class DimProduct
{
    public int ProductKey { get; set; }

    public int ProductId { get; set; }

    public string Name { get; set; }

    public string Category { get; set; }

    public DateTime? LoadDate { get; set; }

    public virtual ICollection<FactFeedBack> FactFeedBacks { get; set; } = new List<FactFeedBack>();
}