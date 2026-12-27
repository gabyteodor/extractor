// File: GameGridFilterIndicatorTests.cs
// Purpose: Guards that the grid canvas labels success/fail filter output paths for every filter type.
// Part of: Elemental Synthesis - Game Specification

using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace ElementalSynthesis.Web.Tests;

[TestFixture]
public class GameGridFilterIndicatorTests
{
    [TestCase("EF")]
    [TestCase("NF")]
    [TestCase("CNF")]
    [TestCase("CLF")]
    [TestCase("CCF")]
    [TestCase("CBF")]
    [TestCase("CSF")]
    [TestCase("IF")]
    public void GameGridJs_FilterPortIndicators_IncludeFilterType(string typeId)
    {
        var source = ReadGameGridScript();
        var match = Regex.Match(source,
            @"function drawFilterPortIndicators[\s\S]*?!\[(?<types>[^\]]+)\]\.includes\(comp\.typeId\)");

        Assert.That(match.Success, Is.True, "Filter port indicator type list not found in game-grid.js.");
        Assert.That(match.Groups["types"].Value, Does.Contain($"\"{typeId}\""));
    }

    private static string ReadGameGridScript()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "Web", "wwwroot", "js", "game-grid.js");
            if (File.Exists(candidate)) return File.ReadAllText(candidate);
            directory = directory.Parent;
        }

        Assert.Fail("Could not locate Web/wwwroot/js/game-grid.js from the test output directory.");
        return string.Empty;
    }
}
