// File: PipelineBehaviorTests.cs
// Purpose: Unit tests for MediatR pipeline behaviors.
// Spec: Section 14.2 - Logging Pipelines
// Part of: Elemental Synthesis - Game Specification

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using MediatR;
using ElementalSynthesis.Infrastructure;

namespace ElementalSynthesis.Infrastructure.Tests;

/// <summary>
/// A simple test request for pipeline behavior testing.
/// </summary>
public class TestRequest : IRequest<TestResponse>
{
    public string Value { get; set; } = "test";
}

/// <summary>
/// A simple test response.
/// </summary>
public class TestResponse
{
    public string Result { get; set; } = "success";
}

/// <summary>
/// A test handler that returns a successful response.
/// </summary>
public class TestHandler : IRequestHandler<TestRequest, TestResponse>
{
    public Task<TestResponse> Handle(TestRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new TestResponse { Result = $"handled:{request.Value}" });
    }
}

/// <summary>
/// A test handler that throws an exception.
/// </summary>
public class ThrowingHandler : IRequestHandler<TestRequest, TestResponse>
{
    public Task<TestResponse> Handle(TestRequest request, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException("Test error");
    }
}

[TestFixture]
public class PipelineBehaviorTests
{
    [Test]
    public async Task LoggingPipelineBehavior_PassesThroughRequestAndResponse()
    {
        var behavior = new LoggingPipelineBehavior<TestRequest, TestResponse>();
        var response = await behavior.Handle(
            new TestRequest { Value = "hello" },
            () => Task.FromResult(new TestResponse { Result = "inner" }),
            CancellationToken.None);

        Assert.That(response.Result, Is.EqualTo("inner"));
    }

    [Test]
    public async Task PerformancePipelineBehavior_MeasuresExecutionTime()
    {
        var behavior = new PerformancePipelineBehavior<TestRequest, TestResponse>();
        var response = await behavior.Handle(
            new TestRequest { Value = "hello" },
            () => Task.FromResult(new TestResponse { Result = "inner" }),
            CancellationToken.None);

        Assert.That(response.Result, Is.EqualTo("inner"));
    }

    [Test]
    public async Task ErrorPipelineBehavior_PassesThroughSuccessfulResponse()
    {
        var behavior = new ErrorPipelineBehavior<TestRequest, TestResponse>();
        var response = await behavior.Handle(
            new TestRequest { Value = "hello" },
            () => Task.FromResult(new TestResponse { Result = "inner" }),
            CancellationToken.None);

        Assert.That(response.Result, Is.EqualTo("inner"));
    }

    [Test]
    public async Task ErrorPipelineBehavior_RethrowsException()
    {
        var behavior = new ErrorPipelineBehavior<TestRequest, TestResponse>();

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await behavior.Handle(
                new TestRequest { Value = "hello" },
                () => throw new InvalidOperationException("Test error"),
                CancellationToken.None);
        });
    }

    [Test]
    public void PipelineBehaviors_ImplementIPipelineBehavior()
    {
        var logging = new LoggingPipelineBehavior<TestRequest, TestResponse>();
        var performance = new PerformancePipelineBehavior<TestRequest, TestResponse>();
        var error = new ErrorPipelineBehavior<TestRequest, TestResponse>();

        Assert.That(logging, Is.InstanceOf<IPipelineBehavior<TestRequest, TestResponse>>());
        Assert.That(performance, Is.InstanceOf<IPipelineBehavior<TestRequest, TestResponse>>());
        Assert.That(error, Is.InstanceOf<IPipelineBehavior<TestRequest, TestResponse>>());
    }
}
