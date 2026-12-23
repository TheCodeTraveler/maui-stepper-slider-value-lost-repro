# maui-stepper-slider-value-lost-repro

In .NET MAUI, a `Stepper` or `Slider` with a two-way bound `Value` changes the view model when `Maximum` is applied after `Value`. A view model value of 150 becomes 100 (`Stepper`) or 1 (`Slider`), and nobody touched the control. It needs a view model that raises `PropertyChanged`.

## Run it

```shell
dotnet run -c Release
```

It needs the .NET SDK 11.0.100 (`global.json`), but no workload, device or emulator. It is a console app that loads XAML pages, sets their `BindingContext`, and prints what the view model holds afterwards. Run one leg with `dotnet run -c Release -- bug`:

| Leg | What it shows |
|---|---|
| `bug` | The view model's value is lost |
| `control` | The value is kept |
| `workaround` | The value is kept, with `FallbackValue` or `x:Reference` before `Value` |
| `fix` | The value is kept by a copy of `Stepper`'s range code with the proposed condition |

The exit code is 0 only when every leg that ran does what the table says. [CI](../../actions/workflows/repro.yml) runs each leg separately on .NET MAUI 10.0.130 and 11.0.20.

## Observed and expected

Expected: showing a value never changes it. `Maximum` is 500.

| Case | `Stepper`: 150 becomes | `Slider`: 150 becomes |
|---|---|---|
| Bug: one view model, `Value` before `Maximum` | **100** | **1** |
| Bug: list row, `Maximum` from the page, either order | **100** | **1** |
| Control: one view model, `Maximum` before `Value` | 150 | 150 |
| Control: `Value` before `Maximum`, no `PropertyChanged` | 150 | not run |
| Control: list row, `Maximum` from the item | 150 | 150 |
| Workaround: list row, `FallbackValue` on `Maximum` | 150 | 150 |
| Workaround: list row, page through `x:Reference` | 150 | 150 |
| Fix: copy of `Stepper`, one view model and list row | 150 | not run |

The `control` leg also checks that a `Slider` keeps -20 when `Value` is bound before a `Minimum` of -50.

The list rows use `BindableLayout`.

## Versions

- `Microsoft.Maui.Controls` 11.0.20 on `net11.0`
- .NET SDK 11.0.100

To try another version: `dotnet run -c Release -p:MauiVersion=10.0.130` (it shows the bug too). A version with a fix prints `FAIL` in the `bug` leg and exits with 1.

## Why it happens

At tag 11.0.20:

1. `Value` = 150 arrives while `Maximum` still has its default. The control remembers 150 and limits `Value` ([`Stepper.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Stepper/Stepper.cs#L45-L57), [`Slider.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/Slider/Slider.cs#L45-L57)).
2. The two-way binding writes the limited value to the view model ([`BindableObject.cs`](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/BindableObject.cs#L776-L785)).
3. The view model raises `PropertyChanged`, so the binding sets the limited value on the control, which replaces the remembered 150.
4. `Maximum` = 500 arrives, and the control restores the limited value.

## Suggested fix

Don't remember the view model's answer to the write-back as a new request, in `Stepper.cs` and `Slider.cs`:

```diff
-if (!stepper._isRecoercing)
+if (!stepper._isRecoercing && !(stepper.IsApplyingBinding && original == stepper.Value))
```

.NET 11 also needs `internal bool IsApplyingBinding => _applying;` in `BindableObject`. The `fix` leg tests this condition in a copy of `Stepper`'s range code ([`StepperWithProposedFix.cs`](StepperWithProposedFix.cs)), not in a build of .NET MAUI.
