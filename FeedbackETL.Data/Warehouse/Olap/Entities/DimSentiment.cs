using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Entities;

public partial class DimSentiment
{
    public byte SentimentKey { get; set; }

    public string Sentiment { get; set; }

    public string Description { get; set; }

    public byte NumericValue { get; set; }

    public virtual ICollection<FactFeedBack> FactFeedBacks { get; set; } = new List<FactFeedBack>();
}