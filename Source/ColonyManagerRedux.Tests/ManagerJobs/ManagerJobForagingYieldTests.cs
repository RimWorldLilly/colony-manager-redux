// ManagerJobForagingYieldTests.cs
// Copyright (c) 2026 Alexander Krivács Schrøder

using ColonyManagerRedux.Managers;
using DevTools.Testing;

namespace ColonyManagerRedux.Tests;

[TestFixture(TestType.MainMenu)]
internal sealed class ManagerJobForagingYieldTests
{
    [Test]
    public static void TryCalculateYieldReturnsCalculatedValue()
    {
        var succeeded = ManagerJob_Foraging.TryCalculateYield(
            () => 42,
            out var yield,
            out var exception
        );

        Expect.IsTrue(succeeded);
        Expect.AreEqual(42, yield);
        Expect.IsTrue(exception is null);
    }

    [Test]
    public static void TryCalculateYieldContainsThirdPartyExceptions()
    {
        var succeeded = ManagerJob_Foraging.TryCalculateYield(
            () => throw new NullReferenceException("Broken Plant.YieldNow postfix"),
            out var yield,
            out var exception
        );

        Expect.IsFalse(succeeded);
        Expect.AreEqual(0, yield);
        Expect.IsTrue(exception is NullReferenceException);
    }
}
