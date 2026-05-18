namespace ScientificCalculator.Mobile;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute("settings", typeof(Pages.SettingsPage));
		Routing.RegisterRoute("units", typeof(Pages.UnitConverterPage));
		Routing.RegisterRoute("currency", typeof(Pages.CurrencyConverterPage));
		Routing.RegisterRoute("statistics", typeof(Pages.StatisticsPage));
		Routing.RegisterRoute("graph", typeof(Pages.GraphPage));
		Routing.RegisterRoute("programmer", typeof(Pages.ProgrammerPage));
	}
}
