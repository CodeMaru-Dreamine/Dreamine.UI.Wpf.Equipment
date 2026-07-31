using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Dreamine.UI.Abstractions.VirtualKeyboard;
using Dreamine.UI.Wpf.Equipment.DreamineVirtualKeyboard;
using SharpHook.Native;
using Xunit;
using VirtualKey = Dreamine.UI.Wpf.Equipment.DreamineVirtualKeyboard.Key;

namespace Dreamine.UI.Wpf.Equipment.Tests;

public sealed class VirtualKeyboardLogicTests
{
    [Fact]
    public void Layout_converter_selects_expected_template()
    {
        RunSta(() =>
        {
            var defaultTemplate = new DataTemplate();
            var numericTemplate = new DataTemplate();
            var converter = new KeyboardLayoutSelectorConverter
            {
                DefaultTemplate = defaultTemplate,
                NumPadTemplate = numericTemplate,
            };

            Assert.Same(numericTemplate, converter.Convert(VkLayout.Numeric, typeof(DataTemplate), null!, CultureInfo.InvariantCulture));
            Assert.Same(defaultTemplate, converter.Convert(VkLayout.Text, typeof(DataTemplate), null!, CultureInfo.InvariantCulture));
            Assert.Same(defaultTemplate, converter.Convert("Numeric", typeof(DataTemplate), null!, CultureInfo.InvariantCulture));
            Assert.Throws<NotImplementedException>(() =>
                converter.ConvertBack(VkLayout.Text, typeof(DataTemplate), null!, CultureInfo.InvariantCulture));
        });
    }

    [Fact]
    public void Key_uses_expected_defaults_and_dependency_properties()
    {
        RunSta(() =>
        {
            var key = new VirtualKey();

            Assert.False(key.Focusable);
            Assert.False(key.IsTabStop);
            Assert.Equal(ClickMode.Press, key.ClickMode);

            key.IsPressed = true;
            key.KeyCode = KeyCode.VcA;

            Assert.True(key.IsPressed);
            Assert.Equal(KeyCode.VcA, key.KeyCode);
        });
    }

    [Theory]
    [InlineData(false, false, LanguageCode.en_US, true, "a")]
    [InlineData(true, false, LanguageCode.en_US, true, "A")]
    [InlineData(false, true, LanguageCode.en_US, true, "A")]
    [InlineData(true, true, LanguageCode.en_US, true, "a")]
    [InlineData(false, false, LanguageCode.ko_KR, true, "ㅁ")]
    [InlineData(false, false, LanguageCode.zh_CN, true, "日")]
    [InlineData(false, false, LanguageCode.ko_KR, false, "a")]
    public void Key_returns_letter_text_for_input_state(
        bool shift,
        bool capsLock,
        LanguageCode language,
        bool imeMode,
        string expected)
    {
        RunSta(() =>
        {
            var key = new VirtualKey { KeyCode = KeyCode.VcA };

            Assert.Equal(expected, key.GetDisplayText(shift, capsLock, language, imeMode));
        });
    }

    [Fact]
    public void Key_uses_language_shift_symbol_and_fallback_mappings()
    {
        RunSta(() =>
        {
            var korean = new VirtualKey { KeyCode = KeyCode.VcR };
            var symbol = new VirtualKey { KeyCode = KeyCode.Vc1 };
            var fallback = new VirtualKey { KeyCode = KeyCode.VcA };

            Assert.Equal("ㄲ", korean.GetDisplayText(true, false, LanguageCode.ko_KR, true));
            Assert.Equal("!", symbol.GetDisplayText(true, false, LanguageCode.en_US, true));
            Assert.Equal("a", fallback.GetDisplayText(false, false, LanguageCode.vi_VN, true));

            korean.UpdateKey(true, false, LanguageCode.ko_KR, true);
            Assert.Equal("ㄲ", korean.Content);
        });
    }

    [Fact]
    public void Key_returns_empty_and_does_not_update_for_unmapped_code()
    {
        RunSta(() =>
        {
            var key = new VirtualKey { KeyCode = KeyCode.VcF1, Content = "unchanged" };

            Assert.Empty(key.GetDisplayText(false, false, LanguageCode.en_US, true));
            key.UpdateKey(false, false, LanguageCode.en_US, true);
            Assert.Equal("unchanged", key.Content);
        });
    }

    [Fact]
    public void Enter_action_group_round_trips_dependency_properties()
    {
        RunSta(() =>
        {
            var provider = new DreamineEnterActionGroupProvider();
            var action = new StubEnterActionProvider();

            provider.GroupId = "group-a";
            provider.Commit = action;

            Assert.Equal("group-a", provider.GroupId);
            Assert.Same(action, provider.Commit);
        });
    }

    private static void RunSta(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception caught)
            {
                exception = caught;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (exception is not null)
            ExceptionDispatchInfo.Capture(exception).Throw();
    }

    private sealed class StubEnterActionProvider : IEnterActionProvider
    {
        public DependencyObject? PlacementTarget { get; set; }

        public Task<EnterActionResult> ExecuteAsync() => Task.FromResult<EnterActionResult>(new OkEnterActionResult());

        public object Read() => "value";
    }
}
