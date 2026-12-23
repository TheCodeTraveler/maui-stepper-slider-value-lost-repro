# maui-stepper-slider-value-lost-repro

In .NET MAUI, a `Stepper` or `Slider` with a two-way bound `Value` changes the view model when `Maximum` is applied after `Value`. A view model value of 150 becomes 100 (`Stepper`) or 1 (`Slider`), and nobody touched the control. It needs a view model that raises `PropertyChanged`.

Reported as [dotnet/maui#42334](https://github.com/dotnet/maui/issues/42334).

## Run it

```shell
dotnet run -c Release
```

It needs the .NET SDK 11.0.100 (`global.json`), but no workload, device or emulator. It is a console app that loads XAML pages, sets their `BindingContext`, and prints what the view model holds afterwards. Run one scenario with `dotnet run -c Release -- bug`:

| Scenario | What it shows |
|---|---|
| `bug` | The view model's value is lost |
| `control` | The value is kept |
| `workaround` | The value is kept, with `FallbackValue` or `x:Reference` before `Value` |
| `fix` | The value is kept in the same cases as `bug`, once the proposed condition is added to the real `Stepper` and `Slider` |

Each scenario also checks that the control applied its range and shows the same value as the view model. The exit code is 0 only when every scenario that ran does what the table says. [CI](../../actions/workflows/repro.yml) runs each scenario separately on .NET MAUI 10.0.130 and 11.0.20.

## Observed and expected

Expected: showing a value never changes it. `Maximum` is 500.

| Case | `Stepper`: 150 becomes | `Slider`: 150 becomes |
|---|---|---|
| Bug: one view model, `Value` before `Maximum` | **100** | **1** |
| Bug: list row, `Maximum` from the page, before or after `Value` | **100** | **1** |
| Control: one view model, `Maximum` before `Value` | 150 | 150 |
| Control: `Value` before `Maximum`, no `PropertyChanged` | 150 | not run |
| Control: list row, `Maximum` from the item | 150 | 150 |
| Workaround: list row, `FallbackValue` on `Maximum` | 150 | 150 |
| Workaround: list row, page through `x:Reference` | 150 | 150 |
| Fix: the three bug cases with the proposed condition | 150 | 150 |

The `control` scenario also checks that a `Slider` keeps -20 when `Value` is bound before a `Minimum` of -50.

The list rows use `BindableLayout`.

## Versions

- `Microsoft.Maui.Controls` 11.0.20 on `net11.0`
- .NET SDK 11.0.100

To try another version: `dotnet run -c Release -p:MauiVersion=10.0.130` (it shows the bug too). A version with a fix prints `FAIL` in the `bug` scenario and exits with 1. The `fix` scenario uses private fields that exist from 10.0.30 to 11.0.20.

## Why it happens

At tag 11.0.20:

1. `Value` = 150 arrives while `Maximum` still has its default. The control remembers 150 and limits `Value` ([`Stepper.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Stepper/Stepper.cs#L45-L57), [`Slider.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Slider/Slider.cs#L45-L57)).
2. The two-way binding writes the limited value to the view model ([`BindableObject.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/BindableObject.cs#L776-L785)).
3. The view model raises `PropertyChanged`, so the binding sets the limited value on the control, which replaces the remembered 150.
4. `Maximum` = 500 arrives, and the control restores the limited value.

## Suggested fix

When the view model raises `PropertyChanged` for the limited value it was just given, don't remember that value as a new request, in `Stepper.cs` and `Slider.cs`:

```diff
-if (!stepper._isRecoercing)
+if (!stepper._isRecoercing && !(stepper.IsApplyingBinding && original == stepper.Value))
```

.NET 11 also needs `internal bool IsApplyingBinding => _applying;` in `BindableObject`. The `fix` scenario adds this condition to the released controls through reflection ([`ProposedFix.cs`](ProposedFix.cs)). It isn't a build of .NET MAUI. The view model still receives the limited value for a moment, and then its own value again.
