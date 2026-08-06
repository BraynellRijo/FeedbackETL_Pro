using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Entities;

public partial class DimDate
{
    public int DateKey { get; set; }

    public DateOnly FullDate { get; set; }

    public byte Day { get; set; }

    public byte Month { get; set; }

    public string MonthName { get; set; }

    public byte Quarter { get; set; }

    public short Year { get; set; }

    public int YearMonth { get; set; }

    public string YearQuarter { get; set; }

    public byte WeekDay { get; set; }

    public string WeekDayName { get; set; }

    public bool IsWeekend { get; set; }

    public virtual ICollection<FactFeedBack> FactFeedBacks { get; set; } = new List<FactFeedBack>();
}