namespace ScientificCalculator.Mobile.Services;

public sealed class PageNavigationService : INavigationService
{
    public Task GoToAsync(string route)
    {
        var page = CreatePage(route);
        var navigation = Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
        page.ToolbarItems.Add(new ToolbarItem
        {
            Text = "닫기",
            Command = new Command(async () =>
            {
                var modalNavigation = Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
                if (modalNavigation is not null)
                {
                    await modalNavigation.PopModalAsync();
                }
            })
        });
        return navigation?.PushModalAsync(new NavigationPage(page)) ?? Task.CompletedTask;
    }

    private static Page CreatePage(string route)
    {
        return route switch
        {
            "settings" => new Pages.SettingsPage(),
            "units" => new Pages.UnitConverterPage(),
            "currency" => new Pages.CurrencyConverterPage(),
            "statistics" => new Pages.StatisticsPage(),
            "graph" => new Pages.GraphPage(),
            "programmer" => new Pages.ProgrammerPage(),
            _ => throw new ArgumentException($"Unknown navigation route: {route}", nameof(route))
        };
    }
}
