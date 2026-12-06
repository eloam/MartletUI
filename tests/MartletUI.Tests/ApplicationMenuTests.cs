// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using MartletUI.Menus;
using MartletUI.Tests.Probes;
using MartletUI.Views;

namespace MartletUI.Tests;

/// <summary>
/// The items that have a role (About, Settings, Quit) go to the application menu of macOS; elsewhere, they stay in
/// their menus.
/// </summary>
public class ApplicationMenuTests
{
    private const string Name = "Martlet Todo";

    private readonly List<string> _ran = [];

    [AvaloniaFact]
    public void The_items_that_have_a_role_replace_About_Avalonia_and_Quit_around_the_standard_items()
    {
        NativeMenu menu = AvaloniaApplicationMenu();
        ApplicationMenu application = ApplicationMenu.TakeOver(menu)!;

        application.Apply(ApplicationMenu.Roles(Menus()), Name, action => action?.Invoke());

        Assert.Equal(
            ["About Martlet Todo", "Settings…", "-", "Services", "-", "Hide", "Hide Others", "Show All", "-", "Quit Martlet Todo"],
            menu.Items.Select(Header));
        // Ctrl in a shortcut is the command key of the platform: Cmd on macOS, Ctrl elsewhere.
        KeyModifiers command = MartletTestHost.Command == RawInputModifiers.Meta ? KeyModifiers.Meta : KeyModifiers.Control;
        Assert.Equal(new KeyGesture(Key.OemComma, command), Item(menu, 1).Gesture);
        ((MartletNativeMenuItem)Item(menu, 0)).Entry!.Action!();
        Assert.Equal(["about"], _ran);
    }

    [AvaloniaFact]
    public void Without_items_that_have_a_role_the_application_menu_keeps_its_standard_items_but_About_Avalonia()
    {
        NativeMenu menu = AvaloniaApplicationMenu();
        ApplicationMenu application = ApplicationMenu.TakeOver(menu)!;

        application.Apply([], Name, action => action?.Invoke());

        Assert.Equal(["Services", "-", "Hide", "Hide Others", "Show All", "-", "Quit"], menu.Items.Select(Header));

        application.Restore();
        Assert.Equal("About Avalonia", Header(menu.Items[0]));
    }

    // A menu item is an Avalonia object: it must be created on the thread of the headless session.
    [AvaloniaFact]
    public void An_application_menu_of_another_layout_is_left_alone() =>
        Assert.Null(ApplicationMenu.TakeOver([new NativeMenuItem("Quit")]));

    [Fact]
    public void The_items_that_have_a_role_leave_the_menus_with_their_separators_and_the_menus_they_empty()
    {
        IReadOnlyList<View> menus = ApplicationMenu.WithoutRoles(Menus());

        var file = (MenuView)menus[0];
        // The divider before Close stays; the one before Quit, left at the end, goes.
        Assert.Equal(["&New", "-", "&Close"], file.Items.Select(item => item is MenuItemView menuItem ? menuItem.Label : "-"));
        // The Help menu held only About: it goes too.
        Assert.Single(menus);
    }

    [Fact]
    public void A_separator_left_first_or_doubled_by_a_moved_item_goes_too()
    {
        IReadOnlyList<View> menus = ApplicationMenu.WithoutRoles(
        [
            Ui.Menu("&Help",
                Ui.MenuItem("&About").Role(MenuRole.About),
                Ui.Divider(),
                Ui.MenuItem("&Guide"),
                Ui.Divider(),
                Ui.MenuItem("&Settings…").Role(MenuRole.Settings),
                Ui.Divider(),
                Ui.MenuItem("&Shortcuts")),
        ]);

        Assert.Equal(["&Guide", "-", "&Shortcuts"], ((MenuView)menus[0]).Items.Select(item => item is MenuItemView menuItem ? menuItem.Label : "-"));
    }

    [AvaloniaFact]
    public void Without_the_system_menu_bar_the_items_that_have_a_role_stay_in_their_menus()
    {
        using var t = new MartletTestHost(new ViewProbe(() => Ui.MenuBar([.. Menus().Cast<MenuView>()])));

        MartletMenuBar bar = t.Controls.OfType<MartletMenuBar>().Single();
        var file = (Avalonia.Controls.MenuItem)bar.Items[0]!;
        Assert.Equal(["_New", "_Settings…", "_Close", "_Quit"], file.Items.OfType<Avalonia.Controls.MenuItem>().Select(item => item.Header));
    }

    // The application menu that Avalonia 12 builds on macOS.
    private static NativeMenu AvaloniaApplicationMenu() =>
    [
        new NativeMenuItem("About Avalonia"),
        new NativeMenuItemSeparator(),
        new NativeMenuItem("Services") { Menu = [] },
        new NativeMenuItemSeparator(),
        new NativeMenuItem("Hide"),
        new NativeMenuItem("Hide Others"),
        new NativeMenuItem("Show All"),
        new NativeMenuItemSeparator(),
        new NativeMenuItem("Quit"),
    ];

    private static string Header(NativeMenuItemBase item) => item is NativeMenuItem { Header: { } header } ? header : "-";

    private static NativeMenuItem Item(NativeMenu menu, int index) => (NativeMenuItem)menu.Items[index];

    private IReadOnlyList<View> Menus() =>
    [
        Ui.Menu("&File",
            Ui.MenuItem("&New"),
            Ui.MenuItem("&Settings…", () => _ran.Add("settings")).Role(MenuRole.Settings),
            Ui.Divider(),
            Ui.MenuItem("&Close"),
            Ui.Divider(),
            Ui.MenuItem("&Quit", () => _ran.Add("quit")).Role(MenuRole.Quit)),
        Ui.Menu("&Help",
            Ui.MenuItem("&About", () => _ran.Add("about")).Role(MenuRole.About)),
    ];
}
