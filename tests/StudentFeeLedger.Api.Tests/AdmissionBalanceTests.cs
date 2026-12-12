using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Tests;

public sealed class AdmissionBalanceTests
{
    [Fact]
    public void CalculatePaid_CountsOnlyPostedPayments()
    {
        var payments = new[]
        {
            new Payment { Amount = 1000, PostedAt = DateTimeOffset.UtcNow },
            new Payment { Amount = 500, PostedAt = DateTimeOffset.UtcNow },
            new Payment { Amount = 700, PostedAt = null }
        };

        Assert.Equal(1500, AdmissionBalance.CalculatePaid(payments, []));
    }

    [Fact]
    public void CalculatePaid_SubtractsReversalsAndRefunds()
    {
        var payments = new[]
        {
            new Payment
            {
                Amount = 1000,
                PostedAt = DateTimeOffset.UtcNow,
                Reversal = new PaymentReversal { Amount = 200 }
            },
            new Payment { Amount = 500, PostedAt = DateTimeOffset.UtcNow }
        };
        var refunds = new[] { new Refund { Amount = 100 } };

        Assert.Equal(1200, AdmissionBalance.CalculatePaid(payments, refunds));
    }

    [Fact]
    public void CalculatePaid_NeverReturnsNegative()
    {
        var payments = new[]
        {
            new Payment
            {
                Amount = 100,
                PostedAt = DateTimeOffset.UtcNow,
                Reversal = new PaymentReversal { Amount = 150 }
            }
        };

        Assert.Equal(0, AdmissionBalance.CalculatePaid(payments, []));
    }

    [Fact]
    public void CalculateDue_NeverReturnsNegative()
    {
        Assert.Equal(500, AdmissionBalance.CalculateDue(5000, 4500));
        Assert.Equal(0, AdmissionBalance.CalculateDue(5000, 6000));
    }
}
