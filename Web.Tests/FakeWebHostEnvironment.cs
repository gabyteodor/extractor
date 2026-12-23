// File: FakeWebHostEnvironment.cs
// Purpose: Minimal host environment for rendering environment-aware components.
// Part of: Elemental Synthesis - Game Specification

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace ElementalSynthesis.Web.Tests;

internal sealed class FakeWebHostEnvironment : IWebHostEnvironment
{
    public FakeWebHostEnvironment(string environmentName) => EnvironmentName = environmentName;

    public string EnvironmentName { get; set; }
    public string ApplicationName { get; set; } = "ElementalSynthesis.Web";
    public string WebRootPath { get; set; } = string.Empty;
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public string ContentRootPath { get; set; } = string.Empty;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
