// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Net;
using Apodofos.Local;
using Microsoft.AspNetCore.Http;

namespace Apodofos.Tests;

public class LocalShellTests
{
    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("::1", true)]
    [InlineData("0.0.0.0", false)]
    [InlineData("::", false)]
    [InlineData("192.168.1.20", false)]
    [InlineData("::ffff:127.0.0.1", true)]
    public void OnlyLoopbackAddressesAreAccepted(string address, bool accepted)
    {
        Assert.Equal(accepted, LocalShell.IsLoopbackAddress(IPAddress.Parse(address)));
    }

    [Fact]
    public void WrongAndMissingTokensAreRejected()
    {
        var context = new DefaultHttpContext();
        context.Request.QueryString = new QueryString("?token=wrong");
        Assert.False(LocalShell.TokenMatches(context.Request, "correct"));

        context.Request.QueryString = QueryString.Empty;
        Assert.False(LocalShell.TokenMatches(context.Request, "correct"));
    }

    [Fact]
    public void ExactSessionTokenIsAccepted()
    {
        var context = new DefaultHttpContext();
        context.Request.QueryString = new QueryString("?token=correct");
        Assert.True(LocalShell.TokenMatches(context.Request, "correct"));
    }
}
