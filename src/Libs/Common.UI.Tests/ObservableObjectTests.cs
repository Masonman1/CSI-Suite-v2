using Common.UI;
using Xunit;

namespace Common.UI.Tests;

public sealed class ObservableObjectTests
{
    [Fact]
    public void SetField_raises_once_and_ignores_the_same_value()
    {
        var sample = new Sample();
        var raised = 0;
        sample.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(Sample.Name))
            {
                raised++;
            }
        };

        sample.Name = "alpha";
        sample.Name = "alpha";
        Assert.Equal(1, raised);
        Assert.Equal("alpha", sample.Name);
    }

    [Fact]
    public void SetField_reports_whether_the_value_changed()
    {
        var sample = new Sample();
        Assert.True(sample.SetFlag(true));
        Assert.False(sample.SetFlag(true));
        Assert.True(sample.Flag);
    }

    private sealed class Sample : ObservableObject
    {
        private string _name = string.Empty;
        private bool _flag;

        public string Name
        {
            get => _name;
            set => SetField(ref _name, value);
        }

        public bool Flag => _flag;

        public bool SetFlag(bool value) => SetField(ref _flag, value, nameof(Flag));
    }
}
