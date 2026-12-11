# Theming

No color or dimension is hard-coded: everything comes from a `Theme`
([Theming/](../src/MartletUI.Core/Theming)). Light and Dark are built in; a custom theme starts from one of
them and changes only what differs.

```csharp
var sable = Theme.Light.Named("Sable")          // starts from Light: a light theme
    .WithColor(ColorRole.Page, "#FBF7F2")
    .WithAccent("#C2410C")
    .WithFont("Georgia", bodySize: 15)
    .WithRadius(12);

var sableNight = Theme.Dark.Named("Sable Night") // starts from Dark: a dark theme
    .WithAccent("#F97316");
```

## The catalog

The application's themes are grouped into families: a light and/or a dark theme under one name.

```csharp
MartletApp.Run<App>(app => app.Themes = new()
{
    { "Standard", Theme.Light, Theme.Dark },   // the first family dresses the application by default
    { "Sable", sable, sableNight },            // light or dark depending on the current mode
    { "Contrast", contrast },                  // a single theme: always this one
});
```

## Applying a theme

The view declares its theme, like any other style:

```csharp
Button("OK").Theme("Sable")              // a single button in another theme
counter.Theme("Sable")                   // a whole component
Card(…).ColorScheme(ColorScheme.Dark)    // the dark variant of the current family
Text("…").Theme(sableNight)              // an exact theme, as is
```

Letting the user choose is plain state; the view follows:

```csharp
[State] partial string ThemeName { get; set; } = "Standard";
[State] partial ColorScheme? Scheme { get; set; }        // null: follow the system

public override View Body => Page()
    .Theme(ThemeName)          // the whole screen in the chosen family…
    .ColorScheme(Scheme);      // …light, dark, or following the system
```

- A family with two variants follows the system mode, including when it changes while the application runs.
- A view without a theme inherits its parent's (family **and** mode). An unknown name is reported on the standard
  error output and the view keeps the inherited theme.
- `Themes.Families` lists the catalog, for example to build a theme picker.

## Named tokens

Add your own colors, text styles, button styles and toolbar styles, then use them by name:

```csharp
theme.WithColor("success", "#16A34A")                                // .Background("success"), .Foreground("success")
     .WithTextStyle("caption", size: 12)                             // .Font("caption")
     .WithButtonStyle("success", new("success", ColorRole.OnAccent)) // Button(…).Style("success")
     .WithToolbarStyle("selection", new(ColorRole.Accent, ColorRole.OnAccent)) // Toolbar(…).Style("selection")
```

A color name missing from the theme is displayed in magenta, so the mistake shows immediately.

## What a theme contains

| Part | Content |
|---|---|
| `Palette` | Roles (`Page`, `Surface`, `Border`, `Text`, `TextMuted`, `Accent`, `Danger`…) and named colors |
| `Typography` | Font family (the system font by default), size and weight of each style, named styles |
| `ButtonTheme` | Padding, radius, font, `Primary` / `Secondary` / `Ghost` / `Danger` variants, named styles, template |
| `IconTheme` | Size of icons relative to the text, space between an icon and a title ([Icons](views.md#icons-and-buttons)) |
| `TextFieldTheme` | Colors per state, minimum width, caret color and blink, selection, context menu labels, template |
| `DividerTheme` | Separator lines (`Divider()`): color, thickness |
| `TapTheme` | Clickable views (`.OnTap`): hover and pressed overlays |
| `FocusTheme` | Ring around the button or checkbox reached with Tab: color, thickness (0 for none), gap |
| `CheckboxTheme` | Colors per state, size, check mark thickness, template |
| `ToolbarTheme` | Height, padding, spacing, border of each side, radius, title style, `Standard` variant, named styles, template |
| `MenuTheme` | Drawn menu bar: background, bottom line, padding |
| `ScrollBarTheme` | Thumb colors per state (rest, hover, drag), track, thickness, thin thickness while hidden, minimum thumb length, radius, auto-hide |
| `ErrorTheme` | The error shown in place of a view that throws, in Debug: background, border, radius, padding, colors |
| `Theme` | Default stack spacing, separator color and thickness, hover and pressed overlays |

Each part has its `With` method, which receives the part and returns the changed one:

```csharp
theme.WithDivider(divider => divider with { Color = ColorRole.Accent, Thickness = 2 })
     .WithTap(tap => tap with { HoverOverlay = 0.1f })
     .WithFocus(focus => focus with { Color = ColorRole.Text });
```

- **Views use roles**: `.Foreground(ColorRole.TextMuted)` adapts to every theme. A fixed color is still possible:
  `.Background("#FF0000")`.
- **Modifiers take precedence** over the theme.
- Buttons, checkboxes, text fields and scroll bars carry **our** look (a structure-only `ControlTheme`, not Fluent):
  their colors for each state (rest, hover, pressed, focus) come from the theme of their branch.
- **The keyboard focus is visible**: Tab draws a ring around a button or a checkbox, with a template too, and a focused
  text field changes its border. A click draws no ring.
- Scroll bars float over the content and stay thin until the pointer rests on them. To keep them beside the content at
  their full thickness: `theme.WithScrollBar(bars => bars with { AutoHide = false })`.

## Control templates

Changing colors is not always enough: a **template** replaces the whole look of a control with a view computed from
its state. The behavior (click, check, typing, focus) does not change.

```csharp
// For every button of the theme…
theme.WithButton(b => b with
{
    Template = s => HStack(Text("★"), Text(s.Label))
        .Padding(14, 8)
        .Background(s.Pressed ? ColorRole.Accent : s.Variant.Background)
        .Radius(999),
});

// …or for a single control
Checkbox(done, v => done = v).Template(s => Text(s.IsChecked ? "☑" : "☐"));

// A text field: the template draws the frame and places s.Editor where the text and the caret appear
theme.WithTextField(f => f with
{
    Template = s => VStack(s.Editor, Divider().Height(2).Background(s.Focused ? ColorRole.Accent : ColorRole.Border))
        .Spacing(4),
});

// A toolbar: the template draws the bar and places t.Content where the views and the title appear
theme.WithToolbar(bar => bar with
{
    Template = t => VStack(t.Content.Padding(16, 10), Divider().Height(2).Background(ColorRole.Accent)).Spacing(0),
});
```

| Control | The template receives |
|---|---|
| `Button` | `Label`, `Content` (the view of the label: text, icon…), `Variant` (colors of the chosen style), `Hovered`, `Pressed` |
| `Checkbox` | `IsChecked`, `Label`, `Hovered`, `Pressed` |
| `TextField` | `Value`, `Placeholder`, `Focused`, `Hovered`, `Editor` |
| `Toolbar` | `Content` (the row, with the title in its center), `Items`, `Title`, `Variant` (colors of the chosen style) |

Without a template, the standard look applies. The template also gives the control its size, and the `.Padding`,
`.Background`, `.Border` and `.Radius` of the control go around the template. The Sable theme of the
sample app ([SableTheme.cs](../samples/TodoDemo/Design/SableTheme.cs)) uses two: underlined text fields and round checkboxes.
