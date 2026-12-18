using HabitManager.Maui.Views;

namespace HabitManager.Maui;

public partial class AppShell : Shell
{
	private static bool _routesRegistered;
	
	public AppShell()
	{
		InitializeComponent();
		if (_routesRegistered) return;
		_routesRegistered = true;
		Routing.RegisterRoute(nameof(HabitList), typeof(HabitList));
		Routing.RegisterRoute(nameof(NewHabit), typeof(NewHabit));
		Routing.RegisterRoute(nameof(EditHabit), typeof(EditHabit));
		Routing.RegisterRoute(nameof(HabitDetails), typeof(HabitDetails));
		Routing.RegisterRoute(nameof(CompletedHabitList), typeof(CompletedHabitList));
	}
}
