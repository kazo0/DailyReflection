using Uno.UI.Hosting;

namespace DailyReflection.Uno.iOS;

public class EntryPoint
{
	// This is the main entry point of the application.
	public static void Main(string[] args)
	{
		App.InitializeLogging();

		// Uno 7 keeps LocalSettings in the "UnoApplicationData" suite instead of the standard
		// NSUserDefaults. Move what earlier builds wrote before anything reads settings, or
		// updating users lose them (and look like fresh installs to the version-gated
		// startup migrations). Idempotent; on IOException the old values stay put for a retry.
		try
		{
			global::Uno.Storage.ApplicationDataMigrator.MigrateSettings();
		}
		catch (IOException ex)
		{
			typeof(EntryPoint).Log().LogError(ex, "Moving settings to the Uno 7 store failed; retrying next launch.");
		}

		var host = UnoPlatformHostBuilder.Create()
			.App(() => new App())
			.UseAppleUIKit()
			.Build();

		host.Run();
	}
}
