// Chapter 11 — Modern C# in Practice — Capstone — NEW IN C# 15
// ----------------------------------------------------------------
// Exercise: Apply the Exhaustive Domain Modeling Pattern to an
//   order router that only handles buys. Declare a closed record
//   Order with a required Symbol and Quantity and three sealed
//   cases: MarketOrder, LimitOrder with a LimitPrice, and StopOrder
//   with a StopPrice. Model the routing result as a union,
//   RouteResult, of three unrelated records: Routed, Held, and
//   Refused. Write Route(Order order,
//   decimal lastPrice), which refuses a non-positive quantity,
//   routes market orders at once, routes a limit buy only when the
//   last price is at or below its limit and a stop buy only when
//   it's at or above its stop, and holds everything else. Add a
//   Describe method that turns any RouteResult into a line of
//   text. No switch over Order may use a discard arm. Then add a
//   fourth case, a sealed record IcebergOrder, build, and count
//   the warnings.
//
// Hint: QuantLite's Instrument and TradeOutcome are the template.
//   A when clause on a type pattern handles the price check, and
//   the switch over the union keeps a null arm for
//   default(RouteResult).
// ----------------------------------------------------------------

namespace KeepUpCs.Exercises.Ch11;

// ── The order kinds: a closed hierarchy (shared data, one base) ──

/// <summary>Every order the router accepts. closed = implicitly abstract, cases fixed.</summary>
public closed record Order
{
    public required string Symbol { get; init; }
    public required int Quantity { get; init; }
}

/// <summary>Buy now at whatever the market pays.</summary>
public sealed record MarketOrder : Order;

/// <summary>Buy only at LimitPrice or better.</summary>
public sealed record LimitOrder : Order
{
    public required decimal LimitPrice { get; init; }
}

/// <summary>Buy once the market trades at or above StopPrice.</summary>
public sealed record StopOrder : Order
{
    public required decimal StopPrice { get; init; }
}

// Step 2 of the exercise: uncomment this, build, and the router
// reports CS8509 in Route and in Kind, one warning per decision
// the new case needs. (Under TreatWarningsAsErrors they are errors.)
//
// public sealed record IcebergOrder : Order
// {
//     public required int VisibleQuantity { get; init; }
// }

// ── The routing result: a union (unrelated cases, one question) ──

/// <summary>The order went to the exchange.</summary>
public sealed record Routed(string Symbol, int Quantity, decimal Price);

/// <summary>The order is parked until the market reaches it.</summary>
public sealed record Held(string Symbol, string Reason);

/// <summary>The order can never be routed as written.</summary>
public sealed record Refused(string Symbol, string Reason);

/// <summary>Exactly one of the three routing results.</summary>
public union RouteResult(Routed, Held, Refused);

public static class OrderRouter
{
    /// <summary>Routes one buy order. Each return is a union conversion to RouteResult.</summary>
    public static RouteResult Route(Order order, decimal lastPrice)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.Quantity <= 0)
            return new Refused(order.Symbol, "quantity must be positive");

        // Exhaustive over the closed hierarchy: no discard arm.
        return order switch
        {
            MarketOrder => new Routed(order.Symbol, order.Quantity, lastPrice),
            LimitOrder l when lastPrice <= l.LimitPrice => new Routed(order.Symbol, order.Quantity, lastPrice),
            LimitOrder l => new Held(order.Symbol, $"waiting for {l.LimitPrice:N2} or better"),
            StopOrder s when lastPrice >= s.StopPrice => new Routed(order.Symbol, order.Quantity, lastPrice),
            StopOrder s => new Held(order.Symbol, $"stop at {s.StopPrice:N2} not triggered"),
        };
    }

    /// <summary>A short label per order kind, also exhaustive without a discard.</summary>
    public static string Kind(Order order) => order switch
    {
        MarketOrder => "market",
        LimitOrder => "limit",
        StopOrder => "stop",
    };

    /// <summary>Exhaustive over the union, with a null arm for default(RouteResult).</summary>
    public static string Describe(RouteResult result) => result switch
    {
        Routed r => $"routed {r.Quantity} {r.Symbol} at {r.Price:N2}",
        Held h => $"held {h.Symbol}: {h.Reason}",
        Refused f => $"refused {f.Symbol}: {f.Reason}",
        null => "no result recorded",
    };
}

public static class CSharp15Demo
{
    public static void Run()
    {
        Console.WriteLine("Ch11 New in C# 15 — Exhaustive Domain Modeling: an order router");
        Console.WriteLine(new string('─', 60));

        const decimal lastPrice = 101.50m;
        Console.WriteLine($"  Last trade: {lastPrice:N2}");

        Order[] orders =
        [
            new MarketOrder { Symbol = "AAPL", Quantity = 100 },
            new LimitOrder { Symbol = "MSFT", Quantity = 50, LimitPrice = 102.00m },
            new LimitOrder { Symbol = "NVDA", Quantity = 20, LimitPrice = 99.00m },
            new StopOrder { Symbol = "AMZN", Quantity = 30, StopPrice = 105.00m },
            new StopOrder { Symbol = "TSLA", Quantity = 0, StopPrice = 100.00m },
        ];

        foreach (var order in orders)
        {
            var result = OrderRouter.Route(order, lastPrice);
            Console.WriteLine($"  {OrderRouter.Kind(order),-6} → {OrderRouter.Describe(result)}");
        }

        Console.WriteLine($"  {"(none)",-6} → {OrderRouter.Describe(default)}");
        Console.WriteLine();
        Console.WriteLine("  Add IcebergOrder and the build lists every switch that must change (CS8509).");
    }
}
