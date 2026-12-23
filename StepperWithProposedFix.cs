using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls;

namespace RangeValueRepro;

// The range code of Stepper.cs in 11.0.20 plus one condition, isEchoOfLimitedValue.
public sealed class StepperWithProposedFix : View
{
    const int digits = 4;

    double _requestedValue;
    bool _userSetValue;
    bool _isRecoercing;

    public static readonly BindableProperty MaximumProperty = BindableProperty.Create(nameof(Maximum), typeof(double), typeof(StepperWithProposedFix), 100.0,
        validateValue: (bindable, value) => (double)value >= ((StepperWithProposedFix)bindable).Minimum,
        propertyChanged: (bindable, oldValue, newValue) => ((StepperWithProposedFix)bindable).RecoerceValue());

    public static readonly BindableProperty MinimumProperty = BindableProperty.Create(nameof(Minimum), typeof(double), typeof(StepperWithProposedFix), 0.0,
        validateValue: (bindable, value) => (double)value <= ((StepperWithProposedFix)bindable).Maximum,
        propertyChanged: (bindable, oldValue, newValue) => ((StepperWithProposedFix)bindable).RecoerceValue());

    public static readonly BindableProperty ValueProperty = BindableProperty.Create(nameof(Value), typeof(double), typeof(StepperWithProposedFix), 0.0, BindingMode.TwoWay,
        coerceValue: (bindable, value) =>
        {
            var stepper = (StepperWithProposedFix)bindable;
            var original = (double)value;

            // The view model answers the write-back with the limited value. That isn't a new request.
            var isEchoOfLimitedValue = IsApplyingBinding(stepper) && original == stepper.Value;
            if (!stepper._isRecoercing && !isEchoOfLimitedValue)
            {
                stepper._requestedValue = original;
                stepper._userSetValue = true;
            }

            var coerced = Math.Clamp(Math.Round(original, digits), stepper.Minimum, stepper.Maximum);
            return coerced == original ? value : (object)coerced;
        });

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_applying")]
    static extern ref bool IsApplyingBinding(BindableObject bindable);

    void RecoerceValue()
    {
        _isRecoercing = true;
        try
        {
            Value = _userSetValue ? _requestedValue : Math.Clamp(Value, Minimum, Maximum);
        }
        finally
        {
            _isRecoercing = false;
        }
    }
}
