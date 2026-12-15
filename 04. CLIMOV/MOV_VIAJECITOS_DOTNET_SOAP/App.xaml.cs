using Microsoft.Extensions.DependencyInjection;

namespace MOV_VIAJECITOS_DOTNET_SOAP;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}
}