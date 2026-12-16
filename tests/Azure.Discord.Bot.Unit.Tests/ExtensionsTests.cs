using Azure.Discord.Bot.Service;

namespace Azure.Discord.Bot.Unit.Tests;

[Trait("Category", "UnitTest")]
public class ExtensionsTests
{
	[Theory]
	[InlineData("https://dev.azure.com/org", "https://dev.azure.com/org/")]
	[InlineData("https://dev.azure.com/org/", "https://dev.azure.com/org/")]
	[InlineData("", "")]
	public void EnsureTrailing_appends_the_character_once(string value, string expected)
	{
		Assert.Equal(expected, value.EnsureTrailing('/'));
	}
}
