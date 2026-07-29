using Dreamine.UI.Wpf.Equipment.DreamineVirtualKeyboard;
using Xunit;

namespace Dreamine.UI.Wpf.Equipment.Tests;

public sealed class HangulComposerTests
{
    [Theory]
    [InlineData("ㅎ", true)]
    [InlineData("ㅏ", true)]
    [InlineData("A", false)]
    [InlineData("가", false)]
    public void IsComposableJamo_detects_single_supported_jamo(string text, bool expected)
    {
        Assert.Equal(expected, HangulComposer.IsComposableJamo(text));
    }

    [Fact]
    public void Input_composes_basic_syllable_with_final_consonant()
    {
        var composer = new HangulComposer();

        AssertEdit(composer.Input("ㅎ"), 0, "ㅎ");
        AssertEdit(composer.Input("ㅏ"), 1, "하");
        AssertEdit(composer.Input("ㄴ"), 1, "한");
    }

    [Fact]
    public void Input_combines_vowels_into_compound_medial()
    {
        var composer = new HangulComposer();

        AssertEdit(composer.Input("ㄱ"), 0, "ㄱ");
        AssertEdit(composer.Input("ㅗ"), 1, "고");
        AssertEdit(composer.Input("ㅏ"), 1, "과");
    }

    [Fact]
    public void Input_splits_final_consonant_when_followed_by_vowel()
    {
        var composer = new HangulComposer();

        composer.Input("ㄱ");
        composer.Input("ㅏ");
        composer.Input("ㄴ");

        AssertEdit(composer.Input("ㅏ"), 1, "가나");
    }

    [Fact]
    public void Input_uses_text_before_caret_for_trailing_composition()
    {
        var composer = new HangulComposer();

        AssertEdit(composer.Input("ㅁ", "가"), 1, "감");
    }

    [Fact]
    public void Input_resets_on_non_jamo_text()
    {
        var composer = new HangulComposer();

        composer.Input("ㄱ");
        AssertEdit(composer.Input("abc"), 0, "abc");
        AssertEdit(composer.Input("ㅏ"), 0, "ㅏ");
    }

    private static void AssertEdit(HangulEdit edit, int replaceCount, string text)
    {
        Assert.Equal(replaceCount, edit.ReplaceCount);
        Assert.Equal(text, edit.Text);
    }
}
