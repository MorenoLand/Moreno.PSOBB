using System.Text.Json;
using PsoBB.Text;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden fixtures for the UTF-16 profanity/word filter normalized scanner, generated from the
/// machine code.
/// </summary>
[Collection("Game state")]
public sealed class WordFilterGoldenTests : IDisposable
{
	public WordFilterGoldenTests() => WordFilter.ResetGlobals();

	public void Dispose() => WordFilter.ResetGlobals();

	public static IEnumerable<object[]> ApplyPatternGroupVectors() => GoldenVectors.Load("00813B18.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("source").GetString()!,
			vector.GetProperty("patterns").EnumerateArray().Select(static e => e.GetString()!).ToArray(),
			vector.GetProperty("filtered").GetString()!,
		});

	[Theory]
	[MemberData(nameof(ApplyPatternGroupVectors))]
	public void ApplyPatternGroupMatchesTheMachineCode(string source, string[] patterns, string filtered)
	{
		char[] destination = new char[260];
		WordFilter.ApplyPatternGroup(source, destination, patterns);
		int nul = Array.IndexOf(destination, '\0');
		string actual = nul >= 0 ? new string(destination, 0, nul) : new string(destination);
		Assert.Equal(filtered, actual);
	}

	public static IEnumerable<object[]> FilterVectors() => GoldenVectors.Load("00813A78.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("enabled").GetBoolean(),
			vector.GetProperty("source").GetString()!,
			vector.GetProperty("patterns").EnumerateArray().Select(static e => e.GetString()!).ToArray(),
			vector.GetProperty("filtered").GetString()!,
		});

	[Theory]
	[MemberData(nameof(FilterVectors))]
	public void FilterMatchesTheMachineCode(bool enabled, string source, string[] patterns, string filtered)
	{
		WordFilter.GroupCount = 1;
		WordFilter.Enabled = enabled;
		WordFilter.PatternGroups = [patterns];

		string actual = WordFilter.Filter(source);
		Assert.Equal(filtered, actual);
	}

	public static IEnumerable<object[]> FilterBoundedVectors() => GoldenVectors.Load("00813E08.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("enabled").GetBoolean(),
			vector.GetProperty("source").GetString()!,
			vector.GetProperty("maxLength").GetInt32(),
			vector.GetProperty("patterns").EnumerateArray().Select(static e => e.GetString()!).ToArray(),
			vector.GetProperty("filtered").GetString()!,
		});

	[Theory]
	[MemberData(nameof(FilterBoundedVectors))]
	public void FilterBoundedMatchesTheMachineCode(bool enabled, string source, int maxLength, string[] patterns, string filtered)
	{
		WordFilter.GroupCount = 1;
		WordFilter.Enabled = enabled;
		WordFilter.PatternGroups = [patterns];

		string actual = WordFilter.FilterBounded(source, maxLength);
		Assert.Equal(filtered, actual);
	}
}
