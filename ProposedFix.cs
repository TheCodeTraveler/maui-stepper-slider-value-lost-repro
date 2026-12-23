using System.Reflection;
using Microsoft.Maui.Controls;

// Adds the proposed condition to the real Stepper and Slider, so it can be tested without a build of .NET MAUI:
//   if (!_isRecoercing && !(IsApplyingBinding && original == Value))
static class ProposedFix
{
    const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    static readonly PropertyInfo _coerceValueProperty = typeof(BindableProperty).GetProperty("CoerceValue", privateInstance)!;
    static readonly FieldInfo _applyingField = typeof(BindableObject).GetField("_applying", privateInstance)!;

    public static void AddTo(params BindableProperty[] valueProperties)
    {
        foreach (var valueProperty in valueProperties)
            AddTo(valueProperty);
    }

    static void AddTo(BindableProperty valueProperty)
    {
        var coerceValue = (BindableProperty.CoerceValueDelegate)_coerceValueProperty.GetValue(valueProperty)!;
        var isRecoercingField = valueProperty.DeclaringType.GetField("_isRecoercing", privateInstance)!;

        _coerceValueProperty.SetValue(valueProperty, (BindableProperty.CoerceValueDelegate)CoerceWithProposedCondition);

        object CoerceWithProposedCondition(BindableObject control, object value)
        {
            var isApplyingBinding = (bool)_applyingField.GetValue(control)!;
            var isCurrentValue = value.Equals(control.GetValue(valueProperty));
            if (!isApplyingBinding || !isCurrentValue)
                return coerceValue(control, value);

            // While _isRecoercing is true, the control's own code doesn't store the value as a new request
            var wasRecoercing = isRecoercingField.GetValue(control);
            isRecoercingField.SetValue(control, true);
            try
            {
                return coerceValue(control, value);
            }
            finally
            {
                isRecoercingField.SetValue(control, wasRecoercing);
            }
        }
    }
}
