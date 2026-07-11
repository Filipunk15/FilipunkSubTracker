using System.ComponentModel.DataAnnotations;

namespace SubTrackerPro.Models;

public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required(ErrorMessage = "Název je povinný")]
    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(0.01, 999999.99, ErrorMessage = "Zadejte platnou částku")]
    public decimal Amount { get; set; }

    public string Currency { get; set; } = "CZK";
    public BillingCycle BillingCycle { get; set; } = BillingCycle.Monthly;
    public DateTime NextBillingDate { get; set; } = DateTime.Today.AddMonths(1);
    public string Category { get; set; } = "Ostatní";
    public string Color { get; set; } = "#6366f1";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int DaysUntilNextBilling => (NextBillingDate.Date - DateTime.Today).Days;

    public Guid? GroupId { get; set; }

    public decimal MonthlyEquivalent => BillingCycle switch
    {
        BillingCycle.Weekly  => Amount * 4.33m,
        BillingCycle.Monthly => Amount,
        BillingCycle.Yearly  => Amount / 12m,
        _                    => Amount
    };

    public string BillingCycleLabel => BillingCycle switch
    {
        BillingCycle.Weekly  => "týdně",
        BillingCycle.Monthly => "měsíčně",
        BillingCycle.Yearly  => "ročně",
        _                    => ""
    };
}

public enum BillingCycle { Weekly, Monthly, Yearly }
