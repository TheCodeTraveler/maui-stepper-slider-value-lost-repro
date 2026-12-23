using System.ComponentModel;
using System.Reflection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;
using Microsoft.Maui.Dispatching;

DispatcherProvider.SetCurrent(new InlineDispatcherProvider());
Console.WriteLine($"Microsoft.Maui.Controls {typeof(Stepper).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion}");

const string limitFromPage = "Maximum='{Binding BindingContext.PageMaximum, Source={RelativeSource AncestorType={x:Type ContentPage}}}'";
const string limitFromPageWithFallback = "Maximum='{Binding BindingContext.PageMaximum, Source={RelativeSource AncestorType={x:Type ContentPage}}, FallbackValue=1000000}'";
const string limitFromNamedPage = "Maximum='{Binding BindingContext.PageMaximum, Source={x:Reference ThePage}}'";

Leg[] legs =
[
    new("bug", IsValueLost: true,
    [
        new("Stepper, one view model, Value before Maximum", "<Stepper Value='{Binding Quantity}' Maximum='{Binding Maximum}' />", 150),
        new("Slider, one view model, Value before Maximum", "<Slider Value='{Binding Quantity}' Maximum='{Binding Maximum}' />", 150),
        new("Stepper in a row, Maximum from the page", $"<Stepper {limitFromPage} Value='{{Binding Quantity}}' />", 150, IsRow: true),
        new("Slider in a row, Maximum from the page", $"<Slider {limitFromPage} Value='{{Binding Quantity}}' />", 150, IsRow: true),
        new("Stepper in a row, the same, Value first", $"<Stepper Value='{{Binding Quantity}}' {limitFromPage} />", 150, IsRow: true),
        new("Slider in a row, the same, Value first", $"<Slider Value='{{Binding Quantity}}' {limitFromPage} />", 150, IsRow: true),
    ]),
    new("control", IsValueLost: false,
    [
        new("Stepper, one view model, Maximum before Value", "<Stepper Maximum='{Binding Maximum}' Value='{Binding Quantity}' />", 150),
        new("Slider, one view model, Maximum before Value", "<Slider Maximum='{Binding Maximum}' Value='{Binding Quantity}' />", 150),
        new("Slider, one view model, Value before Minimum", "<Slider Value='{Binding Quantity}' Minimum='{Binding Minimum}' />", -20),
        new("Stepper, Value first, no PropertyChanged", "<Stepper Value='{Binding Quantity}' Maximum='{Binding Maximum}' />", 150, RaisesPropertyChanged: false),
        new("Stepper in a row, Maximum from the item", "<Stepper Maximum='{Binding Maximum}' Value='{Binding Quantity}' />", 150, IsRow: true),
        new("Slider in a row, Maximum from the item", "<Slider Maximum='{Binding Maximum}' Value='{Binding Quantity}' />", 150, IsRow: true),
    ]),
    new("workaround", IsValueLost: false,
    [
        new("Stepper in a row, FallbackValue on Maximum", $"<Stepper {limitFromPageWithFallback} Value='{{Binding Quantity}}' />", 150, IsRow: true),
        new("Slider in a row, FallbackValue on Maximum", $"<Slider {limitFromPageWithFallback} Value='{{Binding Quantity}}' />", 150, IsRow: true),
        new("Stepper in a row, page through x:Reference", $"<Stepper {limitFromNamedPage} Value='{{Binding Quantity}}' />", 150, IsRow: true),
        new("Slider in a row, page through x:Reference", $"<Slider {limitFromNamedPage} Value='{{Binding Quantity}}' />", 150, IsRow: true),
    ]),
    new("fix", IsValueLost: false,
    [
        new("StepperWithProposedFix, Value before Maximum", "<local:StepperWithProposedFix Value='{Binding Quantity}' Maximum='{Binding Maximum}' />", 150),
        new("StepperWithProposedFix in a row", $"<local:StepperWithProposedFix {limitFromPage} Value='{{Binding Quantity}}' />", 150, IsRow: true),
    ]),
];

var requestedLegs = args.Length == 0 ? legs : legs.Where(leg => args.Contains(leg.Name)).ToArray();
var isEveryLegAsExpected = requestedLegs.Length > 0;

foreach (var leg in requestedLegs)
{
    Console.WriteLine($"{Environment.NewLine}{leg.Name}: the value should be {(leg.IsValueLost ? "LOST" : "kept")}");
    foreach (var example in leg.Examples)
    {
        var item = LoadPage(example);
        var isValueLost = item.Quantity != example.Quantity;
        var isAsExpected = isValueLost == leg.IsValueLost;
        isEveryLegAsExpected &= isAsExpected;
        Console.WriteLine(FormattableString.Invariant($"  {(isAsExpected ? "ok  " : "FAIL")} {example.Name,-48} view model {example.Quantity} -> {item.Quantity,-4} written: {string.Join(", ", item.Writes)}"));
    }
}

return isEveryLegAsExpected ? 0 : 1;

static Item LoadPage(Example example)
{
    var item = new Item(example.Quantity, example.RaisesPropertyChanged);
    var content = example.IsRow
        ? $"<VerticalStackLayout BindableLayout.ItemsSource='{{Binding Items}}'><BindableLayout.ItemTemplate><DataTemplate>{example.Xaml}</DataTemplate></BindableLayout.ItemTemplate></VerticalStackLayout>"
        : $"<VerticalStackLayout BindingContext='{{Binding Items[0]}}'>{example.Xaml}</VerticalStackLayout>";

    var page = new ContentPage().LoadFromXaml($"""
        <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
                     xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
                     xmlns:local="clr-namespace:RangeValueRepro;assembly=RangeValueRepro"
                     x:Name="ThePage">{content}</ContentPage>
        """);
    page.BindingContext = new PageViewModel([item]);
    return item;
}

record Leg(string Name, bool IsValueLost, Example[] Examples);

record Example(string Name, string Xaml, double Quantity, bool IsRow = false, bool RaisesPropertyChanged = true);

public sealed class PageViewModel(IReadOnlyList<Item> items)
{
    public double PageMaximum { get; } = 500;
    public IReadOnlyList<Item> Items { get; } = items;
}

public sealed class Item(double quantity, bool raisesPropertyChanged) : INotifyPropertyChanged
{
    double _quantity = quantity;

    public event PropertyChangedEventHandler? PropertyChanged;

    public double Minimum { get; } = -50;
    public double Maximum { get; } = 500;
    public List<double> Writes { get; } = [];

    public double Quantity
    {
        get => _quantity;
        set
        {
            Writes.Add(value);
            if (_quantity == value)
                return;

            _quantity = value;
            if (raisesPropertyChanged)
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Quantity)));
        }
    }
}

sealed class InlineDispatcherProvider : IDispatcherProvider
{
    readonly InlineDispatcher _dispatcher = new();

    public IDispatcher GetForCurrentThread() => _dispatcher;
}

sealed class InlineDispatcher : IDispatcher
{
    public bool IsDispatchRequired => false;

    public IDispatcherTimer CreateTimer() => throw new NotSupportedException();

    public bool Dispatch(Action action)
    {
        action();
        return true;
    }

    public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();
}
