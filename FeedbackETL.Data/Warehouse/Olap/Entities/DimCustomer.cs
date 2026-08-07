using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Entities;

public partial class DimCustomer
{
    public int CustomerKey { get; set; }

    public int CustomerId { get; set; }

    public string Name { get; set; }

    public string Email { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public bool IsActive { get; set; }

    public string Country { get; set; }

    public byte? Age { get; set; }

    public string CustomerType { get; set; }

    public string Segment { get; set; }

    public virtual ICollection<FactFeedBack> FactFeedBacks { get; set; } = new List<FactFeedBack>();
}