using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Entities;

public partial class FactFeedBack
{
    public int FeedBackKey { get; set; }

    public int DateKey { get; set; }

    public int ProductKey { get; set; }

    public int CustomerKey { get; set; }

    public int SourceKey { get; set; }

    public byte SentimentKey { get; set; }

    public string CommentId { get; set; }

    public byte? Rating { get; set; }

    public byte? SatisfactionScore { get; set; }

    public bool IsPositive { get; set; }

    public bool IsNeutral { get; set; }

    public bool IsNegative { get; set; }

    public int CommentCount { get; set; }

    public DateTime? EtlloadDate { get; set; }

    public virtual DimCustomer CustomerKeyNavigation { get; set; }

    public virtual DimDate DateKeyNavigation { get; set; }

    public virtual DimProduct ProductKeyNavigation { get; set; }

    public virtual DimSentiment SentimentKeyNavigation { get; set; }

    public virtual DimSource SourceKeyNavigation { get; set; }
}