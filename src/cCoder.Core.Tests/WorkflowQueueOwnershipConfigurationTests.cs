// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System.Collections.Generic;
using cCoder.Core;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace cCoder.Core.Tests;

public sealed partial class WorkflowQueueOwnershipConfigurationTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void WebQueueClaimingHonorsExplicitConfiguration(
        string configuredValue,
        bool expected)
    {
        // Given
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(initialData: new Dictionary<string, string>
            {
                ["Workflow:QueueInstanceManagement:ClaimQueuedInstancesFromWeb"] =
                    configuredValue
            })
            .Build();

        // When
        bool actual = WebApplicationExtensions
            .ShouldClaimQueuedInstancesFromWeb(configuration: configuration);

        // Then
        Assert.Equal(expected: expected, actual: actual);
    }
}